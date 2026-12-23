#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading;

namespace HeyClicky.Agents.Workflows;

/// <summary>Bounded local persistence for learned workflows and explicit review state.</summary>
public sealed class LearnedWorkflowStore
{
    public const int MaximumWorkflows = 100;
    public const int MaximumStepsPerWorkflow = 100;
    private const int MaximumFileBytes = 1024 * 1024;
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    private static readonly string[] SensitiveInputTerms = ["password", "passcode", "passphrase", "one-time code", "otp", "secret", "token", "credit card", "card number", "cvv", "security code", "recovery code"];
    private readonly string filePath;
    private readonly Lock gate = new();

    public LearnedWorkflowStore(string stateDirectory)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(stateDirectory);
        filePath = Path.Combine(Path.GetFullPath(stateDirectory), "learned-workflows.json");
    }

    public IReadOnlyList<LearnedWorkflowDefinition> List()
    {
        using (gate.EnterScope()) return ReadState().Workflows.OrderByDescending(item => item.UpdatedAtUtc).ToArray();
    }

    public LearnedWorkflowDefinition? Get(string id)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);
        using (gate.EnterScope()) return ReadState().Workflows.FirstOrDefault(item => item.Id.Equals(id, StringComparison.Ordinal));
    }

    public LearnedWorkflowDefinition SaveDraft(LearnedWorkflowDefinition definition)
    {
        ArgumentNullException.ThrowIfNull(definition);
        LearnedWorkflowDefinition normalized = NormalizeAndValidate(definition) with
        {
            ReviewState = LearnedWorkflowReviewState.Draft,
            UpdatedAtUtc = DateTimeOffset.UtcNow
        };

        using (gate.EnterScope())
        {
            State state = ReadState();
            int index = state.Workflows.FindIndex(item => item.Id.Equals(normalized.Id, StringComparison.Ordinal));
            if (index < 0 && state.Workflows.Count >= MaximumWorkflows)
                throw new InvalidOperationException($"Learned workflows are limited to {MaximumWorkflows}. Remove an old workflow before adding another.");
            if (index < 0) state.Workflows.Add(normalized);
            else state.Workflows[index] = normalized with { CreatedAtUtc = state.Workflows[index].CreatedAtUtc };
            WriteState(state);
            return normalized;
        }
    }

    public LearnedWorkflowDefinition Approve(string id)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);
        using (gate.EnterScope())
        {
            State state = ReadState();
            int index = state.Workflows.FindIndex(item => item.Id.Equals(id, StringComparison.Ordinal));
            if (index < 0) throw new KeyNotFoundException("The learned workflow no longer exists.");
            LearnedWorkflowDefinition workflow = state.Workflows[index];
            if (workflow.Steps.Count == 0) throw new InvalidOperationException("A workflow needs at least one reviewed step before it can be approved.");
            LearnedWorkflowDefinition approved = workflow with { ReviewState = LearnedWorkflowReviewState.Approved, UpdatedAtUtc = DateTimeOffset.UtcNow };
            state.Workflows[index] = approved;
            WriteState(state);
            return approved;
        }
    }

    public bool Delete(string id)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);
        using (gate.EnterScope())
        {
            State state = ReadState();
            bool removed = state.Workflows.RemoveAll(item => item.Id.Equals(id, StringComparison.Ordinal)) > 0;
            if (removed) WriteState(state);
            return removed;
        }
    }

    private static LearnedWorkflowDefinition NormalizeAndValidate(LearnedWorkflowDefinition definition)
    {
        string id = Required(definition.Id, "id", 128);
        if (id.Any(char.IsControl)) throw new ArgumentException("Workflow id cannot contain control characters.", nameof(definition));
        string name = Required(definition.Name, "name", 120);
        string purpose = Required(definition.Purpose, "purpose", 1000);
        if (!Enum.IsDefined(definition.ReviewState)) throw new ArgumentException("Workflow review state is invalid.", nameof(definition));
        if (definition.Steps.Count > MaximumStepsPerWorkflow) throw new ArgumentException($"A workflow is limited to {MaximumStepsPerWorkflow} steps.", nameof(definition));

        LearnedWorkflowStep[] steps = definition.Steps.OrderBy(step => step.Order).ToArray();
        if (steps.Select(step => step.Order).Distinct().Count() != steps.Length || steps.Any(step => step.Order < 1))
            throw new ArgumentException("Workflow step order must use unique positive numbers.", nameof(definition));
        foreach (LearnedWorkflowStep step in steps)
        {
            Required(step.Action, "step action", 300);
            Required(step.SemanticTarget, "semantic target", 300);
            if (step.InputName is not null) ValidateInputName(step.InputName);
            if (step.ExpectedResult is not null) Required(step.ExpectedResult, "expected result", 500);
        }

        LearnedWorkflowInput[] inputs = definition.Inputs.Select(input => input with
        {
            Name = ValidateInputName(input.Name),
            Label = Required(input.Label, "input label", 120)
        }).ToArray();
        if (inputs.Select(input => input.Name).Distinct(StringComparer.OrdinalIgnoreCase).Count() != inputs.Length)
            throw new ArgumentException("Workflow input names must be unique.", nameof(definition));
        if (steps.Any(step => step.InputName is not null && !inputs.Any(input => input.Name.Equals(step.InputName, StringComparison.OrdinalIgnoreCase))))
            throw new ArgumentException("Every workflow step input reference must match a declared input.", nameof(definition));

        return definition with
        {
            Id = id,
            Name = name,
            Purpose = purpose,
            ReviewState = LearnedWorkflowReviewState.Draft,
            Preconditions = NormalizeList(definition.Preconditions, "precondition", 30, 500),
            RequiredApplications = NormalizeList(definition.RequiredApplications, "application", 20, 120),
            Steps = steps,
            Inputs = inputs,
            ExpectedOutputs = NormalizeList(definition.ExpectedOutputs, "expected output", 30, 500),
            ValidationRules = NormalizeList(definition.ValidationRules, "validation rule", 30, 500),
            FailureRecovery = NormalizeList(definition.FailureRecovery, "recovery instruction", 30, 500),
            ApprovalRequirements = NormalizeList(definition.ApprovalRequirements, "approval requirement", 30, 500)
        };
    }

    private static string ValidateInputName(string name)
    {
        string normalized = Required(name, "input name", 64);
        if (normalized.Any(char.IsControl) || normalized.Any(char.IsWhiteSpace))
            throw new ArgumentException("Workflow input names must be identifiers without whitespace.", nameof(name));
        if (SensitiveInputTerms.Any(term => normalized.Contains(term, StringComparison.OrdinalIgnoreCase)))
            throw new ArgumentException("Sensitive values must not be recorded as workflow inputs. Ask the user to handle that step manually.", nameof(name));
        return normalized;
    }

    private static IReadOnlyList<string> NormalizeList(IReadOnlyList<string> values, string field, int maximumCount, int maximumLength)
    {
        if (values.Count > maximumCount) throw new ArgumentException($"A workflow supports at most {maximumCount} {field} entries.", nameof(values));
        return values.Select(value => Required(value, field, maximumLength)).ToArray();
    }

    private static string Required(string? value, string field, int maximumLength)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value, field);
        string normalized = value.Trim();
        if (normalized.Any(character => char.IsControl(character) && character is not '\r' and not '\n' and not '\t'))
            throw new ArgumentException($"Workflow {field} cannot contain control characters.", field);
        if (normalized.Length > maximumLength) throw new ArgumentException($"Workflow {field} is limited to {maximumLength} characters.", field);
        return normalized;
    }

    private State ReadState()
    {
        if (!File.Exists(filePath)) return new State();
        var info = new FileInfo(filePath);
        if (info.Length is <= 0 or > MaximumFileBytes) throw new InvalidDataException("The learned workflow file is empty or exceeds its safety limit.");
        State? state = JsonSerializer.Deserialize<State>(File.ReadAllBytes(filePath), Json);
        if (state is null || state.Workflows.Count > MaximumWorkflows) throw new InvalidDataException("The learned workflow file has an invalid structure.");
        foreach (LearnedWorkflowDefinition workflow in state.Workflows) NormalizeAndValidate(workflow);
        return state;
    }

    private void WriteState(State state)
    {
        byte[] bytes = JsonSerializer.SerializeToUtf8Bytes(state, Json);
        if (bytes.Length > MaximumFileBytes) throw new InvalidOperationException("Learned workflows exceeded the local storage limit.");
        Directory.CreateDirectory(Path.GetDirectoryName(filePath)!);
        string temporaryPath = filePath + ".tmp";
        try
        {
            using (FileStream stream = new(temporaryPath, FileMode.Create, FileAccess.Write, FileShare.None, 4096, FileOptions.WriteThrough))
            {
                stream.Write(bytes);
                stream.Flush(flushToDisk: true);
            }
            File.Move(temporaryPath, filePath, overwrite: true);
        }
        finally
        {
            if (File.Exists(temporaryPath)) File.Delete(temporaryPath);
        }
    }

    private sealed class State
    {
        public List<LearnedWorkflowDefinition> Workflows { get; set; } = [];
    }
}
