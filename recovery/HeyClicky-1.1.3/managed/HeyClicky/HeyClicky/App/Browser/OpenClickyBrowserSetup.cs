using System;
using System.Diagnostics;
using System.IO;
using System.Threading;
using HeyClicky.Agents;

namespace HeyClicky.App.Browser;

internal static class OpenClickyBrowserSetup
{
	private static BrowserSkillRuntimeStatus? connectionStatus;
	private static readonly object extensionCopyLock = new();

	public static string ExtensionDirectory => Path.Combine(AppContext.BaseDirectory, "OpenClickyBrowserExtension");
	public static string DesktopExtensionDirectory
	{
		get
		{
			string desktop = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
			if (string.IsNullOrEmpty(desktop))
				desktop = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Desktop");
			return Path.Combine(desktop, "Open Clicky Browser Extension");
		}
	}

	public static string CliPath => Path.Combine(AppContext.BaseDirectory, "BrowserSkillRuntime", "bsk.exe");
	public static event Action? StatusChanged;
	public static BrowserSkillRuntimeStatus? ConnectionStatus => Volatile.Read(ref connectionStatus);

	public static string ConnectionSummary
	{
		get
		{
			BrowserSkillRuntimeStatus? current = ConnectionStatus;
			if (current == null) return "Starting the local BrowserSkill daemon…";
			if (current.Error != null) return "BrowserSkill could not start: " + current.Error;
			if (!current.DaemonRunning) return "BrowserSkill daemon is unavailable.";
			if (current.BrowserCount == 0) return "BrowserSkill is ready. Load the extension in Chrome or Brave to connect a profile.";
			return current.BrowserCount == 1 ? "BrowserSkill reports one profile." : $"BrowserSkill reports {current.BrowserCount} profiles.";
		}
	}

	public static void UpdateConnectionStatus(BrowserSkillRuntimeStatus status)
	{
		Volatile.Write(ref connectionStatus, status);
		try { StatusChanged?.Invoke(); } catch { }
	}

	public static void PrepareDesktopExtension()
	{
		lock (extensionCopyLock)
			RefreshDesktopExtension(ExtensionDirectory, DesktopExtensionDirectory);
	}

	private static void RefreshDesktopExtension(string source, string destination)
	{
		if (!File.Exists(Path.Combine(source, "manifest.json")))
			throw new FileNotFoundException("The bundled Open Clicky extension is missing.");

		string fullSource = Path.GetFullPath(source);
		string fullDestination = Path.GetFullPath(destination);
		if (string.Equals(fullSource.TrimEnd(Path.DirectorySeparatorChar), fullDestination.TrimEnd(Path.DirectorySeparatorChar), StringComparison.OrdinalIgnoreCase))
			return;

		string parent = Path.GetDirectoryName(fullDestination)!;
		Directory.CreateDirectory(parent);
		string staging = Path.Combine(parent, $".open-clicky-extension-staging-{Guid.NewGuid():N}");
		string backup = Path.Combine(parent, $"Open Clicky Browser Extension.backup-{DateTime.Now:yyyyMMdd-HHmmss}");
		Directory.CreateDirectory(staging);
		try
		{
			foreach (string file in Directory.EnumerateFiles(fullSource, "*", SearchOption.AllDirectories))
			{
				string target = Path.Combine(staging, Path.GetRelativePath(fullSource, file));
				Directory.CreateDirectory(Path.GetDirectoryName(target)!);
				File.Copy(file, target, overwrite: true);
			}
			if (!File.Exists(Path.Combine(staging, "manifest.json")))
				throw new IOException("The staged Open Clicky extension is incomplete.");

			bool movedCurrent = false;
			if (Directory.Exists(fullDestination))
			{
				if (Directory.Exists(backup)) backup += $"-{Guid.NewGuid():N}";
				Directory.Move(fullDestination, backup);
				movedCurrent = true;
			}
			try
			{
				Directory.Move(staging, fullDestination);
			}
			catch
			{
				if (movedCurrent && !Directory.Exists(fullDestination))
					Directory.Move(backup, fullDestination);
				throw;
			}
		}
		finally
		{
			if (Directory.Exists(staging))
				Directory.Delete(staging, recursive: true);
		}
	}

	public static string? FindBraveExecutable() =>
		FindBrowserExecutable(Path.Combine("BraveSoftware", "Brave-Browser", "Application", "brave.exe"));

	public static string? FindChromeExecutable() =>
		FindBrowserExecutable(Path.Combine("Google", "Chrome", "Application", "chrome.exe"));

	private static string? FindBrowserExecutable(string relativePath)
	{
		Environment.SpecialFolder[] locations =
		{
			Environment.SpecialFolder.LocalApplicationData,
			Environment.SpecialFolder.ProgramFiles,
			Environment.SpecialFolder.ProgramFilesX86
		};
		foreach (Environment.SpecialFolder location in locations)
		{
			string root = Environment.GetFolderPath(location);
			if (string.IsNullOrEmpty(root)) continue;
			string candidate = Path.Combine(root, relativePath);
			if (File.Exists(candidate)) return candidate;
		}
		return null;
	}

	public static bool OpenChromeExtensionsPage() =>
		OpenExtensionsPage(FindChromeExecutable(), ChromeExtensionsStartInfo);

	public static bool OpenBraveExtensionsPage() =>
		OpenExtensionsPage(FindBraveExecutable(), BraveExtensionsStartInfo);

	private static bool OpenExtensionsPage(string? executable, Func<string, ProcessStartInfo> createStartInfo)
	{
		if (executable == null) return false;
		using Process? process = Process.Start(createStartInfo(executable));
		return process != null;
	}

	private static ProcessStartInfo ChromeExtensionsStartInfo(string executable) =>
		new(executable) { UseShellExecute = false, ArgumentList = { "chrome://extensions" } };

	private static ProcessStartInfo BraveExtensionsStartInfo(string executable) =>
		new(executable) { UseShellExecute = false, ArgumentList = { "brave://extensions" } };
}
