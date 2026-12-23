using HeyClicky.Agents;
using HeyClicky.Agents.Routines;
using HeyClicky.Agents.Jobs;
using HeyClicky.Agents.Backend;
using HeyClicky.Agents.Runtime;
using HeyClicky.Agents.Harness;
using HeyClicky;
using System.Net;
using System.Net.Sockets;
using System.Text.Json;
using System.Text.Json.Nodes;

if (args.Contains("--live-modal-scheduled-dispatch", StringComparer.Ordinal))
{
    try
    {
        await RunAgentServiceScheduledDispatchAsync(useLiveModal: true);
        Console.WriteLine("1/1 live Modal scheduler check passed.");
        return 0;
    }
    catch (Exception ex)
    {
        Console.Error.WriteLine("FAIL live Modal scheduler check: " + ex.Message);
        return 1;
    }
}

var checks = new (string Name, Action Run)[]
{
    ("routine cadence is clamped to the supported minimum", CheckCadenceClamp),
    ("a multi-day schedule selects its next local run time", CheckNextScheduledTime),
    ("three retryable failures pause a routine", CheckRepeatedFailuresPause),
    ("message-limit backoff defaults to 24 hours", CheckMessageLimitBackoff),
    ("routine execution history records outcomes and survives reload", CheckRunHistory),
    ("routine execution history is bounded and migrates legacy summaries", CheckBoundedRunHistory),
    ("restart coalesces missed intervals and moves pending retry metadata", CheckOverdueRunCoalescing),
    ("scheduler loads legacy single-object routine state without discarding it", CheckLegacySingleRoutineLoad),
    ("scheduler persists edits and dispatches run-now through its host", CheckSchedulerPersistenceAndDispatch),
    ("scheduler timer automatically dispatches due routines", CheckAutomaticTimerDispatch),
    ("routines tool creates, edits, pauses, resumes, dispatches, and deletes a job routine", CheckRoutinesToolLifecycle),
    ("real AgentService completes a timer-dispatched routine through a local Responses endpoint", CheckAgentServiceScheduledDispatch),
    ("approved learned workflows can be scheduled daily without unattended approvals", LearnedWorkflowExecutionChecks.Run),
    ("chief routing binds only explicitly addressed employees and parses explicit creation requests", ChiefAgentRouterChecks.Run),
};

var failures = 0;
foreach (var (name, run) in checks)
{
    try
    {
        run();
        Console.WriteLine($"PASS {name}");
    }
    catch (Exception ex)
    {
        failures++;
        Console.Error.WriteLine($"FAIL {name}: {ex.Message}");
    }
}

Console.WriteLine($"{checks.Length - failures}/{checks.Length} scheduler checks passed.");
return failures == 0 ? 0 : 1;

static void CheckCadenceClamp()
{
    var routine = ClickyRoutine.Create("demo", "Example", "Check a page", 1);
    Equal(2, routine.IntervalMinutes, "minimum cadence");
}

static void CheckNextScheduledTime()
{
    var schedule = ClickyRoutine.NormalizedSchedule(1440, 9 * 60, [2, 4]);
    var sunday = new DateTimeOffset(new DateTime(2026, 11, 1, 8, 0, 0, DateTimeKind.Local));
    var routine = new ClickyRoutine
    {
        IntervalSeconds = schedule.Minutes * 60,
        ScheduledMinuteOfDay = schedule.MinuteOfDay,
        ScheduledWeekdays = schedule.Weekdays?.ToList(),
        ScheduledWeekday = schedule.Weekday,
    };

    var next = routine.NextSetTime(sunday) ?? throw new InvalidOperationException("scheduled time was not calculated");
    Equal(DayOfWeek.Monday, next.DayOfWeek, "next scheduled weekday");
    Equal(9, next.Hour, "next scheduled hour");
    Equal(0, next.Minute, "next scheduled minute");
}

static void CheckRepeatedFailuresPause()
{
    var routine = ClickyRoutine.Create("demo", "Example", "Check a page", 30);
    var now = DateTimeOffset.Now;

    for (var attempt = 1; attempt <= ClickyRoutine.MaximumConsecutiveFailedRunsBeforePause; attempt++)
    {
        routine.RecordDispatch(now.AddMinutes(attempt * 10), $"task-{attempt}");
        var pausedNow = routine.RecordOutcome(now.AddMinutes(attempt * 10 + 1), "temporary failure", failed: true, shouldRetry: true);
        Equal(attempt == ClickyRoutine.MaximumConsecutiveFailedRunsBeforePause, pausedNow, $"pause result for attempt {attempt}");
    }

    True(routine.IsPaused, "routine paused state");
    Equal(3, routine.ConsecutiveFailedRunCount, "consecutive failure count");
}

