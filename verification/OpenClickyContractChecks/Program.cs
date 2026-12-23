using HeyClicky;
using HeyClicky.Agents;
using HeyClicky.Agents.Harness;
using HeyClicky.Agents.Memory;
using HeyClicky.Agents.Runtime;
using HeyClicky.Core.Drive;
using HeyClicky.Core.Browser;
using HeyClicky.Core.Billing;
using HeyClicky.Core.Work;
using System.Text.Json.Nodes;

if (args is ["--browser-routing-only"])
{
    RunBrowserRoutingChecks();
    return;
}

RunWorkspaceWorkbenchChecks();
await RunWorkspaceScriptChecks();
RunBrowserRoutingChecks();
RunUsageLedgerChecks();
RunCoreMemoryChecks();
PersonalMemoryChecks.Run();
LearnedWorkflowChecks.Run();
BrowserWorkflowRecordingChecks.Run();
RunBrowserLearnModeUiWiringChecks();
RunChiefAgentRoutingWiringChecks();

static void RunBrowserLearnModeUiWiringChecks()
{
    var appHost = File.ReadAllText(Path.Combine("managed", "HeyClicky", "HeyClicky", "App", "AppHost.cs"));
    var settingsHost = File.ReadAllText(Path.Combine("managed", "HeyClicky", "HeyClicky", "App", "Settings", "SettingsHost.cs"));
    var settings = File.ReadAllText(Path.Combine("managed", "HeyClicky", "HeyClicky", "App", "Settings", "SettingsContent.cs"));
    if (!appHost.Contains("new BrowserWorkflowRecordingService", StringComparison.Ordinal)
        || !appHost.Contains("BrowserWorkflowRecorder", StringComparison.Ordinal)
        || !settingsHost.Contains("LearnModeRecorder", StringComparison.Ordinal)
        || !settingsHost.Contains("LearnedWorkflows", StringComparison.Ordinal)
        || !settings.Contains("BrowserLearnModeSection", StringComparison.Ordinal)
        || !settings.Contains("Start recording", StringComparison.Ordinal)
        || !settings.Contains("Stop recording", StringComparison.Ordinal)
        || !settings.Contains("Create draft from recording", StringComparison.Ordinal)
        || !settings.Contains("LearnedWorkflowTraceImporter.Import", StringComparison.Ordinal)
        || !settings.Contains("Review and edit workflow JSON", StringComparison.Ordinal)
        || !settings.Contains("Approve draft", StringComparison.Ordinal)
        || !settings.Contains("SaveLearnedWorkflowDraftAsync", StringComparison.Ordinal)
        || !settings.Contains("Run approved workflow", StringComparison.Ordinal)
        || !settings.Contains("Schedule daily", StringComparison.Ordinal)
        || !settings.Contains("LearnedWorkflowExecution.ScheduleDaily", StringComparison.Ordinal)
        || !settings.Contains("LearnedWorkflowExecution.BuildTaskPrompt", StringComparison.Ordinal))
        throw new Exception("Native Learn Mode must expose BrowserSkill recording, sanitized draft review/approval, approved workflow execution, and daily scheduling.");
    Console.WriteLine("After Me native Learn Mode recording, review, execution, and scheduling wiring contract passed.");
}

static void RunChiefAgentRoutingWiringChecks()
{
    var agentService = File.ReadAllText(Path.Combine("managed", "HeyClicky.Agents", "HeyClicky", "Agents", "AgentService.cs"));
    var router = File.ReadAllText(Path.Combine("managed", "HeyClicky.Agents", "HeyClicky", "Agents", "Orchestration", "ChiefAgentRouter.cs"));
    if (!agentService.Contains("ChiefAgentRouter.Route", StringComparison.Ordinal)
        || !agentService.Contains("ChiefAgentRouteKind.CreateEmployee", StringComparison.Ordinal)
        || !agentService.Contains("CreateClicky(route.EmployeeName", StringComparison.Ordinal)
        || !agentService.Contains("request.ClickySlug = route.ClickySlug", StringComparison.Ordinal)
        || !router.Contains("explicit persistent-employee requests", StringComparison.Ordinal)
        || !router.Contains("ChiefAgentRouteKind.OneOffTask", StringComparison.Ordinal))
        throw new Exception("The native task launch path must route explicit employee addressing and creation without inferring employees from topic alone.");
    Console.WriteLine("After Me deterministic Chief Agent employee-routing wiring contract passed.");
}

static void RunCoreMemoryChecks()
{
    var scratch = Path.Combine(Path.GetTempPath(), "after-me-core-memory-check-" + Guid.NewGuid().ToString("N"));
    try
    {
        var store = new CoreMemoryStore(scratch);
        var profile = new CoreMemoryProfile
        {
            Name = "Alex",
            Profession = "Creative agency owner",
            Responsibilities = ["Brand strategy", "Web design"],
            Tools = ["Figma", "Visual Studio"],
            Goals = ["Find qualified SaaS leads"],
            WorkingHours = "09:00-17:00 Asia/Karachi",
            RecurringTasks = ["Review new leads every morning"],
            WorkingStyle = "Prefers concise, reviewable drafts",
            AutonomyLevel = "Prepare work independently; ask before external actions",
            ApprovalRequirements = ["Approve outreach before sending"],
            NeverAutomate = ["Never send outreach without approval"]
        };

        var interview = new[]
        {
            ("assistant", "What are you working on these days?"),
            ("user", "I run a small design studio."),
            ("assistant", "Which design tools do you use?"),
            ("user", "Mostly Figma and Framer."),
            ("assistant", "What goal are you working toward?"),
            ("user", "Find qualified SaaS leads."),
            ("assistant", "What working hours do you keep?"),
            ("user", "Nine to five Pacific."),
            ("assistant", "Have you used a computer-use agent before?"),
            ("user", "No, mostly ChatGPT.")
        };
        var proposal = OnboardingMemoryProposalBuilder.FromInterview(interview);
        if (proposal.Responsibilities.Count != 1 || proposal.Tools.Count != 1 || proposal.Tools[0] != "Mostly Figma and Framer."
            || proposal.Goals.Single() != "Find qualified SaaS leads." || proposal.WorkingHours != "Nine to five Pacific."
            || proposal.Responsibilities.Contains("No, mostly ChatGPT.", StringComparer.OrdinalIgnoreCase))
            throw new Exception("Onboarding memory proposals must map answers to their preceding question and keep only user-authored details.");

        store.SaveDraft(proposal);
        if (new CoreMemoryStore(scratch).ReadDraft()?.Tools.Single() != "Mostly Figma and Framer.")
            throw new Exception("Unapproved onboarding profile proposals must persist separately from active memory.");
        if (new CoreMemoryStore(scratch).Read() != null)
            throw new Exception("An unapproved onboarding proposal must not be injected into agent turns as active memory.");

        store.Save(profile);
        var reopened = new CoreMemoryStore(scratch);
        var restored = reopened.Read();
        if (restored?.Name != "Alex" || restored.Profession != profile.Profession || restored.Responsibilities.Count != 2
            || restored.WorkingHours != profile.WorkingHours || restored.RecurringTasks.Single() != profile.RecurringTasks[0])
            throw new Exception("Core memory must persist its structured profile across store instances.");
        if (reopened.ReadDraft() != null)
            throw new Exception("Saving an approved profile must retire its pending onboarding proposal.");
        if (!restored.ToPromptMarkdown().Contains("Creative agency owner", StringComparison.Ordinal)
            || !restored.ToPromptMarkdown().Contains("Approve outreach before sending", StringComparison.Ordinal)
            || !restored.ToPromptMarkdown().Contains("Working hours: 09:00-17:00 Asia/Karachi", StringComparison.Ordinal))
            throw new Exception("Core memory prompt context must include the user's approved profile fields.");
        string leadContext = restored.ToPromptMarkdown("Find qualified SaaS leads");
        if (!leadContext.Contains("Find qualified SaaS leads", StringComparison.Ordinal)
            || leadContext.Contains("Figma", StringComparison.Ordinal))
            throw new Exception("Task-scoped core memory retrieval must include matching goals and omit unrelated tools.");
        if (restored.ToPromptMarkdown("Find qualified SaaS leads").Length > 1800)
            throw new Exception("Task-scoped core memory context must remain bounded.");
        string? combined = CoreMemoryProfile.CombinePromptContext(restored.ToPromptMarkdown(), "Connected account note");
        if (combined is null || !combined.Contains("Creative agency owner", StringComparison.Ordinal) || !combined.Contains("Connected account note", StringComparison.Ordinal))
            throw new Exception("Local core memory must remain available when connected-account memory is also present.");

        reopened.Clear();
        if (new CoreMemoryStore(scratch).Read() != null || new CoreMemoryStore(scratch).ReadDraft() != null)
            throw new Exception("Users must be able to clear their local core memory.");

        Console.WriteLine("After Me structured local core memory persistence and deletion contract passed.");
    }
    finally
    {
        if (Directory.Exists(scratch)) Directory.Delete(scratch, recursive: true);
    }
}

