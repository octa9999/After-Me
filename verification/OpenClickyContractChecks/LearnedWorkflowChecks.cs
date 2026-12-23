using HeyClicky.Agents.Workflows;
using System.Runtime.Versioning;

[SupportedOSPlatform("windows10.0.19041")]
internal static class LearnedWorkflowChecks
{
    public static void Run()
    {
        DraftWorkflowMustPersistAndRequireReviewBeforeExecution();
    }

    private static void DraftWorkflowMustPersistAndRequireReviewBeforeExecution()
    {
        var scratch = Path.Combine(Path.GetTempPath(), "after-me-learned-workflow-check-" + Guid.NewGuid().ToString("N"));
        try
        {
            var store = new LearnedWorkflowStore(scratch);
            var draft = new LearnedWorkflowDefinition
            {
                Id = "workflow-lead-research",
                Name = "Research a lead",
                Purpose = "Find a business and prepare a reviewable lead record.",
                RequiredApplications = ["Brave"],
                Preconditions = ["A search results page is open."],
                Steps = [new LearnedWorkflowStep(1, "Inspect the current page", "browser.dom", "search_query")],
                Inputs = [new LearnedWorkflowInput("search_query", "Search query", Required: true)],
                ExpectedOutputs = ["A lead research draft"],
                ValidationRules = ["Company name and website are present."],
                FailureRecovery = ["Stop and report if the search page is unavailable."],
                ApprovalRequirements = ["Approve before adding a lead to the CRM."]
            };

            store.SaveDraft(draft);
            var reloaded = new LearnedWorkflowStore(scratch).Get(draft.Id);
            if (reloaded is null || reloaded.ReviewState != LearnedWorkflowReviewState.Draft
                || reloaded.Steps.Count != 1 || reloaded.Inputs.Single().Name != "search_query")
                throw new Exception("A learned workflow draft must persist its structured steps and inputs without becoming executable before review.");

            try
            {
                store.SaveDraft(draft with { Id = "workflow-sensitive-input", Inputs = [new LearnedWorkflowInput("password", "Password", true)] });
                throw new Exception("A workflow must not record credentials as reusable input variables.");
            }
            catch (ArgumentException)
            {
            }

            var approved = store.Approve(draft.Id);
            if (approved.ReviewState != LearnedWorkflowReviewState.Approved)
                throw new Exception("A learned workflow must become approved only through the explicit approval operation.");

            var edited = approved with { Purpose = "Updated purpose." };
            store.SaveDraft(edited);
            if (store.Get(draft.Id)?.ReviewState != LearnedWorkflowReviewState.Draft)
                throw new Exception("Editing an approved workflow must return it to draft review state.");

            if (!store.Delete(draft.Id) || store.Get(draft.Id) is not null)
                throw new Exception("A user must be able to delete a learned workflow from local storage.");

            Console.WriteLine("After Me learned-workflow draft review and persistence contract passed.");
        }
        finally
        {
            if (Directory.Exists(scratch)) Directory.Delete(scratch, recursive: true);
        }
    }
}