static void CheckMessageLimitBackoff()
{
    var now = new DateTimeOffset(2026, 10, 25, 12, 0, 0, TimeSpan.FromHours(5));
    Equal(now.AddHours(24), ClickyRoutine.NextRunAfterAgentMessageLimit(now, null), "default message-limit retry");
}

static void CheckRunHistory()
{
    var directory = Path.Combine(Path.GetTempPath(), "HeyClicky-RoutineHistoryChecks", Guid.NewGuid().ToString("N"));
    Directory.CreateDirectory(directory);
    try
    {
        var host = new FakeRoutineHost();
        string id;
        var started = DateTimeOffset.Parse("2026-11-24T10:00:00+05:00");
        var finished = started.AddMinutes(2);
        using (var scheduler = new RoutineScheduler(directory, host))
        {
            var routine = scheduler.CreateRoutine("demo", "History", "Run", 30, runImmediately: false);
            id = routine.Id;
            routine.RecordDispatch(started, "history-task", "scheduled");
            routine.RecordOutcome(finished, "Completed result", failed: false, shouldRetry: false);
            routine.RecordDispatch(finished.AddMinutes(1), "retry-task", "manual");
            routine.RecordOutcome(finished.AddMinutes(2), "Temporary issue", failed: true, shouldRetry: true);
            // A second attempt is a distinct dispatched execution under existing RunCount semantics.
            routine.RecordDispatch(finished.AddMinutes(7), "retry-task-2", "scheduled");
            scheduler.SetInterval(id, routine.IntervalMinutes + 1); // Persist the modeled records through the normal atomic save path.
        }
        using var reloaded = new RoutineScheduler(directory, host);
        var records = reloaded.Routines.Single(x => x.Id == id).RunHistory;
        Equal(3, records.Count, "history execution count");
        Equal(3, records[0].RunNumber, "newest history run number");
        Equal("scheduled", records[0].Trigger, "scheduled trigger");
        Equal("retry-task-2", records[0].TaskId, "latest task id");
        Equal("manual", records[1].Trigger, "manual trigger");
        True(records[1].Failed && records[1].RetryScheduled, "failed retryable outcome");
        Equal(started, records[2].StartedAt, "dispatch timestamp persistence");
        Equal(finished, records[2].FinishedAt, "completion timestamp persistence");
        Equal("Completed result", records[2].Summary, "summary persistence");
        True(records[1].FinishedAt.HasValue, "failure result timestamp");
    }
    finally { if (Directory.Exists(directory)) Directory.Delete(directory, true); }
}

static void CheckBoundedRunHistory()
{
    var routine = ClickyRoutine.Create("demo", "History", "Run", 30);
    var start = DateTimeOffset.Parse("2026-11-24T10:00:00Z");
    for (var i = 1; i <= 60; i++)
    {
        var at = start.AddMinutes(i);
        routine.RecordDispatch(at, "task-" + i, "scheduled");
        routine.RecordOutcome(at.AddSeconds(1), "result-" + i, failed: i == 60, shouldRetry: i == 60);
    }
    Equal(50, routine.RunHistory.Count, "bounded history size");
    Equal(60, routine.RunHistory[0].RunNumber, "newest retained record");
    Equal(11, routine.RunHistory[^1].RunNumber, "oldest retained record");

    var longSummary = new string('x', 6000);
    var summaryRoutine = ClickyRoutine.Create("demo", "Long summary", "Run", 30);
    summaryRoutine.RecordDispatch(start, "long-task", "scheduled");
    summaryRoutine.RecordOutcome(start.AddMinutes(1), longSummary, failed: false, shouldRetry: false);
    Equal(5000, summaryRoutine.RunHistory[0].Summary!.Length, "history summary cap");
    var boundedJson = JsonSerializer.Serialize(summaryRoutine);
    True(boundedJson.Length < 30000, "bounded history serialized size");

    var legacy = JsonSerializer.Deserialize<ClickyRoutine>("{\"Id\":\"legacy\",\"RunCount\":2,\"LastRunStartedAt\":\"2026-11-24T10:00:00Z\",\"LastRunFinishedAt\":\"2026-11-24T10:01:00Z\",\"LastRunSummary\":\"old result\",\"LastRunFailed\":true}")!;
    Equal(1, legacy.RunHistory.Count, "legacy summary migrated");
    Equal(2, legacy.RunHistory[0].RunNumber, "legacy run number");
    Equal("old result", legacy.RunHistory[0].Summary, "legacy summary retained");

        var limit = ClickyRoutine.Create("demo", "Limit", "Run", 30);
        limit.RecordDispatch(start, "limit-task", "scheduled");
        limit.RecordAgentMessageLimit(start.AddMinutes(1), "Daily allowance reached", start.AddHours(6));
        True(limit.RunHistory[0].RetryScheduled, "message-limit delayed retry status");
        var interrupted = ClickyRoutine.Create("demo", "Interrupted", "Run", 30);
        interrupted.RecordDispatch(start, "interrupted-task", "manual");
        interrupted.RecordOutcome(start.AddMinutes(1), "Stopped before result", failed: true, shouldRetry: true, partial: true);
        True(interrupted.RunHistory[0].Partial && interrupted.RunHistory[0].RetryScheduled, "interrupted partial retry status");
}