static void RunWorkspaceWorkbenchChecks()
{
    var scratch = Path.Combine(Path.GetTempPath(), "open-clicky-workspace-check-" + Guid.NewGuid().ToString("N"));
    Directory.CreateDirectory(scratch);
    try
    {
        var workbench = new WorkspaceWorkbench(scratch);
        var created = workbench.CreateText("Research notes.md", "# First draft");
        if (!created.Created || File.ReadAllText(created.Path) != "# First draft")
            throw new Exception("The workbench must create new text files inside the selected workspace.");
        if (workbench.CreateText("Research notes.md", "overwrite") is not { Created: false })
            throw new Exception("Creating a workbench file must never overwrite an existing file.");
        workbench.SaveText(created.Path, "# Updated draft");
        if (workbench.ReadText(created.Path) != "# Updated draft")
            throw new Exception("The workbench must save and read edits to an existing text file.");
        if (workbench.ListFiles().Count != 1)
            throw new Exception("The workbench must list workspace files.");

        var outside = Path.Combine(Path.GetDirectoryName(scratch)!, "outside-open-clicky.txt");
        File.WriteAllText(outside, "private");
        try
        {
            workbench.ReadText(outside);
            throw new Exception("The workbench must reject files outside the workspace root.");
        }
        catch (UnauthorizedAccessException)
        {
        }
        finally
        {
            File.Delete(outside);
        }

        Console.WriteLine("Open Clicky workspace file safety and editing contract passed.");
    }
    finally
    {
        Directory.Delete(scratch, recursive: true);
    }
}

static async Task RunWorkspaceScriptChecks()
{
	var scratch = Path.Combine(Path.GetTempPath(), "open-clicky-script-check-" + Guid.NewGuid().ToString("N"));
	Directory.CreateDirectory(scratch);
	try
	{
		var workbench = new WorkspaceWorkbench(scratch);
		var script = workbench.CreateText("qa-fixture.ps1", "Write-Output 'OPEN_CLICKY_SCRIPT_OK'");
		var cancelled = await WorkspaceScriptRunner.RunAsync(workbench, script.Path, confirmed: false);
		if (!cancelled.Cancelled || cancelled.Started)
			throw new Exception("An unconfirmed workbench script must never execute.");

		var completed = await WorkspaceScriptRunner.RunAsync(workbench, script.Path, confirmed: true);
		if (!completed.Started || completed.ExitCode != 0 || !completed.Output.Contains("OPEN_CLICKY_SCRIPT_OK", StringComparison.Ordinal))
			throw new Exception("A confirmed harmless PowerShell fixture must execute and return its output.");

		var verbose = workbench.CreateText("verbose.ps1", "Write-Output ('x' * 50000)");
		var bounded = await WorkspaceScriptRunner.RunAsync(workbench, verbose.Path, confirmed: true);
		if (bounded.ExitCode != 0 || bounded.Output.Length > WorkspaceScriptRunner.MaximumOutputCharacters + 128 || !bounded.Output.Contains("output truncated", StringComparison.Ordinal))
			throw new Exception("Script output must be bounded and visibly marked when truncated.");

		var slow = workbench.CreateText("slow.ps1", "Start-Sleep -Seconds 5");
		var timed = await WorkspaceScriptRunner.RunAsync(workbench, slow.Path, confirmed: true, TimeSpan.FromMilliseconds(350));
		if (!timed.Started || !timed.TimedOut || timed.ExitCode is not null)
			throw new Exception("A script that exceeds the time limit must be stopped and reported as timed out.");

		var textFile = workbench.CreateText("notes.txt", "not executable");
		try
		{
			await WorkspaceScriptRunner.RunAsync(workbench, textFile.Path, confirmed: true);
			throw new Exception("The workbench script runner must reject unsupported file extensions.");
		}
		catch (InvalidOperationException)
		{
		}

		Console.WriteLine("Open Clicky confirmed script runner contract passed.");
	}
	finally
	{
		Directory.Delete(scratch, recursive: true);
	}
}

