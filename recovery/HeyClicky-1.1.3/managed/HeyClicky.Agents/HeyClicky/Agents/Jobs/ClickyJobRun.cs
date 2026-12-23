using System;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;

namespace HeyClicky.Agents.Jobs;

public sealed record ClickyJobRun
{
	public string? ThreadId { get; set; }

	public DateTimeOffset StartedAt { get; set; }

	public string Ask { get; set; }

	public DateTimeOffset? FinishedAt { get; set; }

	public ClickyJobOutcome Outcome { get; set; }

	public string? Summary { get; set; }

	[CompilerGenerated]
	[SetsRequiredMembers]
	private ClickyJobRun(ClickyJobRun original)
	{
		ThreadId = original.ThreadId;
		StartedAt = original.StartedAt;
		Ask = original.Ask;
		FinishedAt = original.FinishedAt;
		Outcome = original.Outcome;
		Summary = original.Summary;
	}

	public ClickyJobRun()
	{
	}
}