static void CheckOverdueRunCoalescing()
{
    var directory = Path.Combine(Path.GetTempPath(), "HeyClicky-OverdueRoutineChecks", Guid.NewGuid().ToString("N"));
    Directory.CreateDirectory(directory);
    try
    {
        var now = DateTimeOffset.Parse("2026-11-24T12:00:00Z");
        var routine = ClickyRoutine.Create("demo", "Overdue", "Run once after downtime", 2);
        routine.RunCount = 4;
        routine.LastRunStartedAt = now.AddDays(-1);
        routine.LastRunFinishedAt = now.AddDays(-1).AddMinutes(1);
        routine.LastRunSummary = "Previous attempt failed";
        routine.LastRunFailed = true;
        routine.LastRunTaskId = "previous-task";
        routine.PendingRetryAt = now.AddDays(-2);
        routine.NextRunAt = now.AddDays(-2);
        File.WriteAllText(Path.Combine(directory, "routines.json"), JsonSerializer.Serialize(new[] { routine }));

        using (var scheduler = new RoutineScheduler(directory, new FakeRoutineHost()))
        {
            scheduler.SettleOverdue(now);
            var settled = scheduler.Routines.Single();
            Equal(now.AddMinutes(3), settled.NextRunAt, "coalesced catch-up time");
            Equal(now.AddMinutes(3), settled.PendingRetryAt, "pending retry follows catch-up time");
            Equal(4, settled.RunCount, "missed intervals do not create synthetic runs");
            Equal(1, settled.RunHistory.Count, "missed intervals do not create history records");
        }

        using var reloaded = new RoutineScheduler(directory, new FakeRoutineHost());
        var restored = reloaded.Routines.Single();
        Equal(now.AddMinutes(3), restored.NextRunAt, "persisted coalesced catch-up time");
        Equal(now.AddMinutes(3), restored.PendingRetryAt, "persisted pending retry time");
        Equal(4, restored.RunCount, "run count after restart");
    }
    finally
    {
        if (Directory.Exists(directory)) Directory.Delete(directory, recursive: true);
    }
}

static void CheckLegacySingleRoutineLoad()
{
    var directory = Path.Combine(Path.GetTempPath(), "HeyClicky-LegacyRoutineChecks", Guid.NewGuid().ToString("N"));
    Directory.CreateDirectory(directory);

    try
    {
        var routine = ClickyRoutine.Create("", "Legacy lead scan", "Find public leads", 1440, jobId: "25021ed849");
        routine.RunCount = 1;
        routine.NextRunAt = DateTimeOffset.Now.AddMinutes(-10);
        File.WriteAllText(Path.Combine(directory, "routines.json"), JsonSerializer.Serialize(routine));

        var host = new FakeRoutineHost();
        using var scheduler = new RoutineScheduler(directory, host);
        var restored = scheduler.Routines.Single();
        Equal(routine.Id, restored.Id, "legacy routine id");
        Equal("Legacy lead scan", restored.Title, "legacy routine title");
        Equal("25021ed849", restored.JobId, "legacy job owner");
        Equal(1, restored.RunCount, "legacy run count");
        Equal(routine.NextRunAt, restored.NextRunAt, "legacy next run time");
        True(scheduler.RunNowAsync(routine.Id).GetAwaiter().GetResult(), "legacy job routine run-now dispatch");
        Equal(1, host.JobRoutineLaunches, "legacy job routine host launch count");
        Equal("Find public leads", host.LastPromptTask, "legacy job routine prompt");
    }
    finally
    {
        if (Directory.Exists(directory)) Directory.Delete(directory, recursive: true);
    }
}