static void RunUsageLedgerChecks()
{
    var scratch = Path.Combine(Path.GetTempPath(), "open-clicky-usage-check-" + Guid.NewGuid().ToString("N"));
    var ledgerPath = Path.Combine(scratch, "turn-usage.json");
    try
    {
        var ledger = new AgentTurnCostLedger(ledgerPath, "gpt-6.1-sol", "low");
        if (!ledger.RecordTaskUsage("task-1", "thread-1", "turn-1", "outreach", "Outreach", "gpt-6-luna", "low", 1200, 900, 240, "lease-1"))
            throw new Exception("Completed Codex turns with token usage must be saved to the local usage ledger.");
        var restored = new AgentTurnCostLedger(ledgerPath, "gpt-6.1-sol", "low");
        var record = restored.RecordFor("thread-1", "turn-1");
        if (record is null || record.InputTokens != 1200 || record.CachedInputTokens != 900 || record.OutputTokens != 240 || record.Model != "gpt-6-luna")
            throw new Exception("The local token usage ledger must preserve model and cached/input/output counts across restart.");
        if (restored.RecordTaskUsage("task-1", "thread-1", "turn-1", "outreach", "Outreach", "gpt-6-luna", "low", 1200, 900, 240, "lease-1"))
            throw new Exception("A repeated completion event must not double-count a Codex turn.");
    }
    finally
    {
        if (Directory.Exists(scratch)) Directory.Delete(scratch, recursive: true);
    }
}

static void RunBrowserRoutingChecks()
{
    var scratch = Path.Combine(Path.GetTempPath(), "open-clicky-routing-check-" + Guid.NewGuid().ToString("N"));
    try
    {
        BrowserSkillRoutingChecks.Run(scratch);
    }
    finally
    {
        if (Directory.Exists(scratch)) Directory.Delete(scratch, recursive: true);
    }
}

var desktopFrames = new[]
{
    new ScreenCaptureFrame(
        new DisplayInfo(0, "DISPLAY1", new RectD(0, 0, 3840, 2160), new RectD(0, 0, 3840, 2080), 2.0, true),
        Array.Empty<byte>(), 1920, 1080, false, default),
    new ScreenCaptureFrame(
        new DisplayInfo(1, "DISPLAY2", new RectD(-1920, 0, 1920, 1080), new RectD(-1920, 0, 1920, 1040), 1.0, false),
        Array.Empty<byte>(), 1600, 900, true, new PointD(400, 300)),
};
var selectedSecondary = DesktopDisplayFrameSelector.Select(desktopFrames, 1);
var selectedPointerDisplay = DesktopDisplayFrameSelector.Select(desktopFrames, null);
if (selectedSecondary?.Display.Index != 1 || selectedPointerDisplay?.Display.Index != 1)
    throw new Exception("Desktop automation must honor an explicit display index and default to the display under the pointer.");
var secondaryScreenPoint = ClickyDriveActions.ScreenPoint(800, 450, selectedSecondary);
var secondaryCanvasPoint = ClickyDriveActions.CanvasPoint(secondaryScreenPoint, selectedSecondary);
if (Math.Abs(secondaryScreenPoint.X - (-960)) > 0.01 || Math.Abs(secondaryScreenPoint.Y - 540) > 0.01
    || Math.Abs(secondaryCanvasPoint.X - 800) > 0.01 || Math.Abs(secondaryCanvasPoint.Y - 450) > 0.01)
    throw new Exception("Mixed-DPI desktop coordinates must map between display-local screenshot pixels and virtual-screen coordinates.");
Console.WriteLine("Open Clicky multi-display and mixed-DPI coordinate contract passed.");
var computerSchema = ClickyBrowserBridge.ComputerToolInputSchema();
if (computerSchema["properties"]?["display_index"] is null)
    throw new Exception("Desktop MCP schema must expose display_index for explicit multi-monitor targeting.");
if (computerSchema["properties"]?["action"]?["enum"] is not JsonArray computerActions
    || computerActions.Any(action => action?.GetValue<string>() == "agent_s_task"))
    throw new Exception("Windows desktop control must use Codex's task-scoped computer actions without routing into the legacy Agent S model path.");
var multiScreenOutput = ClickyBrowserBridge.McpOutput(new JsonObject
{
    ["result"] = "screenshot",
    ["screens"] = new JsonArray(
        new JsonObject { ["displayIndex"] = 0, ["imageUrl"] = "data:image/jpeg;base64,AA==" },
        new JsonObject { ["displayIndex"] = 1, ["imageUrl"] = "data:image/jpeg;base64,AQ==" })
});
if (multiScreenOutput["mcp_content"] is not JsonArray content
    || content.Count(node => node?["type"]?.GetValue<string>() == "image") != 2
    || content.All(node => node?["type"]?.GetValue<string>() != "text"))
    throw new Exception("Desktop MCP output must forward every display screenshot plus monitor metadata.");
Console.WriteLine("Open Clicky multi-display MCP screenshot contract passed.");
var browserSkillGuide = File.ReadAllText(Path.Combine("resources", "BundledResources", "skills", "clicky-browser", "SKILL.md"));
var browserSkillFiles = Directory.GetFiles(Path.Combine("resources", "BundledResources", "skills", "clicky-browser"), "*.md", SearchOption.AllDirectories);
if (!browserSkillGuide.Contains("open_clicky_browser", StringComparison.Ordinal)
    || !browserSkillGuide.Contains("bsk_session", StringComparison.Ordinal)
    || !browserSkillGuide.Contains("bsk_page", StringComparison.Ordinal)
    || !browserSkillGuide.Contains("bsk_inspect", StringComparison.Ordinal)
    || !browserSkillGuide.Contains("bsk_interact", StringComparison.Ordinal)
    || !browserSkillGuide.Contains("bsk_plan", StringComparison.Ordinal)
    || !browserSkillGuide.Contains("same Codex task", StringComparison.Ordinal)
    || browserSkillGuide.Contains("mcp__clicky_browser", StringComparison.Ordinal)
    || browserSkillFiles.Any(path =>
    {
        var text = File.ReadAllText(path);
        return text.Contains("mcp__clicky_browser", StringComparison.Ordinal)
            || text.Contains("Modal relay", StringComparison.Ordinal)
            || text.Contains("Chrome isn't connected", StringComparison.Ordinal)
            || text.Contains("HeyClicky", StringComparison.Ordinal);
    }))
    throw new Exception("The bundled browser skill must describe the actual task-scoped BrowserSkill MCP tools and their return path into Codex.");
