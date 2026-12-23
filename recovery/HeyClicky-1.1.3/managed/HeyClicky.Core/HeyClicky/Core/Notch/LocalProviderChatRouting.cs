using System;
using System.Collections.Generic;
using System.Linq;
using HeyClicky;

namespace HeyClicky.Core.Notch;

public enum LocalProviderChatRoute
{
	StartNewTask,
	SteerCurrentTask,
	ContinueTaskThread
}

public sealed record LocalProviderJobCandidate(
	string JobId,
	DateTimeOffset LastActivityAt,
	bool IsRecoverable,
	bool IsWaitingForUser);

/// <summary>Chooses whether a text-only local chat message belongs to its current task.</summary>
public static class LocalProviderChatRouting
{
	public const string SelectedJobIdKey = "clicky.localProviderChat.selectedJob.v1";
	public const string SelectedThreadIdKey = "clicky.localProviderChat.selectedThread.v1";
	public static readonly TimeSpan UnfinishedJobRecoveryWindow = TimeSpan.FromHours(24);

	public static string? RestoreSelectedJobId(string? inMemoryJobId, string? persistedJobId)
	{
		return !string.IsNullOrWhiteSpace(inMemoryJobId) ? inMemoryJobId : persistedJobId;
	}

	public static string? RestoreSelectedThreadId(string? inMemoryThreadId, string? persistedThreadId)
	{
		return !string.IsNullOrWhiteSpace(inMemoryThreadId) ? inMemoryThreadId : persistedThreadId;
	}

	public static string? JobIdForNextSend(LocalProviderChatRoute route, string? selectedJobId, string? launchedJobId)
	{
		return route == LocalProviderChatRoute.StartNewTask ? launchedJobId : selectedJobId ?? launchedJobId;
	}

	public static string? ThreadIdForNextSend(LocalProviderChatRoute route, string? selectedThreadId, string? launchedThreadId)
	{
		return route == LocalProviderChatRoute.StartNewTask ? launchedThreadId : selectedThreadId;
	}

	public static DateTimeOffset LastActivityAt(
		DateTimeOffset createdAt,
		DateTimeOffset? jobFinishedAt,
		DateTimeOffset? lastRunStartedAt,
		DateTimeOffset? lastRunFinishedAt)
	{
		return lastRunFinishedAt ?? lastRunStartedAt ?? jobFinishedAt ?? createdAt;
	}

	public static string? RecoverUnfinishedJobId(
		string prompt,
	IEnumerable<LocalProviderJobCandidate> candidates,
	DateTimeOffset now,
		bool hasAttachments = false,
		bool hasExistingConversationThread = false)
	{
		if (hasAttachments || hasExistingConversationThread || IsExplicitNewTask(prompt))
			return null;

		LocalProviderJobCandidate[] eligible = candidates
			.Where(candidate => !string.IsNullOrWhiteSpace(candidate.JobId)
				&& candidate.IsRecoverable
				&& !candidate.IsWaitingForUser
				&& now >= candidate.LastActivityAt
				&& now - candidate.LastActivityAt <= UnfinishedJobRecoveryWindow)
			.Take(2)
			.ToArray();

		return eligible.Length == 1 ? eligible[0].JobId : null;
	}

	public static LocalProviderChatRoute Choose(
		string prompt,
		bool hasSelectedTask,
		AgentTaskStatus? taskStatus,
		string? threadId,
		bool hasAttachments = false,
		bool hasScreenImages = false)
	{
		if ((!hasSelectedTask && string.IsNullOrWhiteSpace(threadId)) || IsExplicitNewTask(prompt) || hasAttachments)
		{
			return LocalProviderChatRoute.StartNewTask;
		}

		if (taskStatus is AgentTaskStatus.Starting or AgentTaskStatus.Running)
		{
			return LocalProviderChatRoute.SteerCurrentTask;
		}

		return LocalProviderChatRoute.ContinueTaskThread;
	}

	public static bool IsExplicitNewTask(string prompt)
	{
		string normalized = new string(prompt.Select(character => char.IsLetterOrDigit(character) ? char.ToLowerInvariant(character) : ' ').ToArray());
		normalized = " " + string.Join(' ', normalized.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)) + " ";
		return normalized.Contains(" new task ", StringComparison.Ordinal)
			|| normalized.Contains(" new chat ", StringComparison.Ordinal)
			|| normalized.Contains(" new conversation ", StringComparison.Ordinal)
			|| normalized.Contains(" start fresh ", StringComparison.Ordinal)
			|| normalized.Contains(" start a fresh ", StringComparison.Ordinal)
			|| normalized.Contains(" separate task ", StringComparison.Ordinal)
			|| normalized.Contains(" different task ", StringComparison.Ordinal);
	}
}