static void CheckSchedulerPersistenceAndDispatch()
{
    var directory = Path.Combine(Path.GetTempPath(), "HeyClicky-RoutineSchedulerChecks", Guid.NewGuid().ToString("N"));
    Directory.CreateDirectory(directory);

    try
    {
        var host = new FakeRoutineHost();
        string routineId;

        using (var scheduler = new RoutineScheduler(directory, host))
        {
            var routine = scheduler.CreateRoutine("demo", "Initial title", "Initial prompt", 30, runImmediately: false);
            routineId = routine.Id;
            True(File.Exists(Path.Combine(directory, "routines.json")), "routine state file created");

            scheduler.UpdateDetails(routineId, "  Updated title  ", "  Updated prompt  ");
            scheduler.SetInterval(routineId, 45);
            scheduler.SetPaused(routineId, paused: true);

            var persisted = ReadSingleRoutine(directory);
            Equal("Updated title", persisted.Title, "persisted title edit");
            Equal("Updated prompt", persisted.TaskPrompt, "persisted prompt edit");
            Equal(45, persisted.IntervalMinutes, "persisted cadence edit");
            True(persisted.IsPaused, "persisted pause state");
        }

        using (var reloaded = new RoutineScheduler(directory, host))
        {
            var restored = reloaded.Routines.Single();
            Equal(routineId, restored.Id, "restored routine id");
            Equal("Updated title", restored.Title, "restored title");
            True(restored.IsPaused, "restored pause state");

            reloaded.SetPaused(routineId, paused: false);
            True(reloaded.RunNowAsync(routineId).GetAwaiter().GetResult(), "run-now dispatch result");
            Equal(1, host.RoutineLaunches, "host routine launch count");
            Equal(1, reloaded.Routines.Single().RunCount, "run count after dispatch");
            Equal("task-1", reloaded.Routines.Single().LastRunTaskId, "task id after dispatch");
            Equal("Updated prompt", host.LastPromptTask, "prompt forwarded to host");

            reloaded.Delete(routineId);
            Equal(0, reloaded.Routines.Count, "routine removed from scheduler");
        }

        using (var afterDelete = new RoutineScheduler(directory, host))
        {
            Equal(0, afterDelete.Routines.Count, "deleted routine stays deleted after reload");
        }
    }
    finally
    {
        if (Directory.Exists(directory))
            Directory.Delete(directory, recursive: true);
    }
}

static void CheckRoutinesToolLifecycle()
{
    var directory = Path.Combine(Path.GetTempPath(), "HeyClicky-RoutinesToolChecks", Guid.NewGuid().ToString("N"));
    var state = Path.Combine(directory, "state");
    var projects = Path.Combine(directory, "projects");
    Directory.CreateDirectory(projects);
    AgentDefaults.Configure(state);

    try
    {
        var host = new FakeRoutineHost();
        var jobs = new ClickyJobStore();
        using var scheduler = new RoutineScheduler(state, host);
        var tool = new RoutinesTool(scheduler, jobs, _ => null, _ => null, () => projects);

        var created = tool.RunAsync("""{"action":"create","title":"Morning review","task":"Review latest public leads","every_minutes":30,"first_run":"scheduled"}""")
            .GetAwaiter().GetResult();
        Equal("created", created["status"]!.GetValue<string>(), "tool create status");
        var routine = scheduler.Routines.Single();
        True(routine.JobId is not null, "tool-owned routine job id");
        True(Directory.Exists(Path.Combine(projects, "jobs")), "tool-created routine job folder");
        True(tool.ContextNote().Contains("Morning review", StringComparison.Ordinal), "routine context note");

        var updateJson = JsonSerializer.Serialize(new { action = "update", routine_id = routine.Id, title = "Updated review", task = "Review new public leads", every_minutes = 60 });
        Equal("updated", tool.RunAsync(updateJson).GetAwaiter().GetResult()["status"]!.GetValue<string>(), "tool update status");
        Equal("Updated review", routine.Title, "updated routine title");
        Equal(60, routine.IntervalMinutes, "updated routine interval");

        var pauseJson = JsonSerializer.Serialize(new { action = "pause", routine_id = routine.Id });
        Equal("paused", tool.RunAsync(pauseJson).GetAwaiter().GetResult()["status"]!.GetValue<string>(), "tool pause status");
        True(routine.IsPaused, "paused state");
        var resumeJson = JsonSerializer.Serialize(new { action = "resume", routine_id = routine.Id });
        Equal("resumed", tool.RunAsync(resumeJson).GetAwaiter().GetResult()["status"]!.GetValue<string>(), "tool resume status");
        True(!routine.IsPaused, "resumed state");

        var runNowJson = JsonSerializer.Serialize(new { action = "run_now", routine_id = routine.Id });
        Equal("started", tool.RunAsync(runNowJson).GetAwaiter().GetResult()["status"]!.GetValue<string>(), "tool run-now status");
        Equal(1, host.JobRoutineLaunches, "job routine host launch count");
        Equal("Review new public leads", host.LastPromptTask, "job routine prompt passed to host");
        Equal(false, host.LastJobRunScheduled, "manual run-now launch mode");

        var deleteJson = JsonSerializer.Serialize(new { action = "delete", routine_id = routine.Id });
        Equal("deleted", tool.RunAsync(deleteJson).GetAwaiter().GetResult()["status"]!.GetValue<string>(), "tool delete status");
        Equal(0, scheduler.Routines.Count, "routine removed after tool delete");
    }
    finally
    {
        if (Directory.Exists(directory)) Directory.Delete(directory, recursive: true);
    }
}

