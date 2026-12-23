#nullable enable
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Json;

namespace HeyClicky.Agents.Workflows;

/// <summary>
/// Projects a BrowserSkill semantic trace into a small, reviewable workflow draft.
/// It deliberately does not copy observations, typed values, screenshots, or raw trace data.
/// </summary>
public static class LearnedWorkflowTraceImporter
{
    public const int MaximumTraceBytes = 8 * 1024 * 1024;
    private static readonly HashSet<string> SupportedActions = new(StringComparer.OrdinalIgnoreCase)
    {
        "navigate", "click", "hover", "fill", "type", "select", "selection", "press", "entry",
        "back", "forward", "reload", "scroll", "wait", "wait_for_element", "switch_tab", "form_submit"
    };

    public static LearnedWorkflowDefinition Import(string tracePath, string name, string purpose, string browserName = "Browser")
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(tracePath);
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentException.ThrowIfNullOrWhiteSpace(purpose);
        var info = new FileInfo(Path.GetFullPath(tracePath));
        if (!info.Exists) throw new FileNotFoundException("The BrowserSkill trace was not found.", tracePath);
        if (info.Length is <= 0 or > MaximumTraceBytes) throw new InvalidDataException("The BrowserSkill trace is empty or exceeds the import size limit.");

        using JsonDocument document = JsonDocument.Parse(File.ReadAllBytes(info.FullName), new JsonDocumentOptions { MaxDepth = 32 });
        JsonElement root = document.RootElement;
        if (root.ValueKind != JsonValueKind.Object) throw new InvalidDataException("The BrowserSkill trace must be a JSON object.");
        if (!TryGetArray(root, "steps", out JsonElement steps) && !TryGetArray(root, "actions", out steps))
            throw new InvalidDataException("The BrowserSkill trace does not contain a supported semantic step list.");
        if (steps.GetArrayLength() is 0 or > LearnedWorkflowStore.MaximumStepsPerWorkflow)
            throw new InvalidDataException($"The trace must contain between 1 and {LearnedWorkflowStore.MaximumStepsPerWorkflow} steps.");

        var workflowSteps = new List<LearnedWorkflowStep>();
        var inputs = new List<LearnedWorkflowInput>();
        var approvalRequirements = new List<string>();
        int order = 0;
        foreach (JsonElement rawStep in steps.EnumerateArray())
        {
            if (rawStep.ValueKind != JsonValueKind.Object) continue;
            string? action = ReadAction(rawStep);
            if (action is null || !SupportedActions.Contains(action)) continue;
            JsonElement step = rawStep.TryGetProperty(action, out JsonElement taggedPayload) && taggedPayload.ValueKind == JsonValueKind.Object
                ? taggedPayload : rawStep;
            bool sensitive = IsTrue(rawStep, "sensitive") || IsTrue(step, "sensitive") || IsSensitiveStep(step);
            order++;

            if (action.Equals("navigate", StringComparison.OrdinalIgnoreCase))
            {
                string origin = ReadOrigin(step);
                workflowSteps.Add(new LearnedWorkflowStep(order, "Navigate", origin.Length > 0 ? origin : "Browser page", ExpectedResult: "Page loaded"));
                continue;
            }

            string semanticTarget = sensitive ? "Sensitive page control" : ReadSemanticTarget(step, order);
            string normalizedAction = NormalizeAction(action);
            string? inputName = null;
            if (!sensitive && (normalizedAction is "Type" or "Select"))
            {
                inputName = $"input_{inputs.Count + 1:00}";
                inputs.Add(new LearnedWorkflowInput(inputName, $"Input for step {order}", Required: true));
                normalizedAction = normalizedAction == "Type" ? "Enter supplied input" : "Select supplied option";
            }
            else if (sensitive)
            {
                approvalRequirements.Add("Handle sensitive page fields manually; recorded values are not reusable workflow inputs.");
                normalizedAction = "Pause for user to complete sensitive step";
            }

            workflowSteps.Add(new LearnedWorkflowStep(order, normalizedAction, semanticTarget, inputName,
                normalizedAction.StartsWith("Pause", StringComparison.Ordinal) ? "User confirms the sensitive step is complete" : null));
        }

