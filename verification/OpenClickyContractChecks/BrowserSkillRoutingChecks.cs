using HeyClicky.Agents;
using System.Reflection;
using System.Runtime.Versioning;
using System.Text.Json;

[SupportedOSPlatform("windows10.0.19041")]
internal static class BrowserSkillRoutingChecks
{
    public static void Run(string stateDirectory)
    {
        var parse = typeof(BrowserSkillDaemonSupervisor).GetMethod("ParseStatus", BindingFlags.NonPublic | BindingFlags.Static)
            ?? throw new Exception("BrowserSkill status parsing must expose a profile-aware status decoder.");
        var status = (BrowserSkillRuntimeStatus)parse.Invoke(null, ["""
            {"pid":17,"daemon_version":"0.4.2","browsers":[
                {"instance_id":"chrome-1","browser_name":"Chromium","browser_version":"141","extension_version":"0.4.2","label":"Work"},
                {"instance_id":"brave-2","browser_name":"Chromium","browser_version":"141","extension_version":"0.4.2","label":"Personal","unresponsive":true},
                {"browser_name":"Legacy"}
            ]}
            """])!;
        if (!status.DaemonRunning || status.BrowserCount != 3 || status.Profiles.Count != 2
            || status.Profiles[0] != new BrowserSkillProfile("chrome-1", "Chromium", "141", "0.4.2", "Work", false)
            || status.Profiles[1] != new BrowserSkillProfile("brave-2", "Chromium", "141", "0.4.2", "Personal", true))
            throw new Exception("BrowserSkill status must preserve IDs, labels, liveness, and legacy browser summaries.");

        var recover = typeof(BrowserSkillDaemonSupervisor).GetMethod("ShouldAttemptDaemonRecovery", BindingFlags.NonPublic | BindingFlags.Static)
            ?? throw new Exception("BrowserSkill monitoring must retry recovery when an adopted daemon disappears.");
        var unavailable = BrowserSkillRuntimeStatus.Unavailable("BrowserSkill daemon is not running.");
        if (!(bool)recover.Invoke(null, [unavailable, false])!
            || (bool)recover.Invoke(null, [unavailable, true])!
            || (bool)recover.Invoke(null, [status, false])!)
            throw new Exception("The monitor must recover a missing adopted daemon without duplicating a live owned daemon.");

        var daemonArguments = typeof(BrowserSkillDaemonSupervisor).GetMethod("DaemonStartArguments", BindingFlags.NonPublic | BindingFlags.Static)
            ?? throw new Exception("Open Clicky must configure BrowserSkill's session idle timeout for long-running desktop/browser tasks.");
        var arguments = (string[])daemonArguments.Invoke(null, null)!;
        int sessionIdle = Array.IndexOf(arguments, "--session-idle");
        if (sessionIdle < 0 || sessionIdle + 1 >= arguments.Length || arguments[sessionIdle + 1] != "24h")
            throw new Exception("BrowserSkill sessions must remain alive for long tasks instead of closing the Agent Window after the 5-minute default.");

        AgentDefaults.Configure(stateDirectory);
        BrowserSkillPreferences.PreferredInstanceId = "chrome-1";
        BrowserSkillPreferences.SetAlias("chrome-1", "Chrome");
        BrowserSkillPreferences.SetAlias("brave-2", "Brave");
        AgentDefaults.Configure(Path.Combine(stateDirectory, "reload"));
        AgentDefaults.Configure(stateDirectory);
        if (BrowserSkillPreferences.PreferredInstanceId != "chrome-1" || BrowserSkillPreferences.AliasFor("brave-2") != "Brave")
            throw new Exception("Saved defaults and aliases must round-trip by instance ID.");

        var builder = typeof(AgentService).Assembly.GetType("HeyClicky.Agents.Turns.TurnPromptBuilder")!;
        var inputType = builder.GetNestedType("Input")!;
        var build = builder.GetMethod("Build")!;
        foreach (bool screenControl in new[] { false, true })
        {
            foreach (bool isJob in new[] { false, true })
            {
                var input = Activator.CreateInstance(inputType, "", "Use Brave", Array.Empty<string>(), Array.Empty<string>(),
                    null, null, Array.Empty<string>(), false, "test", null, null)!;
                inputType.GetProperty("IsClickyDriveAvailable")!.SetValue(input, screenControl);
                inputType.GetProperty("IsJob")!.SetValue(input, isJob);
                inputType.GetProperty("BrowserProfiles")!.SetValue(input, status.Profiles);
                var prompt = (string)build.Invoke(null, [input])!;
                if (!prompt.Contains("open_clicky_browser") || !prompt.Contains("action=browsers")
                    || !prompt.Contains("browser=instance_id")
                    || !prompt.Contains("Batch already-decided safe browser steps with bsk_plan")
                    || !prompt.Contains("Avoid fixed sleeps and redundant sync calls")
                    || !prompt.Contains("match the saved alias first")
                    || !prompt.Contains("Connected · Unpaired")
                    || !prompt.Contains("do not silently switch", StringComparison.OrdinalIgnoreCase)
                    || !prompt.Contains("unless the user explicitly switches"))
                    throw new Exception("Every prompt variant must provide BrowserSkill tool arguments and account, session, and pairing safeguards.");

                var snapshotLine = prompt.Split('\n').Single(line => line.StartsWith("""{"preferred_instance_id":""", StringComparison.Ordinal));
                using var snapshot = JsonDocument.Parse(snapshotLine);
                var data = snapshot.RootElement;
                var profiles = data.GetProperty("profiles");
                if (data.GetProperty("preferred_instance_id").GetString() != "chrome-1"
                    || profiles[0].GetProperty("instance_id").GetString() != "chrome-1"
                    || profiles[0].GetProperty("alias").GetString() != "Chrome"
                    || profiles[1].GetProperty("instance_id").GetString() != "brave-2"
                    || profiles[1].GetProperty("alias").GetString() != "Brave")
                    throw new Exception("Every prompt variant must associate the browser aliases and preferred profile with exact instance IDs.");
            }
        }

        BrowserSkillPreferences.PreferredInstanceId = null;
        BrowserSkillPreferences.SetAlias("chrome-1", null);
        AgentDefaults.Configure(Path.Combine(stateDirectory, "reload"));
        AgentDefaults.Configure(stateDirectory);
        if (BrowserSkillPreferences.PreferredInstanceId != null || BrowserSkillPreferences.AliasFor("chrome-1") != null)
            throw new Exception("Users must be able to persistently clear the preferred profile and a profile alias.");

        Console.WriteLine("PASS BrowserSkill profile identity, preferences, and task prompt routing.");
    }
}