static void CheckAutomaticTimerDispatch()
{
    var directory = Path.Combine(Path.GetTempPath(), "HeyClicky-RoutineTimerChecks", Guid.NewGuid().ToString("N"));
    Directory.CreateDirectory(directory);

    try
    {
        var host = new FakeRoutineHost();
        using var scheduler = new RoutineScheduler(directory, host);
        var routine = scheduler.CreateRoutine("demo", "Timer check", "Run from timer", 2, runImmediately: false);
        routine.NextRunAt = DateTimeOffset.Now.AddSeconds(2);

        scheduler.Start();
        var deadline = DateTimeOffset.UtcNow.AddSeconds(15);
        while (host.RoutineLaunches == 0 && DateTimeOffset.UtcNow < deadline)
            Thread.Sleep(100);

        Equal(1, host.RoutineLaunches, "automatic timer launch count");
        Equal("Run from timer", host.LastPromptTask, "timer-dispatched prompt");
    }
    finally
    {
        if (Directory.Exists(directory)) Directory.Delete(directory, recursive: true);
    }
}

static void CheckAgentServiceScheduledDispatch()
{
    RunAgentServiceScheduledDispatchAsync().GetAwaiter().GetResult();
}

static async Task RunAgentServiceScheduledDispatchAsync(bool useLiveModal = false)
{
    var root = FindRecoveryRoot(AppContext.BaseDirectory);
    var temp = Directory.CreateTempSubdirectory("HeyClicky-AgentRoutineChecks-");
    LocalResponsesServer? responses = null;
    OpenRouterLocalSettings providerSettings;
    if (useLiveModal)
    {
        providerSettings = OpenRouterLocalSettings.FromEnvironment();
        if (!providerSettings.IsModal || !providerSettings.IsReady)
            throw new InvalidOperationException("Live scheduler check requires the configured private Modal provider and credentials.");
    }
    else
    {
        responses = new LocalResponsesServer("routine-mock-key-never-log");
        await responses.StartAsync();
        providerSettings = new OpenRouterLocalSettings(true, "routine-mock-key-never-log", responses.BaseUrl, "openrouter/free");
    }
    var denyWorker = useLiveModal ? null : new DenyWorkerHandler();
    var allowOnlyModal = useLiveModal ? new AllowOnlyModalHandler(providerSettings.BaseUrl) : null;
    using var http = new HttpClient((HttpMessageHandler?)allowOnlyModal ?? denyWorker!);
    var options = new AgentRuntimeOptions
    {
        CodexHome = Path.Combine(temp.FullName, "codex"),
        ProjectsRoot = Path.Combine(temp.FullName, "projects"),
        StateDirectory = Path.Combine(temp.FullName, "state"),
        RuntimeDirectory = Path.Combine(root, "verification", "recovered-live-package", "CodexRuntime"),
        BundledResourcesDirectory = Path.Combine(root, "resources", "BundledResources"),
        OpenRouterLocal = providerSettings
    };
    var endpoints = new ClickyEndpoints(new Uri("https://worker.invalid"), new Uri("https://supabase.invalid"), "anon-test-key");
    var service = new AgentService(
        endpoints,
        _ => Task.FromResult<string?>(null),
        http,
        new ClientIdentity("windows", "routine-agent-test", "1", "test", Environment.OSVersion.VersionString, Array.Empty<string>()),
        options);

    try
    {
        var clicky = service.CreateClicky("Scheduled verification", "Test agent", "Runs a local scheduled check.");
        var routine = service.Routines.CreateRoutine(clicky.Slug, "Scheduled agent check", "Reply with READY only.", 2, runImmediately: false);
        // Start() intentionally settles overdue persisted routines by three
        // minutes; set a near-future deadline so the real timer fires it.
        routine.NextRunAt = DateTimeOffset.Now.AddSeconds(3);
        service.Routines.Start();

        var deadline = DateTimeOffset.UtcNow.AddMinutes(2);
        AgentTaskDetail? detail = null;
        string? taskId = null;
        while (DateTimeOffset.UtcNow < deadline)
        {
            var current = service.Routines.Routines.Single();
            taskId = current.LastRunTaskId;
            if (taskId is not null)
            {
                detail = service.GetTaskDetail(taskId);
                if (detail?.Snapshot.Status is AgentTaskStatus.Finished or AgentTaskStatus.Failed or AgentTaskStatus.Stopped)
                    break;
            }
            await Task.Delay(200);
        }

        if (taskId is null)
            throw new InvalidOperationException("The real RoutineScheduler timer did not dispatch a task.");
        if (detail?.Snapshot.Status != AgentTaskStatus.Finished)
            throw new InvalidOperationException("Scheduled AgentService task did not finish. Status=" + detail?.Snapshot.Status + "; failure=" + detail?.FailureMessage);
        if (!(detail.Snapshot.FinalResponseMarkdown ?? "").Contains("READY", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Scheduled agent finished without its mocked response.");
        if (!useLiveModal && responses is not null && (!responses.RequestReceived || !responses.AuthorizationWasValid))
            throw new InvalidOperationException("The scheduled task did not reach the authenticated local Responses API endpoint.");
        if (denyWorker is not null && denyWorker.Calls != 0)
            throw new InvalidOperationException($"Scheduled local task unexpectedly called the HeyClicky worker ({denyWorker.Calls} calls).");
        if (allowOnlyModal is not null && (allowOnlyModal.BlockedCalls != 0 || allowOnlyModal.AllowedCalls == 0))
            throw new InvalidOperationException($"Scheduled Modal task did not stay on its private endpoint (allowed={allowOnlyModal.AllowedCalls}, blocked={allowOnlyModal.BlockedCalls}).");
        if (service.Routines.Routines.Single().RunCount != 1)
            throw new InvalidOperationException("The scheduler did not record the completed scheduled run.");
        Console.WriteLine(useLiveModal
            ? "PASS real RoutineScheduler timer launched AgentService and completed a live private Modal Responses turn without worker calls"
            : "PASS real RoutineScheduler timer launched AgentService and completed a local OpenRouter Responses turn without worker calls");
    }
    finally
    {
        service.Routines.Stop();
        await service.DisposeAsync();
        if (responses is not null) await responses.DisposeAsync();
        for (var attempt = 0; attempt < 10 && temp.Exists; attempt++)
        {
            try { temp.Delete(true); }
            catch (IOException) { await Task.Delay(300); }
            catch (UnauthorizedAccessException) { await Task.Delay(300); }
        }
        if (temp.Exists) Console.Error.WriteLine("Temporary scheduled-agent test data remains: " + temp.FullName);
    }
}

static string FindRecoveryRoot(string start)
{
    var directory = new DirectoryInfo(start);
    while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "HeyClicky-Recovered.sln")))
        directory = directory.Parent;
    return directory?.FullName ?? throw new DirectoryNotFoundException("Could not locate the recovery root.");
}