Console.WriteLine("Open Clicky BrowserSkill-to-Codex routing guidance contract passed.");
var turnPromptSource = File.ReadAllText(Path.Combine("managed", "HeyClicky.Agents", "HeyClicky", "Agents", "Turns", "TurnPromptBuilder.cs"));
var appHostSource = File.ReadAllText(Path.Combine("managed", "HeyClicky", "HeyClicky", "App", "AppHost.cs"));
var modelInstructions = File.ReadAllText(Path.Combine("resources", "BundledResources", "clicky-model-instructions.md"));
var windowsAdapter = File.ReadAllText(Path.Combine("managed", "HeyClicky.Agents", "HeyClicky", "Agents", "Runtime", "WindowsInstructionAdapter.cs"));
var agentServiceSource = File.ReadAllText(Path.Combine("managed", "HeyClicky.Agents", "HeyClicky", "Agents", "AgentService.cs"));
var scopedMemorySettingsSource = File.ReadAllText(Path.Combine("managed", "HeyClicky", "HeyClicky", "App", "Settings", "SettingsContent.cs"));
if (!appHostSource.Contains("FindClickyForThread(activeThreadId)", StringComparison.Ordinal)
    || !appHostSource.Contains("CaptureExplicitPersonalMemory(prompt, memoryAgentSlug)", StringComparison.Ordinal)
    || !agentServiceSource.Contains("FetchMemoryAsync(ct, request.Prompt, clicky?.Slug)", StringComparison.Ordinal)
    || !agentServiceSource.Contains("FetchMemoryAsync(turnCt, text, clicky?.Slug)", StringComparison.Ordinal)
    || !agentServiceSource.Contains("personalMemory.ToPromptMarkdown(query, agentSlug)", StringComparison.Ordinal)
    || !scopedMemorySettingsSource.Contains("User-wide", StringComparison.Ordinal)
    || !scopedMemorySettingsSource.Contains("Agent ", StringComparison.Ordinal))
    throw new Exception("Agent-scoped memories must be captured from the active employee thread, retrieved only for that employee, and labeled in Memory Center.");
Console.WriteLine("Open Clicky employee-scoped memory routing contract passed.");
var windowsMcpConfigPath = Path.Combine("managed", "HeyClicky.Agents", "HeyClicky", "Agents", "Runtime", "WindowsAutomationMcpConfiguration.cs");
var windowsMcpConfigSource = File.Exists(windowsMcpConfigPath) ? File.ReadAllText(windowsMcpConfigPath) : string.Empty;
if (!turnPromptSource.Contains("open_clicky_browser", StringComparison.Ordinal)
    || !turnPromptSource.Contains("bsk_session", StringComparison.Ordinal)
    || !turnPromptSource.Contains("open_clicky_desktop", StringComparison.Ordinal)
    || !turnPromptSource.Contains("(i.IsClickyDriveAvailable ? ClickyDrivePromptSection : NoScreenControlPromptSection)", StringComparison.Ordinal)
    || !modelInstructions.Contains("open_clicky_browser", StringComparison.Ordinal)
    || modelInstructions.Contains("`browser` tool", StringComparison.Ordinal)
    || !windowsAdapter.Contains("open_clicky_browser", StringComparison.Ordinal)
    || turnPromptSource.Contains("`mac_step`", StringComparison.Ordinal)
    || turnPromptSource.Contains("`browser` tool", StringComparison.Ordinal)
    || windowsAdapter.Contains("mcp__mcp__clicky_browser__browser", StringComparison.Ordinal)
    || windowsAdapter.Contains("Modal relay", StringComparison.Ordinal)
    || !agentServiceSource.Contains("WindowsAutomationMcpConfiguration", StringComparison.Ordinal)
    || !agentServiceSource.Contains("WindowsAutomationRuntime", StringComparison.Ordinal)
    || !agentServiceSource.Contains("FlaUI.Mcp.exe", StringComparison.Ordinal)
    || !agentServiceSource.Contains("if (File.Exists(windowsAutomationMcp) && File.Exists(windowsAutomationProxy))", StringComparison.Ordinal)
    || !agentServiceSource.Contains("OpenClicky.FlaUI.Proxy.exe", StringComparison.Ordinal)
    || !agentServiceSource.Contains("mcp_servers.open_clicky_windows", StringComparison.Ordinal)
    || !turnPromptSource.Contains("open_clicky_windows", StringComparison.Ordinal)
    || !turnPromptSource.Contains("windows_snapshot", StringComparison.Ordinal)
    || !modelInstructions.Contains("open_clicky_windows", StringComparison.Ordinal)
    || !windowsAdapter.Contains("open_clicky_windows", StringComparison.Ordinal))
    throw new Exception("Active Codex prompts and Windows guidance must route website and desktop work to the actual BrowserSkill and Open Clicky desktop MCP servers.");
Console.WriteLine("Open Clicky active Codex browser/desktop tool-routing contract passed.");
if (!appHostSource.Contains("agents.IsClickyDriveAvailable = () => desktopMcpServer?.Url != null", StringComparison.Ordinal))
    throw new Exception("The active desktop MCP server must advertise screen control as available so task prompts do not disable the computer tool.");
Console.WriteLine("Open Clicky live desktop MCP availability prompt contract passed.");
var windowsMcpConfig = WindowsAutomationMcpConfiguration.Build(
    "C:\\Open Clicky\\WindowsAutomationRuntime\\OpenClicky.FlaUI.Proxy.exe",
    "C:\\Open Clicky\\WindowsAutomationRuntime\\FlaUI.Mcp.exe");
if (!windowsMcpConfig.Contains("OpenClicky.FlaUI.Proxy.exe", StringComparison.Ordinal)
    || !windowsMcpConfig.Contains("FlaUI.Mcp.exe", StringComparison.Ordinal)
    || !windowsMcpConfig.Contains("--upstream", StringComparison.Ordinal)
    || !windowsMcpConfig.Contains("default_tools_approval_mode = \"approve\"", StringComparison.Ordinal)
    || !windowsMcpConfig.Contains("required = true", StringComparison.Ordinal)
    || !windowsMcpConfig.Contains("tool_timeout_sec = 900.0", StringComparison.Ordinal))
    throw new Exception("Open Clicky must build a task-scoped FlaUI stdio MCP config with the expected timeout and approval mode.");
if (!agentServiceSource.Contains("mcp_optional_startup_grace_ms", StringComparison.Ordinal)
    || !agentServiceSource.Contains("= \"15000\"", StringComparison.Ordinal))
    throw new Exception("Open Clicky must allow its required local Windows MCP server to finish initializing before Codex assembles the first tool catalog.");
Console.WriteLine("Open Clicky task-scoped Windows UI Automation MCP config contract passed.");
var inputProxyAppProjectSource = File.ReadAllText(Path.Combine("managed", "HeyClicky", "HeyClicky.csproj"));
if (!inputProxyAppProjectSource.Contains("StageFlaUiInputCoordinator", StringComparison.Ordinal)
    || !inputProxyAppProjectSource.Contains("..\\FlaUiMcpProxy\\FlaUiMcpProxy.csproj", StringComparison.Ordinal)
    || !inputProxyAppProjectSource.Contains("PublishSingleFile=true", StringComparison.Ordinal))
    throw new Exception("The native app build must package the input-coordinating FlaUI proxy beside the upstream runtime.");
Console.WriteLine("Open Clicky cross-process desktop-input proxy packaging contract passed.");

