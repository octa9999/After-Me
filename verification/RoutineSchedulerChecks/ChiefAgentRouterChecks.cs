using HeyClicky.Agents.Clickys;
using HeyClicky.Agents.Orchestration;

internal static class ChiefAgentRouterChecks
{
    public static void Run()
    {
        var employees = new[]
        {
            new ClickyInfo("lead-scout", "Lead Scout", "Research employee", "Find and qualify leads", null, DateTimeOffset.UtcNow),
            new ClickyInfo("designer", "Mira", "Designer", "Create brand concepts", null, DateTimeOffset.UtcNow),
        };

        var addressed = ChiefAgentRouter.Route("Ask Lead Scout to find five SaaS companies", employees);
        Equal(ChiefAgentRouteKind.Employee, addressed.Kind, "explicit employee route");
        Equal("lead-scout", addressed.ClickySlug, "employee slug");
        Equal("find five SaaS companies", addressed.TaskPrompt, "employee prefix removed");

        var explicitOtherEmployee = ChiefAgentRouter.Route("Ask Lead Scout to find two companies", employees, selectedClickySlug: "designer");
        Equal("lead-scout", explicitOtherEmployee.ClickySlug, "explicit employee address overrides current selection");
        var mention = ChiefAgentRouter.Route("@Lead Scout: find one company", employees);
        Equal("lead-scout", mention.ClickySlug, "at-mention routes to employee");
        Equal("find one company", mention.TaskPrompt, "at-mention prefix removed");

        var selected = ChiefAgentRouter.Route("Find five companies", employees, selectedClickySlug: "designer");
        Equal("designer", selected.ClickySlug, "currently selected employee takes priority");

        var ordinary = ChiefAgentRouter.Route("Research SaaS companies", employees);
        Equal(ChiefAgentRouteKind.OneOffTask, ordinary.Kind, "ordinary research stays a one-off task");

        var create = ChiefAgentRouter.Route("Create an AI employee named Pipeline Scout to find and qualify SaaS leads", employees);
        Equal(ChiefAgentRouteKind.CreateEmployee, create.Kind, "explicit employee creation intent");
        Equal("Pipeline Scout", create.EmployeeName, "employee creation name");
        Equal("find and qualify SaaS leads", create.TaskPrompt, "employee creation mission");

        var duplicate = ChiefAgentRouter.Route("Create an employee named Lead Scout to find new leads", employees);
        Equal(ChiefAgentRouteKind.Employee, duplicate.Kind, "duplicate creation reuses the existing employee");
        Equal("lead-scout", duplicate.ClickySlug, "existing employee reused");

        var incomplete = ChiefAgentRouter.Route("Create an employee named Scout", employees);
        Equal(ChiefAgentRouteKind.OneOffTask, incomplete.Kind, "incomplete creation remains a normal task");
        Console.WriteLine("Chief Agent explicit employee routing checks passed.");
    }

    private static void Equal<T>(T expected, T actual, string label)
    {
        if (!EqualityComparer<T>.Default.Equals(expected, actual))
            throw new InvalidOperationException($"{label}: expected '{expected}', got '{actual}'.");
    }
}