static ClickyRoutine ReadSingleRoutine(string directory)
{
    var routines = JsonSerializer.Deserialize<List<ClickyRoutine>>(File.ReadAllText(Path.Combine(directory, "routines.json")));
    return routines?.Single() ?? throw new InvalidOperationException("expected one persisted routine");
}

static void Equal<T>(T expected, T actual, string label)
{
    if (!EqualityComparer<T>.Default.Equals(expected, actual))
        throw new InvalidOperationException($"{label}: expected '{expected}', got '{actual}'");
}

static void True(bool value, string label)
{
    if (!value)
        throw new InvalidOperationException($"{label}: expected true");
}

sealed class FakeRoutineHost : IRoutineHost
{
    public int RoutineLaunches { get; private set; }
    public int JobRoutineLaunches { get; private set; }
    public string? LastPromptTask { get; private set; }
    public bool? LastJobRunScheduled { get; private set; }
    public bool IsSignedIn => true;

    public bool ClickyExists(string slug) => slug == "demo";
    public bool IsClickyBusy(string slug) => false;
    public bool IsClickyAwaitingExtraUsage(string slug) => false;

    public Task<string?> LaunchRoutineRunAsync(ClickyRoutine routine, int runNumber, string prompt, string launchContext)
    {
        RoutineLaunches++;
        LastPromptTask = routine.TaskPrompt;
        return Task.FromResult<string?>("task-1");
    }

