using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;

namespace HeyClicky.Agents.Harness;

public sealed record AgentHarnessTurnContext
{
	public string Instructions { get; set; }

	public IReadOnlyList<AgentHarnessMcpServer> McpServers { get; set; } = Array.Empty<AgentHarnessMcpServer>();

	public IReadOnlyList<string> SkillDirectories { get; set; } = Array.Empty<string>();

	public string WorkerBaseUrl { get; set; }

	public string SessionToken { get; set; }

	public string? NotePath { get; set; }

	public bool IsKeptThing { get; set; }

	public bool WritesNoteWithTools { get; set; }

	public bool UsesPlanTool { get; set; }

	[CompilerGenerated]
	[SetsRequiredMembers]
	private AgentHarnessTurnContext(AgentHarnessTurnContext original)
	{
		Instructions = original.Instructions;
		McpServers = original.McpServers;
		SkillDirectories = original.SkillDirectories;
		WorkerBaseUrl = original.WorkerBaseUrl;
		SessionToken = original.SessionToken;
		NotePath = original.NotePath;
		IsKeptThing = original.IsKeptThing;
		WritesNoteWithTools = original.WritesNoteWithTools;
		UsesPlanTool = original.UsesPlanTool;
	}

	public AgentHarnessTurnContext()
	{
	}
}
