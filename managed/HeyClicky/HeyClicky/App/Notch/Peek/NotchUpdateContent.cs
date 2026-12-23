using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;

namespace HeyClicky.App.Notch.Peek;

public sealed record NotchUpdateContent
{
	public string RailKey { get; set; }

	public string? ClickySlug { get; set; }

	public string? JobId { get; set; }

	public string? ThreadId { get; set; }

	public string Title { get; set; }

	public string? Summary { get; set; }

	public NotchUpdateRequest? Request { get; set; }

	public NotchUpdateReadyOutput? ReadyOutput { get; set; }

	public IReadOnlyList<string> Files { get; set; } = Array.Empty<string>();

	public bool IsStopped { get; set; }

	public string? RoutineBadge { get; set; }

	public string? RoutineTitle { get; set; }

	[CompilerGenerated]
	[SetsRequiredMembers]
	private NotchUpdateContent(NotchUpdateContent original)
	{
		RailKey = original.RailKey;
		ClickySlug = original.ClickySlug;
		JobId = original.JobId;
		ThreadId = original.ThreadId;
		Title = original.Title;
		Summary = original.Summary;
		Request = original.Request;
		ReadyOutput = original.ReadyOutput;
		Files = original.Files;
		IsStopped = original.IsStopped;
		RoutineBadge = original.RoutineBadge;
		RoutineTitle = original.RoutineTitle;
	}

	public NotchUpdateContent()
	{
	}
}
