using System;
using System.IO;
using HeyClicky.Agents.Runtime;

namespace HeyClicky.Agents;

public sealed class AgentRuntimeOptions
{
	public OpenRouterLocalSettings OpenRouterLocal { get; set; } = OpenRouterLocalSettings.CodexDefaults;

	public string CodexHome { get; set; } = AppPaths.Combine("codex-home");

	public string ProjectsRoot { get; set; } = AppPaths.DocumentsRoot;

	public string StateDirectory { get; set; } = AppPaths.Combine("agents");

	public string RuntimeDirectory { get; set; } = EnvOr("HEYCLICKY_CODEX_RUNTIME", Path.Combine(AppContext.BaseDirectory, "CodexRuntime"));

	public string HarnessRuntimeDirectory { get; set; } = Path.Combine(AppContext.BaseDirectory, "HarnessRuntime");

	public string BundledResourcesDirectory { get; set; } = Path.Combine(AppContext.BaseDirectory, "BundledResources");

	public string Model { get; set; } = EnvOr("CLICKY_LOCAL_CODEX_MODEL", "gpt-6-luna");

	public string ReasoningEffort { get; set; } = ValidEffort(Environment.GetEnvironmentVariable("CLICKY_LOCAL_CODEX_REASONING_EFFORT")) ?? "low";

	public int AutoCompactTokenLimit { get; set; } = 160000;

	public int MaxConcurrentTasks { get; set; } = 5;

	public TimeSpan SessionTokenRefreshMargin { get; set; } = TimeSpan.FromMinutes(30L);

	public TimeSpan ModalKeepWarmInterval { get; set; } = ModalEndpointKeepWarmService.DefaultPingInterval;

	public bool AutoApproveExtraUsage { get; set; }

	public string? ObsidianVaultPath { get; set; }

	public bool EnableRoutines { get; set; } = true;

	public string CodexExecutablePath => CodexCliPaths.ResolveExecutable();

	private static string EnvOr(string name, string fallback)
	{
		string text = Environment.GetEnvironmentVariable(name)?.Trim();
		if (!string.IsNullOrEmpty(text))
		{
			return text;
		}
		return fallback;
	}

	private static string? ValidEffort(string? v)
	{
		switch (v?.Trim())
		{
		case "low":
		case "medium":
		case "high":
		case "xhigh":
			return v.Trim();
		default:
			return null;
		}
	}
}
