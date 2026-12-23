using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;

namespace HeyClicky.Agents;

public sealed record AgentLaunchRequest
{
	public string Prompt { get; set; }

	public string? DisplayPrompt { get; set; }

	public IReadOnlyList<byte[]>? ImagesJpeg { get; set; }

	public IReadOnlyList<string>? AttachedFilePaths { get; set; }

	public string? ClickySlug { get; set; }

	public string? JobId { get; set; }

	public string? TargetThreadId { get; set; }

	public bool IsHudFollowUp { get; set; }

	public bool StartsNewJobConversation { get; set; }

	public string? NewClickyName { get; set; }

	public string NewClickyRole { get; set; } = "Helper";

	public string? NewClickyOneLiner { get; set; }

	public string? LaunchContext { get; set; }

	public string LaunchSource { get; set; } = "voice";

	public string UsageContext { get; set; } = "companion";

	public bool IsGeneratedTaskBrief { get; set; }

	public IReadOnlyList<(string User, string Assistant)>? PriorCompanionTurns { get; set; }

	public bool AutoApproveExtraUsage { get; set; }

	public long? ProactiveSuggestionId { get; set; }

	[CompilerGenerated]
	[SetsRequiredMembers]
	private AgentLaunchRequest(AgentLaunchRequest original)
	{
		Prompt = original.Prompt;
		DisplayPrompt = original.DisplayPrompt;
		ImagesJpeg = original.ImagesJpeg;
		AttachedFilePaths = original.AttachedFilePaths;
		ClickySlug = original.ClickySlug;
		JobId = original.JobId;
		TargetThreadId = original.TargetThreadId;
		IsHudFollowUp = original.IsHudFollowUp;
		StartsNewJobConversation = original.StartsNewJobConversation;
		NewClickyName = original.NewClickyName;
		NewClickyRole = original.NewClickyRole;
		NewClickyOneLiner = original.NewClickyOneLiner;
		LaunchContext = original.LaunchContext;
		LaunchSource = original.LaunchSource;
		UsageContext = original.UsageContext;
		IsGeneratedTaskBrief = original.IsGeneratedTaskBrief;
		PriorCompanionTurns = original.PriorCompanionTurns;
		AutoApproveExtraUsage = original.AutoApproveExtraUsage;
		ProactiveSuggestionId = original.ProactiveSuggestionId;
	}

	public AgentLaunchRequest()
	{
	}
}
