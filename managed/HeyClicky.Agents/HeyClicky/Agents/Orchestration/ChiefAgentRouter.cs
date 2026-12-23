#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using HeyClicky.Agents.Clickys;

namespace HeyClicky.Agents.Orchestration;

public enum ChiefAgentRouteKind
{
    OneOffTask,
    Employee,
    CreateEmployee
}

public sealed record ChiefAgentRoute(
    ChiefAgentRouteKind Kind,
    string TaskPrompt,
    string? ClickySlug = null,
    string? EmployeeName = null,
    string? EmployeeMission = null);

/// <summary>Low-cost routing for explicit persistent-employee requests; it never infers delegation from topic alone.</summary>
public static class ChiefAgentRouter
{
    private static readonly Regex CreateEmployeePattern = new(
        @"^\s*create\s+(?:an?\s+)?(?:AI\s+)?(?:employee|agent)\s+(?:named|called)\s+[""']?(?<name>[^""'\r\n,;]+?)[""']?\s+(?:to|for)\s+(?<mission>.+?)\s*[.!?]*\s*$",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Compiled);

    public static ChiefAgentRoute Route(
        string prompt,
        IReadOnlyList<ClickyInfo> employees,
        string? selectedClickySlug = null)
    {
        ArgumentNullException.ThrowIfNull(prompt);
        ArgumentNullException.ThrowIfNull(employees);
        string request = prompt.Trim();
        Match create = CreateEmployeePattern.Match(request);
        if (create.Success)
        {
            string name = Clean(create.Groups["name"].Value);
            string mission = Clean(create.Groups["mission"].Value);
            if (name.Length is > 0 and <= 80 && mission.Length is > 0 and <= 2_000)
            {
                ClickyInfo? existing = employees.FirstOrDefault(item => item.Name.Equals(name, StringComparison.OrdinalIgnoreCase));
                if (existing != null) return new(ChiefAgentRouteKind.Employee, mission, existing.Slug);
                return new(ChiefAgentRouteKind.CreateEmployee, mission, EmployeeName: name, EmployeeMission: mission);
            }
        }

        foreach (ClickyInfo employee in employees.OrderByDescending(item => item.Name.Length))
        {
            if (TryAddress(request, employee.Name, out string task))
                return new(ChiefAgentRouteKind.Employee, task, employee.Slug);
            if (TryAddress(request, employee.Slug, out task))
                return new(ChiefAgentRouteKind.Employee, task, employee.Slug);
        }

        if (!string.IsNullOrWhiteSpace(selectedClickySlug))
        {
            ClickyInfo? selected = employees.FirstOrDefault(item => item.Slug.Equals(selectedClickySlug, StringComparison.OrdinalIgnoreCase));
            if (selected != null) return new(ChiefAgentRouteKind.Employee, request, selected.Slug);
        }

        return new(ChiefAgentRouteKind.OneOffTask, request);
    }

    private static bool TryAddress(string request, string name, out string task)
    {
        task = "";
        if (string.IsNullOrWhiteSpace(name)) return false;
        string escaped = Regex.Escape(name);
        Match match = Regex.Match(request,
            @"^\s*(?:@" + escaped + @"|(?:(?:ask|tell|message|chat\s+with)\s+)(?:my\s+)?" + escaped + @")\s*(?:to\s+|[:,]\s*)(?<task>.+?)\s*[.!?]*\s*$",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        if (!match.Success) return false;
        task = Clean(match.Groups["task"].Value);
        return task.Length > 0;
    }

    private static string Clean(string value) => value.Trim().Trim('"', '\'', ',', ';', ':', '.', '!', '?').Trim();
}
