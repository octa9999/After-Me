using HeyClicky.Agents.Workflows;
using System.Runtime.Versioning;

[SupportedOSPlatform("windows10.0.19041")]
internal static class BrowserWorkflowRecordingChecks
{
    public static void Run()
    {
        StartArgumentsMustTargetOneProfileAndRedactFormValues();
        TraceImportMustDiscardValuesAndSensitivePageContent();
    }

    private static void StartArgumentsMustTargetOneProfileAndRedactFormValues()
    {
        var output = Path.Combine(Path.GetTempPath(), "recording-session");
        var args = BrowserWorkflowRecordingService.BuildStartArguments("brave-instance-42", output, "https://example.com/start", "Create a research draft");
        if (!args.Take(3).SequenceEqual(new[] { "record", "start", "--browser" })
            || !args.Contains("brave-instance-42")
            || !args.Contains("--redact-values")
            || !args.Contains("--output") || !args.Contains(output)
            || !args.Contains("--url") || !args.Contains("https://example.com/start")
            || !args.Contains("--purpose") || !args.Contains("Create a research draft"))
            throw new Exception("Learn Mode recording must target the selected BrowserSkill profile and request form-value redaction.");

        Console.WriteLine("After Me BrowserSkill Learn Mode recording command contract passed.");
    }

    private static void TraceImportMustDiscardValuesAndSensitivePageContent()
    {
        var scratch = Path.Combine(Path.GetTempPath(), "after-me-trace-import-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(scratch);
        try
        {
            var tracePath = Path.Combine(scratch, "trace.json");
            File.WriteAllText(tracePath, """
                {
                  "trace_version": 1,
                  "steps": [
                    { "action": "navigate", "url": "https://example.com/private/path?session=secret#account" },
                    { "action": "type", "target": { "role": "input", "name": "Email" }, "value": "customer@example.com" },
                    { "action": "fill", "sensitive": true, "target": { "role": "input", "name": "Password" }, "value": "do-not-persist" },
                    { "action": "click", "target": { "role": "button", "name": "Continue" } }
                  ],
                  "observations": [{ "text": "private page contents must not be imported" }]
                }
                """);

            var draft = LearnedWorkflowTraceImporter.Import(tracePath, "Example flow", "Complete the example task", "Brave");
            string persistedProjection = System.Text.Json.JsonSerializer.Serialize(draft);
            if (draft.Steps.Count != 4 || draft.Steps[0].SemanticTarget != "https://example.com")
                throw new Exception("A BrowserSkill trace import must preserve the ordered actions but reduce navigation to a safe origin.");
            if (draft.Inputs.Count != 1 || draft.Steps[1].InputName != draft.Inputs[0].Name
                || draft.Steps[2].InputName is not null || !draft.Steps[2].Action.StartsWith("Pause", StringComparison.Ordinal))
                throw new Exception("Typed values must become reusable variables, while sensitive page fields pause for manual completion.");
            foreach (string forbidden in new[] { "customer@example.com", "do-not-persist", "private page contents", "session=secret", "/private/path", "#account" })
                if (persistedProjection.Contains(forbidden, StringComparison.Ordinal))
                    throw new Exception("A workflow draft must not persist captured field values, query data, fragments, or page observations.");

            var store = new LearnedWorkflowStore(Path.Combine(scratch, "store"));
            store.SaveDraft(draft);
            if (store.List().Single().ReviewState != LearnedWorkflowReviewState.Draft)
                throw new Exception("A trace import must remain a draft until the user reviews and approves it.");
            Console.WriteLine("After Me BrowserSkill trace sanitization and draft import contract passed.");
        }
        finally
        {
            if (Directory.Exists(scratch)) Directory.Delete(scratch, recursive: true);
        }
    }
}
