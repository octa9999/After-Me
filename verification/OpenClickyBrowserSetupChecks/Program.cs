using System.Diagnostics;
using System.Reflection;
using HeyClicky.App.Browser;

int failures = 0;
Check("Chrome setup opens the Chrome extensions page", () =>
    CheckLaunch("ChromeExtensionsStartInfo", "chrome.exe", "chrome://extensions"));
Check("Brave setup opens the Brave extensions page", () =>
    CheckLaunch("BraveExtensionsStartInfo", "brave.exe", "brave://extensions"));

Check("Setup targets a stable folder on the current user's Desktop", () =>
{
    var property = typeof(OpenClickyBrowserSetup).GetProperty("DesktopExtensionDirectory");
    var expected = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "Open Clicky Browser Extension");
    Require(Equals(property?.GetValue(null), expected), "Desktop extension path does not match.");
});

Check("Package refresh mirrors the shipped extension and preserves the previous folder as backup", () =>
{
    var refresh = typeof(OpenClickyBrowserSetup).GetMethod("RefreshDesktopExtension", BindingFlags.NonPublic | BindingFlags.Static);
    Require(refresh is not null, "Desktop extension refresh is unavailable.");
    string fixture = Directory.CreateTempSubdirectory("open-clicky-browser-").FullName;
    try
    {
        string package = Directory.CreateDirectory(Path.Combine(fixture, "package")).FullName;
        string desktop = Directory.CreateDirectory(Path.Combine(fixture, "desktop")).FullName;
        Directory.CreateDirectory(Path.Combine(package, "chunks"));
        Directory.CreateDirectory(Path.Combine(desktop, "chunks"));
        File.WriteAllText(Path.Combine(package, "manifest.json"), "new manifest");
        File.Copy(Path.Combine(AppContext.BaseDirectory, "INSTALL.txt"), Path.Combine(package, "INSTALL.txt"));
        File.WriteAllText(Path.Combine(package, "chunks", "runtime.js"), "new runtime");
        File.WriteAllText(Path.Combine(desktop, "manifest.json"), "old manifest");
        File.WriteAllText(Path.Combine(desktop, "chunks", "notes.txt"), "keep me");

        refresh!.Invoke(null, [package, desktop]);
        Require(File.ReadAllText(Path.Combine(desktop, "manifest.json")) == "new manifest", "Manifest was not refreshed.");
        Require(File.ReadAllText(Path.Combine(desktop, "chunks", "runtime.js")) == "new runtime", "Nested runtime file was not copied.");
        Require(!File.Exists(Path.Combine(desktop, "chunks", "notes.txt")), "Stale file was left in the active extension folder.");
        string[] backups = Directory.GetDirectories(fixture, "Open Clicky Browser Extension.backup-*");
        Require(backups.Length == 1, "The previous extension folder was not retained as one backup.");
        Require(File.ReadAllText(Path.Combine(backups[0], "manifest.json")) == "old manifest", "The prior manifest was not preserved in the backup.");
        Require(File.ReadAllText(Path.Combine(backups[0], "chunks", "notes.txt")) == "keep me", "The prior extra file was not preserved in the backup.");
        string instructions = File.ReadAllText(Path.Combine(desktop, "INSTALL.txt"));
        Require(instructions.Contains("chrome://extensions") && instructions.Contains("brave://extensions") &&
            instructions.Contains("Developer mode") && instructions.Contains("Load unpacked"), "Install guide is incomplete.");
        Require(instructions.Contains("Connected · Unpaired") && instructions.Contains("pairing is optional"),
            "Install guide does not explain optional local pairing.");
    }
    finally
    {
        Directory.Delete(fixture, recursive: true);
    }
});

return failures == 0 ? 0 : 1;

void Check(string name, Action action)
{
    try
    {
        action();
        Console.WriteLine($"PASS {name}");
    }
    catch (Exception exception)
    {
        failures++;
        Console.Error.WriteLine($"FAIL {name}. {exception.GetBaseException().Message}");
    }
}

static void CheckLaunch(string factory, string executable, string expectedUrl)
{
    var method = typeof(OpenClickyBrowserSetup).GetMethod(factory, BindingFlags.NonPublic | BindingFlags.Static);
    var startInfo = method?.Invoke(null, [executable]) as ProcessStartInfo;
    Require(startInfo?.FileName == executable && startInfo.ArgumentList.SequenceEqual([expectedUrl]), "Browser launch arguments do not match.");
}

static void Require(bool condition, string message)
{
    if (!condition)
        throw new InvalidOperationException(message);
}
