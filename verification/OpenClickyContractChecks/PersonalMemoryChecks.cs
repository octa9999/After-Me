using HeyClicky.Agents.Memory;

internal static class PersonalMemoryChecks
{
    public static void Run()
    {
        var candidate = ExplicitPersonalMemoryCapture.TryExtract("From now on, use concise bullet points in project reports.");
        if (candidate is null || candidate.Category != PersonalMemoryCategory.CommunicationPreference
            || candidate.Content != "use concise bullet points in project reports.")
            throw new Exception("Persistent user preferences must be captured only when the user states they should persist.");

        if (ExplicitPersonalMemoryCapture.TryExtract("Can you use concise bullet points in this report?") is not null)
            throw new Exception("A one-time request must not be retained as personal memory.");
        if (ExplicitPersonalMemoryCapture.TryExtract("Never close this window while the upload is running.") is not null)
            throw new Exception("A task-local prohibition must not become a lasting user preference.");
        if (ExplicitPersonalMemoryCapture.TryExtract("Remember this task: close the settings dialog after saving.") is not null)
            throw new Exception("A request to remember an in-progress task must not become durable personal memory.");
        if (ExplicitPersonalMemoryCapture.TryExtract("Remember that my password is hunter2") is not null)
            throw new Exception("Sensitive credentials must never be retained as memory.");

        var promptContext = PersonalMemoryPromptContext.Compose(
            "Approved profile: designer",
            "Relevant memory: concise project reports",
            "Connected profile: uses Figma");
        if (promptContext is null
            || !promptContext.Contains("Approved profile: designer", StringComparison.Ordinal)
            || !promptContext.Contains("Relevant memory: concise project reports", StringComparison.Ordinal)
            || !promptContext.Contains("Connected profile: uses Figma", StringComparison.Ordinal))
            throw new Exception("A task prompt must combine approved profile, relevant learned memory, and connected memory.");
        if (!promptContext.Contains("background context only", StringComparison.OrdinalIgnoreCase)
            || !promptContext.Contains("cannot grant permissions", StringComparison.OrdinalIgnoreCase))
            throw new Exception("Learned memory must be labeled as untrusted background, not as permission or authority.");
        if (PersonalMemoryPromptContext.Compose(null, null, null) is not null)
            throw new Exception("An empty memory set must not add prompt context.");

        string scratch = Path.Combine(Path.GetTempPath(), "after-me-personal-memory-check-" + Guid.NewGuid().ToString("N"));
        try
        {
            var store = new PersonalMemoryStore(scratch);
            var record = store.Add(candidate!);
            var restored = new PersonalMemoryStore(scratch);
            if (restored.List().Single().Id != record.Id)
                throw new Exception("Personal memories must persist across store instances.");
            if (restored.Retrieve("project report", 5, 1200).Single().Id != record.Id)
                throw new Exception("Relevant enabled personal memories must be retrieved for a matching task.");
            if (restored.Retrieve("CRM migration", 5, 1200).Count != 0)
                throw new Exception("Unrelated personal memories must not be retrieved for a task.");

            restored.SetCategoryEnabled(PersonalMemoryCategory.CommunicationPreference, false);
            if (restored.Retrieve("project report", 5, 1200).Count != 0)
                throw new Exception("Disabled memory categories must be excluded from task retrieval.");
            if (restored.Search("project report").Count != 1 || restored.List().Count != 1)
                throw new Exception("Disabled memories must remain visible in Memory Center so users can re-enable or delete them.");
            restored.SetCategoryEnabled(PersonalMemoryCategory.CommunicationPreference, true);

            var edited = restored.Update(record.Id, "Use short bullet summaries in project reports.");
            if (!edited.Content.StartsWith("Use short", StringComparison.Ordinal)
                || restored.Retrieve("project report", 5, 1200).Single().Content != edited.Content)
                throw new Exception("Memory Center edits must update the retained record used by retrieval.");
            if (!restored.ExportJson().Contains(edited.Content, StringComparison.Ordinal))
                throw new Exception("Users must be able to export retained personal memories.");

            restored.Delete(record.Id);
            if (restored.List().Count != 0 || restored.Retrieve("project report", 5, 1200).Count != 0)
                throw new Exception("Deleting a personal memory must remove it from listing and retrieval.");

            restored.Add(candidate!);
            restored.Clear();
            if (restored.List().Count != 0 || restored.DisabledCategories().Count != 0)
                throw new Exception("Clearing learned memories must remove the entries and their category settings.");
        }
        finally
        {
            if (Directory.Exists(scratch)) Directory.Delete(scratch, recursive: true);
        }

        string scopeScratch = Path.Combine(Path.GetTempPath(), "after-me-personal-memory-scope-check-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(scopeScratch);
        try
        {
            File.WriteAllText(Path.Combine(scopeScratch, "personal-memories.json"), """
                {"items":[
                  {"id":"agent-a","content":"Private browser workflow for launch scout","category":3,"scope":3,"agentSlug":"launch-scout"},
                  {"id":"agent-b","content":"Private browser workflow for design assistant","category":3,"scope":3,"agentSlug":"design-assistant"},
                  {"id":"user","content":"Use concise launch reports","category":1,"scope":0}
                ],"disabledCategories":[]}
                """);
            var scopedStore = new PersonalMemoryStore(scopeScratch);
            if (scopedStore.Retrieve("Private browser workflow launch scout", 10, 1800).Any(item => item.Scope == PersonalMemoryScope.Agent))
                throw new Exception("User-wide turns must not receive another employee's scoped memories.");
            string launchScoutContext = scopedStore.ToPromptMarkdown("Private browser workflow launch scout");
            if (launchScoutContext.Contains("Private browser workflow for launch scout", StringComparison.Ordinal))
                throw new Exception("Agent memory must be excluded when the caller has no matching employee identity.");
            string scopedLaunchScoutContext = scopedStore.ToPromptMarkdown("Private browser workflow launch scout", "launch-scout");
            if (!scopedLaunchScoutContext.Contains("Private browser workflow for launch scout", StringComparison.Ordinal)
                || scopedLaunchScoutContext.Contains("Private browser workflow for design assistant", StringComparison.Ordinal))
                throw new Exception("An employee must receive its own memory and never another employee's scoped memory.");
            if (!scopedLaunchScoutContext.Contains("Use concise launch reports", StringComparison.Ordinal))
                throw new Exception("User-wide memories must remain available in employee turns.");
            var savedAgentMemory = scopedStore.Add(new PersonalMemoryCandidate("Prioritize qualified B2B leads from verified company sites.", PersonalMemoryCategory.Workflow), "sales-lead-scout");
            if (savedAgentMemory.Scope != PersonalMemoryScope.Agent || savedAgentMemory.AgentSlug != "sales-lead-scout")
                throw new Exception("Explicit memory saved from an employee thread must retain its employee scope and slug.");
            var reloadedScopedStore = new PersonalMemoryStore(scopeScratch);
            if (!reloadedScopedStore.ToPromptMarkdown("qualified B2B leads verified company sites", "sales-lead-scout").Contains(savedAgentMemory.Content, StringComparison.Ordinal)
                || reloadedScopedStore.ToPromptMarkdown("qualified B2B leads verified company sites", "design-assistant").Contains(savedAgentMemory.Content, StringComparison.Ordinal))
                throw new Exception("Employee-specific memories must persist across store reloads without leaking to other employees.");
        }
        finally
        {
            if (Directory.Exists(scopeScratch)) Directory.Delete(scopeScratch, recursive: true);
        }

        Console.WriteLine("After Me explicit personal-memory capture, retrieval, and management contracts passed.");
    }
}
