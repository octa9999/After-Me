#nullable enable
using System;
using System.Collections.Generic;

namespace HeyClicky.Agents.Workflows;

public enum LearnedWorkflowReviewState
{
    Draft,
    Approved
}

/// <summary>
/// A user-reviewable workflow learned from an explicitly authorized demonstration.
/// Step data stores semantic targets and variable names, never captured field values.
/// </summary>
public sealed record LearnedWorkflowDefinition
{
    public string Id { get; init; } = Guid.NewGuid().ToString("N");
    public string Name { get; init; } = "";
    public string Purpose { get; init; } = "";
    public LearnedWorkflowReviewState ReviewState { get; init; } = LearnedWorkflowReviewState.Draft;
    public DateTimeOffset CreatedAtUtc { get; init; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAtUtc { get; init; } = DateTimeOffset.UtcNow;
    public IReadOnlyList<string> Preconditions { get; init; } = Array.Empty<string>();
    public IReadOnlyList<string> RequiredApplications { get; init; } = Array.Empty<string>();
    public IReadOnlyList<LearnedWorkflowStep> Steps { get; init; } = Array.Empty<LearnedWorkflowStep>();
    public IReadOnlyList<LearnedWorkflowInput> Inputs { get; init; } = Array.Empty<LearnedWorkflowInput>();
    public IReadOnlyList<string> ExpectedOutputs { get; init; } = Array.Empty<string>();
    public IReadOnlyList<string> ValidationRules { get; init; } = Array.Empty<string>();
    public IReadOnlyList<string> FailureRecovery { get; init; } = Array.Empty<string>();
    public IReadOnlyList<string> ApprovalRequirements { get; init; } = Array.Empty<string>();
}

public sealed record LearnedWorkflowStep(
    int Order,
    string Action,
    string SemanticTarget,
    string? InputName = null,
    string? ExpectedResult = null);

/// <summary>Only the reusable variable schema is stored; values are supplied per run.</summary>
public sealed record LearnedWorkflowInput(string Name, string Label, bool Required);