    public bool JobExists(string jobId) => true;
    public bool IsJobBusy(string jobId) => false;
    public bool IsJobAwaitingExtraUsage(string jobId) => false;
    public Task<string?> LaunchJobRoutineRunAsync(ClickyRoutine routine, int runNumber, string prompt, bool scheduled)
    {
        JobRoutineLaunches++;
        LastPromptTask = routine.TaskPrompt;
        LastJobRunScheduled = scheduled;
        return Task.FromResult<string?>("job-task-1");
    }
    public string? CreateJobForMovedRoutine(ClickyRoutine routine) => null;
    public void RetireClickysNoteForMovedRoutineJob(string jobId, bool onlyWhenLeft) { }
}

sealed class DenyWorkerHandler : HttpMessageHandler
{
    public int Calls;
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        Interlocked.Increment(ref Calls);
        throw new InvalidOperationException("Unexpected HTTP call to the original HeyClicky worker in local mode.");
    }
}

sealed class AllowOnlyModalHandler : DelegatingHandler
{
    private readonly Uri allowedEndpoint;
    public int AllowedCalls;
    public int BlockedCalls;

    public AllowOnlyModalHandler(string endpoint) : base(new HttpClientHandler())
    {
        allowedEndpoint = new Uri(endpoint, UriKind.Absolute);
    }

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        bool directModal = request.RequestUri is not null
            && request.RequestUri.Scheme == allowedEndpoint.Scheme
            && request.RequestUri.Authority == allowedEndpoint.Authority
            && request.RequestUri.AbsolutePath.StartsWith(allowedEndpoint.AbsolutePath.TrimEnd('/') + "/", StringComparison.Ordinal);
        bool localRetryRelay = request.RequestUri is not null
            && request.RequestUri.IsLoopback
            && request.RequestUri.Scheme == Uri.UriSchemeHttp
            && request.RequestUri.AbsolutePath.EndsWith("/responses", StringComparison.Ordinal);
        if (!directModal && !localRetryRelay)
        {
            Interlocked.Increment(ref BlockedCalls);
            throw new InvalidOperationException("Unexpected non-Modal HTTP call in the live scheduled task.");
        }

        Interlocked.Increment(ref AllowedCalls);
        return base.SendAsync(request, cancellationToken);
    }
}

sealed class LocalResponsesServer : IAsyncDisposable
{
    private readonly HttpListener listener = new();
    private readonly CancellationTokenSource stop = new();
    private Task? serveTask;
    private readonly string expectedAuthorization;
    public string BaseUrl { get; }
    public bool RequestReceived { get; private set; }
    public bool AuthorizationWasValid { get; private set; }

    public LocalResponsesServer(string key)
    {
        expectedAuthorization = "Bearer " + key;
        using var probe = new TcpListener(IPAddress.Loopback, 0);
        probe.Start();
        var port = ((IPEndPoint)probe.LocalEndpoint).Port;
        probe.Stop();
        BaseUrl = $"http://127.0.0.1:{port}/api/v1";
        listener.Prefixes.Add($"http://127.0.0.1:{port}/");
    }

    public Task StartAsync()
    {
        listener.Start();
        serveTask = ServeAsync(stop.Token);
        return Task.CompletedTask;
    }