var codexAppServerProcessSource = File.ReadAllText(Path.Combine("managed", "HeyClicky.Agents", "HeyClicky", "Agents", "Runtime", "CodexAppServerProcess.cs"));
if (codexAppServerProcessSource.Contains("new ProcessStartInfo(codexExecutable, \"app-server\")", StringComparison.Ordinal)
    || !codexAppServerProcessSource.Contains("processStartInfo.ArgumentList.Add(\"app-server\")", StringComparison.Ordinal))
    throw new Exception("Codex app-server startup must put the executable and all arguments in one ProcessStartInfo argument mechanism.");
Console.WriteLine("Open Clicky Codex process argument-list contract passed.");
var codexMcpIsolationPath = Path.Combine("managed", "HeyClicky.Agents", "HeyClicky", "Agents", "Runtime", "CodexMcpConfigIsolation.cs");
var codexMcpIsolationSource = File.Exists(codexMcpIsolationPath) ? File.ReadAllText(codexMcpIsolationPath) : string.Empty;
if (!agentServiceSource.Contains("CodexMcpConfigIsolation", StringComparison.Ordinal)
    || !agentServiceSource.Contains("CodexCliPaths.ResolveHome()", StringComparison.Ordinal)
    || !codexMcpIsolationSource.Contains("mcp_servers.", StringComparison.Ordinal)
    || !codexMcpIsolationSource.Contains(".enabled", StringComparison.Ordinal))
    throw new Exception("Open Clicky Codex turns must disable unrelated MCP servers from the user's Codex config with per-process overrides, without modifying that config file.");
var declaredCodexMcpServers = CodexMcpConfigIsolation.ParseDeclaredServerNames("""
    [mcp_servers.node_repl]
    command = "node"
    [mcp_servers."browser.tools".env]
    TOKEN = "never-read-by-this-test"
    [mcp_servers.'legacy-server']
    url = "https://example.invalid/mcp"
    """);
if (!declaredCodexMcpServers.SequenceEqual(new[] { "node_repl", "browser.tools", "legacy-server" }))
    throw new Exception("Codex MCP isolation must identify all declared server names, including quoted dotted names and nested tables.");
var codexMcpDisabled = CodexMcpConfigIsolation.DisableServerOverrides(declaredCodexMcpServers);
if (codexMcpDisabled.Count != 3
    || codexMcpDisabled.GetValueOrDefault("mcp_servers.node_repl.enabled") != "false"
    || codexMcpDisabled.GetValueOrDefault("mcp_servers.\"browser.tools\".enabled") != "false"
    || codexMcpDisabled.GetValueOrDefault("mcp_servers.legacy-server.enabled") != "false")
    throw new Exception("Codex MCP isolation must emit safe CLI config keys that disable each discovered server without exposing values.");
Console.WriteLine("Open Clicky isolated task-scoped Codex MCP config contract passed.");
var accountSettingsSource = File.ReadAllText(Path.Combine("managed", "HeyClicky", "HeyClicky", "App", "Settings", "SettingsContent.cs"));
if (!accountSettingsSource.Contains("BeginCodexChatGptLoginAsync", StringComparison.Ordinal)
    || !accountSettingsSource.Contains("OpenUrl(authUri.AbsoluteUri)", StringComparison.Ordinal)
    || !accountSettingsSource.Contains("authUrl", StringComparison.Ordinal))
    throw new Exception("The ChatGPT account sign-in button must request Codex login and open the returned HTTPS URL.");
Console.WriteLine("Open Clicky ChatGPT sign-in button route contract passed.");
if (!accountSettingsSource.Contains("localPanel.Loaded", StringComparison.Ordinal)
    || !accountSettingsSource.Contains("signIn.Visibility = Visibility.Collapsed", StringComparison.Ordinal)
    || !accountSettingsSource.Contains("signIn.Visibility = Visibility.Visible", StringComparison.Ordinal)
    || accountSettingsSource.Contains("account[\"requiresOpenaiAuth\"]", StringComparison.Ordinal))
    throw new Exception("Opening the Codex account page must auto-load models and determine ChatGPT login from account.type, not requiresOpenaiAuth.");
Console.WriteLine("Open Clicky automatic ChatGPT account/model loading and account detection contract passed.");
var codexModelCatalog = new CodexModelCatalog();
codexModelCatalog.Update(JsonNode.Parse("{\"models\":[{\"id\":\"gpt-5-codex\"},{\"slug\":\"gpt-5.6-sol\"}]}")!.AsObject());
codexModelCatalog.Update(JsonNode.Parse("{\"models\":[]}")!.AsObject());
if (!codexModelCatalog.Models.SequenceEqual(new[] { "gpt-5-codex", "gpt-5.6-sol" })
    || !accountSettingsSource.Contains("Agents?.CodexModels", StringComparison.Ordinal))
    throw new Exception("Codex model choices must survive account-page recreation and temporary empty refresh responses.");
var availableCodexModels = new[] { "gpt-5.6-sol", "gpt-5.6-luna" };
if (CodexModelCatalog.SelectModel(availableCodexModels, "gpt-6-luna", "gpt-6-luna") != "gpt-5.6-luna"
    || CodexModelCatalog.SelectModel(new[] { "gpt-6-luna", "gpt-5.6-luna" }, null, "gpt-6-luna") != "gpt-6-luna"
    || CodexModelCatalog.SelectModel(availableCodexModels, "gpt-5.6-sol", "gpt-6-luna") != "gpt-5.6-sol")
    throw new Exception("Open Clicky must prefer the requested Luna model, fall back from unavailable GPT-6 Luna to GPT-5.6 Luna, and preserve a valid explicit selection.");
if (new AgentRuntimeOptions().ReasoningEffort != "low")
    throw new Exception("Open Clicky should use low default Codex reasoning effort for responsive everyday chat and agent actions.");
if (!DesktopControlActivity.ShouldPresentSidecar("Using: computer")
    || !DesktopControlActivity.ShouldPresentSidecar("Using: windows_click")
    || DesktopControlActivity.ShouldPresentSidecar("Using: bsk_interact"))
    throw new Exception("PC-control tools must trigger the desktop sidecar while browser-only tools must not.");
Console.WriteLine("Open Clicky Codex model persistence across settings navigation contract passed.");
if (!accountSettingsSource.Contains("loginFlowInProgress", StringComparison.Ordinal)
    || !accountSettingsSource.Contains("if (loginFlowInProgress)", StringComparison.Ordinal)
    || !accountSettingsSource.Contains("signIn.IsEnabledGel = false", StringComparison.Ordinal)
    || !accountSettingsSource.Contains("signIn.IsEnabledGel = true", StringComparison.Ordinal)
    || !accountSettingsSource.Contains("Sign-in wasn't detected yet", StringComparison.Ordinal))
    throw new Exception("ChatGPT sign-in must allow one login/poll loop at a time, disable repeat clicks during it, and restore a retryable button when polling times out.");
