#nullable enable
using System;
using System.Linq;
using System.Text.RegularExpressions;

namespace HeyClicky.Agents.Memory;

/// <summary>Extracts only user text with an explicit durable-memory signal; it never retains arbitrary turns.</summary>
public static partial class ExplicitPersonalMemoryCapture
{
    private const int MaximumContentLength = 500;

    [GeneratedRegex("^\\s*(?:please\\s+)?remember\\s+that\\s+(?<content>.+)$|^\\s*(?:please\\s+)?remember\\s+this\\s*[:,]\\s*(?<content>.+)$", RegexOptions.IgnoreCase | RegexOptions.Singleline)]
    private static partial Regex RememberPattern();

    [GeneratedRegex("^\\s*(?:from now on|going forward|for future (?:tasks|work|reports|projects))\\s*[:,]?\\s*(?<content>.+)$", RegexOptions.IgnoreCase | RegexOptions.Singleline)]
    private static partial Regex DurableSignalPattern();

    [GeneratedRegex("\\b(?:password|passcode|passphrase|api[ -]?key|access token|oauth|private key|recovery code|social security|credit card|bank account|secret key)\\b", RegexOptions.IgnoreCase)]
    private static partial Regex SensitivePattern();

    public static PersonalMemoryCandidate? TryExtract(string? userText)
    {
        if (string.IsNullOrWhiteSpace(userText)) return null;
        string raw = userText.Trim();
        Match remembered = RememberPattern().Match(raw);
        string candidate;
        if (remembered.Success)
        {
            candidate = remembered.Groups["content"].Value;
        }
        else if ((remembered = DurableSignalPattern().Match(raw)).Success)
        {
            candidate = remembered.Groups["content"].Value;
        }
        else
        {
            return null;
        }

        candidate = OneLine(candidate);
        if (candidate.Length is 0 or > MaximumContentLength || SensitivePattern().IsMatch(candidate)) return null;
        if (candidate.StartsWith("to ", StringComparison.OrdinalIgnoreCase) || candidate.StartsWith("task ", StringComparison.OrdinalIgnoreCase)) return null;

        return new PersonalMemoryCandidate(candidate, CategoryFor(candidate));
    }

    private static PersonalMemoryCategory CategoryFor(string text)
    {
        string value = text.ToLowerInvariant();
        if (value.Contains("instead") || value.Contains("correction") || value.Contains("don't") || value.Contains("do not") || value.Contains("stop ") || value.Contains("never "))
            return PersonalMemoryCategory.Correction;
        if (value.Contains("report") || value.Contains("tone") || value.Contains("response") || value.Contains("reply") || value.Contains("bullet") || value.Contains("concise") || value.Contains("format"))
            return PersonalMemoryCategory.CommunicationPreference;
        if (value.Contains("workflow") || value.Contains("routine") || value.Contains("process") || value.Contains("steps"))
            return PersonalMemoryCategory.Workflow;
        if (value.Contains("project")) return PersonalMemoryCategory.Project;
        if (value.Contains("organization") || value.Contains("company") || value.Contains("client")) return PersonalMemoryCategory.Organization;
        if (value.Contains("tool") || value.Contains("app") || value.Contains("software")) return PersonalMemoryCategory.Tool;
        return PersonalMemoryCategory.Preference;
    }

    private static string OneLine(string value) => string.Join(" ", value
        .Where(character => !char.IsControl(character) || character is '\r' or '\n' or '\t')
        .ToArray()
        .AsSpan()
        .ToString()
        .Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
}
