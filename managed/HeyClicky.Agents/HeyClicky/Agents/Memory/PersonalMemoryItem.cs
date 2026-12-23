#nullable enable
using System;

namespace HeyClicky.Agents.Memory;

public enum PersonalMemoryCategory
{
    Preference,
    CommunicationPreference,
    Correction,
    Workflow,
    Project,
    Organization,
    Tool
}

public enum PersonalMemoryScope
{
    User,
    Organization,
    Project,
    Agent
}

public enum PersonalMemorySensitivity
{
    Normal,
    Sensitive
}

public sealed record PersonalMemoryCandidate(string Content, PersonalMemoryCategory Category);

/// <summary>A user-authored durable fact or preference, stored independently from chat transcripts.</summary>
public sealed record PersonalMemoryItem
{
    public string Id { get; init; } = Guid.NewGuid().ToString("N");
    public required string Content { get; init; }
    public required PersonalMemoryCategory Category { get; init; }
    public string Source { get; init; } = "explicit-user-instruction";
    public DateTimeOffset CreatedAtUtc { get; init; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAtUtc { get; init; } = DateTimeOffset.UtcNow;
    public double Confidence { get; init; } = 1.0;
    public PersonalMemoryScope Scope { get; init; } = PersonalMemoryScope.User;
    public string? AgentSlug { get; init; }
    public PersonalMemorySensitivity Sensitivity { get; init; } = PersonalMemorySensitivity.Normal;
    public DateTimeOffset? ExpiresAtUtc { get; init; }
    public string? Organization { get; init; }
    public string? Project { get; init; }
}
