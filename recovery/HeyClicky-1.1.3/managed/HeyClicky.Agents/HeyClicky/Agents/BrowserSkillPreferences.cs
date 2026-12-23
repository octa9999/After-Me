using System;

namespace HeyClicky.Agents;

public static class BrowserSkillPreferences
{
    private const string PreferredKey = "browserSkill.preferredInstanceId";
    private const string AliasPrefix = "browserSkill.alias.";

    public static string? PreferredInstanceId
    {
        get => AgentDefaults.String(PreferredKey);
        set => AgentDefaults.Set(PreferredKey, string.IsNullOrWhiteSpace(value) ? null : value);
    }

    public static string? AliasFor(string instanceId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(instanceId);
        return AgentDefaults.String(AliasPrefix + instanceId);
    }

    public static void SetAlias(string instanceId, string? alias)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(instanceId);
        AgentDefaults.Set(AliasPrefix + instanceId, string.IsNullOrWhiteSpace(alias) ? null : alias.Trim());
    }
}