        if (workflowSteps.Count == 0) throw new InvalidDataException("The trace contains no supported actions to turn into a workflow draft.");
        return new LearnedWorkflowDefinition
        {
            Name = name.Trim(),
            Purpose = purpose.Trim(),
            RequiredApplications = [browserName],
            Preconditions = ["The required browser profile is open and the user is signed in where needed."],
            Steps = workflowSteps,
            Inputs = inputs,
            ExpectedOutputs = ["Review the resulting page or record before approving this workflow."],
            ValidationRules = ["Verify each page transition and the final result before relying on this workflow."],
            FailureRecovery = ["Stop on an unexpected page or missing target and return control to the user."],
            ApprovalRequirements = approvalRequirements.Distinct(StringComparer.Ordinal).ToArray()
        };
    }

    private static string? ReadAction(JsonElement step)
    {
        foreach (string property in new[] { "action", "kind", "type", "step" })
            if (TryGetString(step, property, out string value)) return value;
        if (step.EnumerateObject().Count() == 1)
        {
            JsonProperty only = step.EnumerateObject().First();
            if (SupportedActions.Contains(only.Name)) return only.Name;
        }
        return null;
    }

    private static string NormalizeAction(string action) => action.ToLowerInvariant() switch
    {
        "click" or "entry" or "form_submit" => "Click",
        "hover" => "Hover",
        "fill" or "type" => "Type",
        "select" or "selection" => "Select",
        "press" => "Press key",
        "back" => "Go back",
        "forward" => "Go forward",
        "reload" => "Reload page",
        "scroll" => "Scroll",
        "wait" or "wait_for_element" => "Wait for page state",
        "switch_tab" => "Switch browser tab",
        _ => CultureInfo.InvariantCulture.TextInfo.ToTitleCase(action.Replace('_', ' '))
    };

    private static string ReadSemanticTarget(JsonElement step, int order)
    {
        if (step.TryGetProperty("target", out JsonElement target) && target.ValueKind == JsonValueKind.Object)
        {
            foreach (string property in new[] { "role", "tag", "element" })
                if (TryGetString(target, property, out string value) && IsSafeToken(value)) return $"{value} control";
        }
        foreach (string property in new[] { "role", "element", "tag" })
            if (TryGetString(step, property, out string value) && IsSafeToken(value)) return $"{value} control";
        return $"Page control for step {order}";
    }

    private static bool IsSensitiveStep(JsonElement step)
    {
        if (IsTrue(step, "sensitive")) return true;
        foreach (string property in new[] { "target", "element" })
        {
            if (!step.TryGetProperty(property, out JsonElement value)) continue;
            string text = value.ValueKind == JsonValueKind.String ? value.GetString() ?? "" : value.GetRawText();
            if (new[] { "password", "passcode", "otp", "one-time", "credit card", "cvv", "security code", "recovery code" }
                .Any(term => text.Contains(term, StringComparison.OrdinalIgnoreCase))) return true;
        }
        return false;
    }

    private static string ReadOrigin(JsonElement step)
    {
        if (!TryGetString(step, "url", out string url) && !TryGetString(step, "origin", out url)) return "";
        if (!Uri.TryCreate(url, UriKind.Absolute, out Uri? parsed) || (parsed.Scheme != Uri.UriSchemeHttp && parsed.Scheme != Uri.UriSchemeHttps)) return "";
        return parsed.GetLeftPart(UriPartial.Authority);
    }

    private static bool IsSafeToken(string value) => value.Length is > 0 and <= 40
        && value.All(character => char.IsLetterOrDigit(character) || character is '_' or '-' or ' ');

    private static bool IsTrue(JsonElement element, string property) => element.TryGetProperty(property, out JsonElement value)
        && value.ValueKind == JsonValueKind.True;

    private static bool TryGetArray(JsonElement element, string property, out JsonElement value)
    {
        if (element.TryGetProperty(property, out value) && value.ValueKind == JsonValueKind.Array) return true;
        value = default;
        return false;
    }

    private static bool TryGetString(JsonElement element, string property, out string value)
    {
        if (element.TryGetProperty(property, out JsonElement candidate) && candidate.ValueKind == JsonValueKind.String)
        {
            value = candidate.GetString() ?? "";
            return value.Length > 0 && value.Length <= 2048 && !value.Any(char.IsControl);
        }
        value = "";
        return false;
    }
}
