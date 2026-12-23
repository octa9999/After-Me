using System;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using System.Text.Json.Serialization;

namespace HeyClicky.Agents.Jobs;

public sealed record ClickyPendingAgentRequest
{
	[JsonConverter(typeof(JsonStringEnumConverter<RequestKind>))]
	public enum RequestKind
	{
		[JsonStringEnumMemberName("computerUse")]
		ComputerUse,
		[JsonStringEnumMemberName("extraUsage")]
		ExtraUsage
	}

	public string ThreadId { get; set; }

	public RequestKind Kind { get; set; }

	public string RequestText { get; set; } = "";

	public string? LeaseId { get; set; }

	public string? LeaseTurnId { get; set; }

	public string? ClickySlug { get; set; }

	public string? JobId { get; set; }

	public string? Title { get; set; }

	public string Prompt { get; set; } = "";

	public string? FinalSummary { get; set; }

	public DateTimeOffset AskedAt { get; set; }

	[CompilerGenerated]
	[SetsRequiredMembers]
	private ClickyPendingAgentRequest(ClickyPendingAgentRequest original)
	{
		ThreadId = original.ThreadId;
		Kind = original.Kind;
		RequestText = original.RequestText;
		LeaseId = original.LeaseId;
		LeaseTurnId = original.LeaseTurnId;
		ClickySlug = original.ClickySlug;
		JobId = original.JobId;
		Title = original.Title;
		Prompt = original.Prompt;
		FinalSummary = original.FinalSummary;
		AskedAt = original.AskedAt;
	}

	public ClickyPendingAgentRequest()
	{
	}
}