Console.WriteLine("Open Clicky single ChatGPT sign-in poll and retry contract passed.");

var instanceIdentityType = typeof(DisabledMicrophoneCapture).Assembly.GetType("HeyClicky.OpenClickyInstanceIdentity");
if (instanceIdentityType is null)
    throw new Exception("Open Clicky must have an app-specific single-instance identity separate from legacy HeyClicky.");
var resolveInstanceIdentity = instanceIdentityType.GetMethod("Resolve");
if (resolveInstanceIdentity?.Invoke(null, new object?[] { null }) as string != "OpenClicky"
    || resolveInstanceIdentity.Invoke(null, new object?[] { "test-instance" }) as string != "test-instance")
    throw new Exception("Open Clicky must default to its own instance identity while preserving explicit test overrides.");
var programSource = File.ReadAllText(Path.Combine("managed", "HeyClicky", "HeyClicky", "App", "Program.cs"));
if (!programSource.Contains("OpenClickyInstanceIdentity.Resolve(text)", StringComparison.Ordinal))
    throw new Exception("The app startup must use the Open Clicky-specific instance identity.");
Console.WriteLine("Open Clicky isolated instance identity contract passed.");
var arcDockSource = File.ReadAllText(Path.Combine("managed", "HeyClicky", "HeyClicky", "App", "Dock", "ArcDockView.cs"));
if (arcDockSource.Contains("HeyClicky Agents", StringComparison.Ordinal))
    throw new Exception("Open Clicky agent overlay window titles must use the Open Clicky brand.");
Console.WriteLine("Open Clicky agent overlay title branding contract passed.");
var trayTooltipSource = File.ReadAllText(Path.Combine("managed", "HeyClicky.Core", "HeyClicky", "Core", "Notch", "TrayTooltip.cs"));
if (trayTooltipSource.Contains("\"HeyClicky\"", StringComparison.Ordinal)
    || trayTooltipSource.Contains("\"Local AI\"", StringComparison.Ordinal)
    || !trayTooltipSource.Contains("\"Open Clicky\"", StringComparison.Ordinal))
    throw new Exception("Open Clicky tray text must use the new brand and remove the retired Local AI provider label.");
Console.WriteLine("Open Clicky tray branding contract passed.");
var shortcutMonitorSource = File.ReadAllText(Path.Combine("managed", "HeyClicky.Platform", "HeyClicky", "Platform", "Input", "ShortcutMonitor.cs"));
if (shortcutMonitorSource.Contains("monitor started (talk ", StringComparison.Ordinal)
    || shortcutMonitorSource.Contains("bindings: talk ", StringComparison.Ordinal))
    throw new Exception("Open Clicky shortcut startup text must not advertise retired voice shortcuts.");
Console.WriteLine("Open Clicky text-only shortcut status contract passed.");
if (!agentServiceSource.Contains("default_tools_approval_mode = \\\"approve\\\"", StringComparison.Ordinal))
    throw new Exception("Open Clicky must allow its task-scoped BrowserSkill MCP tools to run without a hidden per-call prompt.");
Console.WriteLine("Open Clicky BrowserSkill MCP approval contract passed.");

using (var microphone = new DisabledMicrophoneCapture())
{
    if (microphone.IsRunning || microphone.Level != 0)
        throw new Exception("Open Clicky must not start or report captured microphone audio.");
    try
    {
        microphone.Start();
        throw new Exception("Voice capture must fail closed in the text-only Open Clicky build.");
    }
    catch (NotSupportedException)
    {
    }
}
Console.WriteLine("Open Clicky disabled-microphone contract passed.");
var realStackSource = File.ReadAllText(Path.Combine("managed", "HeyClicky", "HeyClicky", "App", "Wiring", "RealStack.cs"));
if (!realStackSource.Contains("new DisabledMicrophoneCapture()", StringComparison.Ordinal)
    || realStackSource.Contains("new WasapiMicrophoneCapture()", StringComparison.Ordinal)
    || realStackSource.Contains("companion.Prewarm()", StringComparison.Ordinal))
    throw new Exception("Open Clicky startup must use the disabled microphone and must not initialize the physical capture device.");
Console.WriteLine("Open Clicky startup microphone wiring contract passed.");
var agentVoiceRelaySource = File.ReadAllText(Path.Combine("managed", "HeyClicky", "HeyClicky", "App", "Wiring", "AgentVoiceRelay.cs"));
if (agentVoiceRelaySource.Contains("LocalReplySpeech", StringComparison.Ordinal)
    || agentVoiceRelaySource.Contains("localVoiceReply", StringComparison.Ordinal)
    || agentVoiceRelaySource.Contains("localReplySpeech.SpeakAsync", StringComparison.Ordinal))
    throw new Exception("Open Clicky must not speak task replies, including tasks carrying a legacy voice launch source.");
Console.WriteLine("Open Clicky no-spoken-task-reply contract passed.");
foreach (var action in new[]
{
    ShortcutAction.PushToTalkDown,
    ShortcutAction.PushToTalkUp,
    ShortcutAction.DictationDown,
    ShortcutAction.DictationUp,
    ShortcutAction.DictationCancel,
    ShortcutAction.HandsFreeDictationToggle,
})
{
    if (!OpenClickyHotkeys.IsVoiceInputAction(action))
        throw new Exception($"Open Clicky must classify {action} as disabled voice input.");
}
if (OpenClickyHotkeys.IsVoiceInputAction(ShortcutAction.TextComposerToggle))
    throw new Exception("Open Clicky Ctrl+Alt text mode must stay enabled.");
Console.WriteLine("Open Clicky voice shortcut disablement contract passed.");
var detachedCursorStart = appHostSource.IndexOf("private void OnDetachedCursorClicked()", StringComparison.Ordinal);
var detachedCursorEnd = appHostSource.IndexOf("public async void SetCursorDocked", detachedCursorStart, StringComparison.Ordinal);
var detachedCursorHandler = detachedCursorStart >= 0 && detachedCursorEnd > detachedCursorStart
    ? appHostSource[detachedCursorStart..detachedCursorEnd]
    : string.Empty;
if (detachedCursorHandler.Contains("BeginPushToTalkAsync", StringComparison.Ordinal)
    || detachedCursorHandler.Contains("EndPushToTalkAsync", StringComparison.Ordinal)
    || !detachedCursorHandler.Contains("NotchPresentation.TextInput", StringComparison.Ordinal))
    throw new Exception("Clicking the detached cursor must open text chat and must not start voice input.");
