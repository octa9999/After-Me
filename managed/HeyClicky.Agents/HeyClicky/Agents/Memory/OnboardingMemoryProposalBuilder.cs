using System;
using System.Collections.Generic;
using System.Linq;

namespace HeyClicky.Agents.Memory;

/// <summary>Builds an unapproved profile proposal from user answers and their immediately preceding question.</summary>
public static class OnboardingMemoryProposalBuilder
{
    public static CoreMemoryProfile FromInterview(IReadOnlyList<(string Role, string Text)> transcript)
    {
        List<string> responsibilities = [];
        List<string> organizations = [];
        List<string> services = [];
        List<string> targetCustomers = [];
        List<string> dailyActivities = [];
        List<string> recurringTasks = [];
        List<string> tools = [];
        List<string> goals = [];
        List<string> fileFormats = [];
        List<string> approvals = [];
        List<string> neverAutomate = [];
        List<string> constraints = [];
        List<string> communication = [];
        string? profession = null;
        string? workingStyle = null;
        string? autonomy = null;
        string? workingHours = null;
        string? timeZone = null;
        string? language = null;
        string? progressReporting = null;

        string previousQuestion = "";
        bool sawAssistantQuestion = false;
        foreach ((string Role, string Text) line in transcript)
        {
            if (line.Role.Equals("assistant", StringComparison.OrdinalIgnoreCase))
            {
                previousQuestion = line.Text;
                sawAssistantQuestion = true;
                continue;
            }
            if (!line.Role.Equals("user", StringComparison.OrdinalIgnoreCase) || string.IsNullOrWhiteSpace(line.Text)) continue;

            string question = previousQuestion.ToLowerInvariant();
            string answer = OneLine(line.Text);
            if (question.Contains("never automate"))
                neverAutomate.Add(answer);
            else if (question.Contains("approval") || question.Contains("approve") || question.Contains("ask before"))
                approvals.Add(answer);
            else if (question.Contains("constraint") || question.Contains("never do"))
                constraints.Add(answer);
            else if (question.Contains("working hours") || question.Contains("work hours") || question.Contains("when do you work"))
                workingHours ??= answer;
            else if (question.Contains("time zone") || question.Contains("timezone"))
                timeZone ??= answer;
            else if (question.Contains("file format") || question.Contains("formats do you"))
                fileFormats.Add(answer);
            else if (question.Contains("preferred language") || question.Contains("which language"))
                language ??= answer;
            else if (question.Contains("progress report") || question.Contains("how often should i report"))
                progressReporting ??= answer;
            else if (question.Contains("recurring task") || question.Contains("repeat regularly") || question.Contains("routine"))
                recurringTasks.Add(answer);
            else if (question.Contains("daily activit") || question.Contains("day to day"))
                dailyActivities.Add(answer);
            else if (question.Contains("service") || question.Contains("what do you offer"))
                services.Add(answer);
            else if (question.Contains("target client") || question.Contains("target customer") || question.Contains("ideal client"))
                targetCustomers.Add(answer);
            else if (question.Contains("tool") || question.Contains("app") || question.Contains("software"))
                tools.Add(answer);
            else if (question.Contains("goal") || question.Contains("success") || question.Contains("aim"))
                goals.Add(answer);
            else if (question.Contains("profession") || question.Contains("professionally") || question.Contains("your role"))
                profession ??= answer;
            else if (question.Contains("company") || question.Contains("business") || question.Contains("organization"))
                organizations.Add(answer);
            else if (question.Contains("autonomy") || question.Contains("delegate") || question.Contains("automation level"))
                autonomy ??= answer;
            else if (question.Contains("working style") || question.Contains("how do you like to work") || question.Contains("how should i work"))
                workingStyle ??= answer;
            else if (question.Contains("communication") || question.Contains("language") || question.Contains("tone") || question.Contains("format") || question.Contains("report"))
                communication.Add(answer);
            else if (!sawAssistantQuestion || question.Contains("what are you working") || question.Contains("what do you do") || question.Contains("day to day") || question.Contains("responsibilit"))
                responsibilities.Add(answer);

            sawAssistantQuestion = false;
        }

        return new CoreMemoryProfile
        {
            Profession = profession,
            Responsibilities = Unique(responsibilities),
            Organizations = Unique(organizations),
            Services = Unique(services),
            TargetCustomers = Unique(targetCustomers),
            DailyActivities = Unique(dailyActivities),
            RecurringTasks = Unique(recurringTasks),
            Tools = Unique(tools),
            Goals = Unique(goals),
            WorkingHours = workingHours,
            TimeZone = timeZone,
            PreferredLanguage = language,
            PreferredFileFormats = Unique(fileFormats),
            ApprovalRequirements = Unique(approvals),
            NeverAutomate = Unique(neverAutomate),
            ImportantConstraints = Unique(constraints),
            WorkingStyle = workingStyle,
            AutonomyLevel = autonomy,
            CommunicationPreferences = communication.Count == 0 ? null : string.Join("; ", Unique(communication)),
            ProgressReporting = progressReporting
        };
    }

    private static List<string> Unique(IEnumerable<string> values) => values
        .Where(value => !string.IsNullOrWhiteSpace(value))
        .Distinct(StringComparer.OrdinalIgnoreCase)
        .Take(20)
        .ToList();

    private static string OneLine(string value) => string.Join(" ", value.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
}