    private async Task ServeAsync(CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested)
        {
            HttpListenerContext context;
            try { context = await listener.GetContextAsync().WaitAsync(cancellationToken); }
            catch (OperationCanceledException) { break; }
            catch (HttpListenerException) when (cancellationToken.IsCancellationRequested) { break; }

            RequestReceived = context.Request.HttpMethod == "POST" && context.Request.Url?.AbsolutePath.EndsWith("/responses", StringComparison.Ordinal) == true;
            AuthorizationWasValid = string.Equals(context.Request.Headers["Authorization"], expectedAuthorization, StringComparison.Ordinal);
            if (!RequestReceived || !AuthorizationWasValid)
            {
                context.Response.StatusCode = 401;
                context.Response.Close();
                continue;
            }

            context.Response.StatusCode = 200;
            context.Response.ContentType = "text/event-stream";
            context.Response.Headers["Cache-Control"] = "no-cache";
            context.Response.SendChunked = true;
            var now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            const string responseId = "resp_routine_ready_1";
            const string itemId = "msg_routine_ready_1";
            var response = new
            {
                id = responseId, @object = "response", created_at = now, status = "completed",
                error = (object?)null, incomplete_details = (object?)null, instructions = (string?)null,
                max_output_tokens = (int?)null, model = "openrouter/free",
                output = new[] { new { id = itemId, type = "message", status = "completed", role = "assistant", content = new[] { new { type = "output_text", text = "READY", annotations = Array.Empty<object>() } } } },
                parallel_tool_calls = true, previous_response_id = (string?)null,
                reasoning = new { effort = "low", summary = "auto" }, store = false,
                temperature = (double?)null, text = new { format = new { type = "text" }, verbosity = "medium" },
                tool_choice = "auto", tools = Array.Empty<object>(), top_p = (double?)null,
                truncation = "disabled", usage = new { input_tokens = 1, input_tokens_details = new { cached_tokens = 0 }, output_tokens = 1, output_tokens_details = new { reasoning_tokens = 0 }, total_tokens = 2 },
                user = (string?)null, metadata = new { }
            };
            await WriteEventAsync(context, "response.created", new { response = new { id = responseId, @object = "response", created_at = now, status = "in_progress", model = "openrouter/free", output = Array.Empty<object>() }, sequence_number = 0 }, cancellationToken);
            await WriteEventAsync(context, "response.output_item.added", new { output_index = 0, item = new { id = itemId, type = "message", status = "in_progress", role = "assistant", content = Array.Empty<object>() }, sequence_number = 1 }, cancellationToken);
            await WriteEventAsync(context, "response.content_part.added", new { item_id = itemId, output_index = 0, content_index = 0, part = new { type = "output_text", text = "", annotations = Array.Empty<object>() }, sequence_number = 2 }, cancellationToken);
            await WriteEventAsync(context, "response.output_text.delta", new { item_id = itemId, output_index = 0, content_index = 0, delta = "READY", sequence_number = 3 }, cancellationToken);
            await WriteEventAsync(context, "response.output_text.done", new { item_id = itemId, output_index = 0, content_index = 0, text = "READY", sequence_number = 4 }, cancellationToken);
            await WriteEventAsync(context, "response.content_part.done", new { item_id = itemId, output_index = 0, content_index = 0, part = new { type = "output_text", text = "READY", annotations = Array.Empty<object>() }, sequence_number = 5 }, cancellationToken);
            await WriteEventAsync(context, "response.output_item.done", new { output_index = 0, item = new { id = itemId, type = "message", status = "completed", role = "assistant", content = new[] { new { type = "output_text", text = "READY", annotations = Array.Empty<object>() } } }, sequence_number = 6 }, cancellationToken);
            await WriteEventAsync(context, "response.completed", new { response, sequence_number = 7 }, cancellationToken);
            context.Response.Close();
        }
    }

    private static async Task WriteEventAsync(HttpListenerContext context, string eventName, object payload, CancellationToken cancellationToken)
    {
        var data = JsonNode.Parse(JsonSerializer.Serialize(payload))!.AsObject();
        data["type"] = eventName;
        var bytes = System.Text.Encoding.UTF8.GetBytes($"event: {eventName}\ndata: {data.ToJsonString()}\n\n");
        await context.Response.OutputStream.WriteAsync(bytes, cancellationToken);
        await context.Response.OutputStream.FlushAsync(cancellationToken);
    }

    public async ValueTask DisposeAsync()
    {
        stop.Cancel();
        listener.Close();
        if (serveTask is not null)
        {
            try { await serveTask.WaitAsync(TimeSpan.FromSeconds(3)); }
            catch (OperationCanceledException) { }
            catch (HttpListenerException) { }
            catch (TimeoutException) { }
        }
        stop.Dispose();
    }
}