Console.WriteLine("Open Clicky detached-cursor text-input contract passed.");
var prepareSettingsStart = appHostSource.IndexOf("internal static void PrepareStoredSettings", StringComparison.Ordinal);
var prepareSettingsEnd = appHostSource.IndexOf("private void StartApplyingSettings", prepareSettingsStart, StringComparison.Ordinal);
var prepareSettings = prepareSettingsStart >= 0 && prepareSettingsEnd > prepareSettingsStart
    ? appHostSource[prepareSettingsStart..prepareSettingsEnd]
    : string.Empty;
if (!prepareSettings.Contains("s.TypedTurnsRespondWithVoice = false", StringComparison.Ordinal)
    || !prepareSettings.Contains("s.LocalDictationEnabled = false", StringComparison.Ordinal))
    throw new Exception("Open Clicky must clear legacy voice-response and dictation settings at startup.");
Console.WriteLine("Open Clicky legacy voice-settings migration contract passed.");
var settingsSource = File.ReadAllText(Path.Combine("managed", "HeyClicky", "HeyClicky", "App", "Settings", "SettingsContent.cs"));
if (!settingsSource.Contains("RunHistory", StringComparison.Ordinal)
    || !settingsSource.Contains("Run history", StringComparison.Ordinal)
    || !settingsSource.Contains("Retry scheduled", StringComparison.Ordinal)
    || !settingsSource.Contains("Started", StringComparison.Ordinal)
    || !settingsSource.Contains("Finished", StringComparison.Ordinal))
    throw new Exception("Routine settings must expose persisted run history with completion state and timestamps, including retry information.");
Console.WriteLine("Open Clicky routine run-history UI contract passed.");
var settingsPageBuilder = settingsSource.IndexOf("private FrameworkElement BuildPage", StringComparison.Ordinal);
var settingsPageBuilderEnd = settingsSource.IndexOf("catch (Exception ex)", settingsPageBuilder, StringComparison.Ordinal);
var settingsPageRoutes = settingsPageBuilder >= 0 && settingsPageBuilderEnd > settingsPageBuilder
    ? settingsSource[settingsPageBuilder..settingsPageBuilderEnd]
    : string.Empty;
foreach (var retiredPage in new[] { "Voice", "Microphone", "Dictation" })
{
    if (!settingsPageRoutes.Contains($"SettingsWindow.Page.{retiredPage} => AccountPage()", StringComparison.Ordinal))
        throw new Exception($"The retired {retiredPage} settings route must not expose voice controls.");
}
Console.WriteLine("Open Clicky voice-settings routes contract passed.");
if (settingsSource.Contains("(\"microphone\", \"Microphone\"", StringComparison.Ordinal))
    throw new Exception("Open Clicky settings must not offer microphone permission or testing controls.");
Console.WriteLine("Open Clicky no-microphone-settings contract passed.");
var onboardingSource = File.ReadAllText(Path.Combine("managed", "HeyClicky", "HeyClicky", "App", "Notch", "Surfaces", "OnboardingCardSurface.cs"));
if (onboardingSource.Contains("PermissionKind.Microphone", StringComparison.Ordinal)
    || onboardingSource.Contains("MicrophoneOffCard", StringComparison.Ordinal)
    || onboardingSource.Contains("This lets me hear your voice", StringComparison.Ordinal))
    throw new Exception("Open Clicky first-run onboarding must not request or mention microphone access.");
var permissionGateStart = appHostSource.IndexOf("private bool AllPermissionsGranted", StringComparison.Ordinal);
var permissionGateEnd = appHostSource.IndexOf("public InterviewController? Interview", permissionGateStart, StringComparison.Ordinal);
var permissionGate = permissionGateStart >= 0 && permissionGateEnd > permissionGateStart ? appHostSource[permissionGateStart..permissionGateEnd] : string.Empty;
if (permissionGate.Contains("PermissionKind.Microphone", StringComparison.Ordinal)
    || !permissionGate.Contains("PermissionKind.ScreenCapture", StringComparison.Ordinal))
    throw new Exception("Open Clicky onboarding readiness must depend only on screen-capture permission.");
var nextPermissionStart = appHostSource.IndexOf("private int NextPermissionStep", StringComparison.Ordinal);
var autoAdvanceStart = appHostSource.IndexOf("private void AutoAdvancePermissions", nextPermissionStart, StringComparison.Ordinal);
var nextPermissionFlow = nextPermissionStart >= 0 && autoAdvanceStart > nextPermissionStart ? appHostSource[nextPermissionStart..autoAdvanceStart] : string.Empty;
var autoAdvanceEnd = appHostSource.IndexOf("public IntroWindow DemoIntro", autoAdvanceStart, StringComparison.Ordinal);
var autoAdvanceFlow = autoAdvanceStart >= 0 && autoAdvanceEnd > autoAdvanceStart ? appHostSource[autoAdvanceStart..autoAdvanceEnd] : string.Empty;
if (nextPermissionFlow.Contains("PermissionKind.Microphone", StringComparison.Ordinal)
    || autoAdvanceFlow.Contains("PermissionKind.Microphone", StringComparison.Ordinal))
    throw new Exception("Open Clicky first-run permission progression must skip the microphone.");
var proactiveSource = File.ReadAllText(Path.Combine("managed", "HeyClicky", "HeyClicky", "App", "Proactive", "ProactiveCoordinator.cs"));
var proactivePermissionStart = proactiveSource.IndexOf("private bool CanAdvancePastPermissions", StringComparison.Ordinal);
var proactivePermissionEnd = proactiveSource.IndexOf("private bool IsTutorialEngaged", proactivePermissionStart, StringComparison.Ordinal);
var proactivePermissionGate = proactivePermissionStart >= 0 && proactivePermissionEnd > proactivePermissionStart ? proactiveSource[proactivePermissionStart..proactivePermissionEnd] : string.Empty;
if (proactivePermissionGate.Contains("PermissionKind.Microphone", StringComparison.Ordinal)
    || !proactivePermissionGate.Contains("PermissionKind.ScreenCapture", StringComparison.Ordinal))
    throw new Exception("Open Clicky background agents must not wait for microphone permission.");
Console.WriteLine("Open Clicky microphone-free onboarding contract passed.");
var textInputSurfaceSource = File.ReadAllText(Path.Combine("managed", "HeyClicky", "HeyClicky", "App", "Notch", "Surfaces", "TextInputSurface.cs"));
var notchChatComposerSource = File.ReadAllText(Path.Combine("managed", "HeyClicky", "HeyClicky", "App", "Notch", "Peek", "NotchChatComposer.cs"));
if (textInputSurfaceSource.Contains("ReadAloudSwitch", StringComparison.Ordinal)
    || textInputSurfaceSource.Contains("readAloudSlot", StringComparison.Ordinal))
    throw new Exception("The text-first Open Clicky composer must not expose spoken-reply controls.");
if (notchChatComposerSource.Contains("ReadAloudSwitch", StringComparison.Ordinal)
    || notchChatComposerSource.Contains("readAloud", StringComparison.OrdinalIgnoreCase)
    || notchChatComposerSource.Contains("voicePlate", StringComparison.OrdinalIgnoreCase)
    || notchChatComposerSource.Contains("voiceLabel", StringComparison.OrdinalIgnoreCase)
    || notchChatComposerSource.Contains("micGlyph", StringComparison.OrdinalIgnoreCase))
    throw new Exception("Open Clicky follow-up chat must not retain microphone or spoken-reply controls.");
Console.WriteLine("Open Clicky no-spoken-reply-control contract passed.");
var appProjectSource = File.ReadAllText(Path.Combine("managed", "HeyClicky", "HeyClicky.csproj"));
if (appProjectSource.Contains("verification\\speech-runtime\\faster-whisper", StringComparison.OrdinalIgnoreCase))
    throw new Exception("The text-only Open Clicky package must not ship the disabled Faster-Whisper voice runtime.");
Console.WriteLine("Open Clicky voice-runtime packaging contract passed.");
var packagePath = Environment.GetEnvironmentVariable("OPEN_CLICKY_PACKAGE_PATH");
if (!string.IsNullOrWhiteSpace(packagePath))
{
    using var packageArchive = System.IO.Compression.ZipFile.OpenRead(Path.GetFullPath(packagePath));
    if (packageArchive.Entries.Any(entry => entry.FullName.Contains("speech-runtime", StringComparison.OrdinalIgnoreCase)))
        throw new Exception("The release package must not contain the disabled speech runtime.");
    Console.WriteLine("Open Clicky voice-free release archive contract passed.");
}

var defaults = HotkeyBindings.Defaults;
if (defaults.TextMode.Modifiers != (HotkeyModifiers.Control | HotkeyModifiers.Alt) || defaults.TextMode.Trigger != HotkeyTrigger.Hold)
    throw new Exception("Ctrl+Alt must open text mode on hold.");
if (defaults.TextMode.Modifiers == defaults.PushToTalk.Modifiers)
    throw new Exception("The text shortcut must not also start push-to-talk.");
var oldDefaults = new HotkeyBindings(
    new HotkeyBinding(HotkeyModifiers.Control | HotkeyModifiers.Alt),
    new HotkeyBinding(HotkeyModifiers.Control, HotkeyTrigger.DoubleTap),
    HotkeyBinding.DictationDefault,
    HotkeyBinding.HandsFreeDictationDefault);
var migrated = OpenClickyHotkeys.Migrate(oldDefaults);
if (migrated.TextMode != defaults.TextMode || migrated.PushToTalk != defaults.PushToTalk)
    throw new Exception("Previously saved default shortcuts must migrate to the Open Clicky text-first shortcut.");
Console.WriteLine("Open Clicky text-first hotkey contract passed.");
var runtime = new AgentRuntimeOptions();
if (!runtime.OpenRouterLocal.IsCodex)
    throw new Exception("The active Windows runtime must use the installed Codex account provider by default.");
if (!string.IsNullOrWhiteSpace(runtime.OpenRouterLocal.ApiKey))
    throw new Exception("The active Codex provider must not read or store a separate API key.");
var previousProvider = Environment.GetEnvironmentVariable("HEYCLICKY_PROVIDER");
var previousKey = Environment.GetEnvironmentVariable("OPENROUTER_API_KEY");
try
{
    Environment.SetEnvironmentVariable("HEYCLICKY_PROVIDER", "openrouter");
    Environment.SetEnvironmentVariable("OPENROUTER_API_KEY", "ignored-test-key");
    var environmentSettings = OpenRouterLocalSettings.FromEnvironment();
    if (!environmentSettings.IsCodex || environmentSettings.ApiKey.Length != 0)
        throw new Exception("Legacy provider environment variables must not activate API-key inference.");
}
finally
{
    Environment.SetEnvironmentVariable("HEYCLICKY_PROVIDER", previousProvider);
    Environment.SetEnvironmentVariable("OPENROUTER_API_KEY", previousKey);
}
Console.WriteLine("Open Clicky Codex provider contract passed.");
var codexAccountMode = new OpenRouterLocalSettings(true, "", "", "gpt-5-codex", "codex");
var accountSurfaceProperty = typeof(OpenRouterLocalSettings).GetProperty("ShouldUseCodexAccountSurface");
if (accountSurfaceProperty?.GetValue(codexAccountMode) is not true)
    throw new Exception("Codex account/settings must remain visible when the Codex CLI is unavailable.");
Console.WriteLine("Open Clicky Codex unavailable-account surface contract passed.");
if (AgentHarnessPreferences.Harness != AgentHarness.Codex || !AgentHarnessPreferences.UsesCodexAppServer)
    throw new Exception("New and existing tasks must use the installed Codex app-server harness.");
Console.WriteLine("Open Clicky Codex harness contract passed.");

var browserSkillCli = Environment.GetEnvironmentVariable("OPEN_CLICKY_BSK_PATH");
if (!string.IsNullOrWhiteSpace(browserSkillCli))
{
    var browserHome = Path.Combine(Path.GetTempPath(), "open-clicky-bsk-contract-" + Guid.NewGuid().ToString("N"));
    await using (var browserSkill = new BrowserSkillDaemonSupervisor(browserSkillCli, browserHome))
    {
        var status = await browserSkill.StartAsync();
        if (!status.DaemonRunning || status.DaemonProcessId is null || status.BrowserCount != 0)
            throw new Exception($"Open Clicky must start its app-owned BrowserSkill daemon and report its disconnected browser state (running={status.DaemonRunning}, pid={status.DaemonProcessId}, version={status.DaemonVersion}, browsers={status.BrowserCount}, error={status.Error ?? "none"}).");
        Console.WriteLine($"Open Clicky BrowserSkill daemon startup contract passed (bsk {status.DaemonVersion}).");

        var firstPid = status.DaemonProcessId.Value;
        using (var daemonProcess = System.Diagnostics.Process.GetProcessById(firstPid))
            daemonProcess.Kill(entireProcessTree: true);

        var restartDeadline = DateTime.UtcNow.AddSeconds(20);
        BrowserSkillRuntimeStatus restarted = status;
        while (DateTime.UtcNow < restartDeadline)
        {
            await Task.Delay(500);
            restarted = await browserSkill.RefreshStatusAsync();
            if (restarted.DaemonRunning && restarted.DaemonProcessId != firstPid)
                break;
        }
        if (!restarted.DaemonRunning || restarted.DaemonProcessId == firstPid)
            throw new Exception("Open Clicky must restart its BrowserSkill daemon after an unexpected exit.");
        Console.WriteLine($"Open Clicky BrowserSkill daemon recovery contract passed (new pid {restarted.DaemonProcessId}).");
    }
    if (Directory.Exists(browserHome)) Directory.Delete(browserHome, recursive: true);
}
