#nullable enable
using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace HeyClicky.Agents.Workflows;

public enum BrowserWorkflowRecordingState
{
    Idle,
    Starting,
    Recording,
    Stopping,
    Completed,
    Failed
}

public sealed record BrowserWorkflowRecordingSession(
    string Id,
    string BrowserInstanceId,
    string Purpose,
    string OutputDirectory,
    BrowserWorkflowRecordingState State,
    string? Error = null);

/// <summary>
/// Owns an explicitly started BrowserSkill user demonstration. Captured form values
/// are redacted by BrowserSkill, and all output is kept below the app's local state.
/// </summary>
public sealed class BrowserWorkflowRecordingService : IAsyncDisposable
{
    private static readonly TimeSpan StopTimeout = TimeSpan.FromSeconds(20);
    private readonly string executablePath;
    private readonly string browserSkillHome;
    private readonly string recordingsRoot;
    private readonly SemaphoreSlim gate = new(1, 1);
    private BrowserWorkflowRecordingSession? current;
    private Process? recordingProcess;
    private Task? monitorTask;
    private bool disposed;

    public BrowserWorkflowRecordingService(string executablePath, string browserSkillHome, string stateDirectory)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(executablePath);
        ArgumentException.ThrowIfNullOrWhiteSpace(browserSkillHome);
        ArgumentException.ThrowIfNullOrWhiteSpace(stateDirectory);
        this.executablePath = Path.GetFullPath(executablePath);
        this.browserSkillHome = Path.GetFullPath(browserSkillHome);
        recordingsRoot = Path.GetFullPath(Path.Combine(stateDirectory, "workflow-recordings"));
    }

    public BrowserWorkflowRecordingSession? Current => Volatile.Read(ref current);

    public event EventHandler<BrowserWorkflowRecordingSession>? SessionChanged;

    public async Task<BrowserWorkflowRecordingSession> StartAsync(
        string browserInstanceId,
        string? purpose = null,
        string? startUrl = null,
        CancellationToken cancellationToken = default)
    {
        browserInstanceId = ValidateBrowserInstanceId(browserInstanceId);
        purpose = ValidatePurpose(purpose);
        startUrl = ValidateStartUrl(startUrl);

        await gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            ObjectDisposedException.ThrowIf(disposed, this);
            if (current is { State: BrowserWorkflowRecordingState.Starting or BrowserWorkflowRecordingState.Recording or BrowserWorkflowRecordingState.Stopping })
                throw new InvalidOperationException("A browser demonstration is already being recorded.");
            if (!File.Exists(executablePath)) throw new FileNotFoundException("The bundled BrowserSkill CLI is missing.", executablePath);

            string id = Guid.NewGuid().ToString("N");
            string outputDirectory = Path.GetFullPath(Path.Combine(recordingsRoot, id));
            if (!outputDirectory.StartsWith(recordingsRoot + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("The recording path escaped the After Me data directory.");
            Directory.CreateDirectory(outputDirectory);

            var session = new BrowserWorkflowRecordingSession(id, browserInstanceId, purpose ?? "", outputDirectory, BrowserWorkflowRecordingState.Starting);
            var process = new Process
            {
                StartInfo = CreateStartInfo(BuildStartArguments(browserInstanceId, outputDirectory, startUrl, purpose)),
                EnableRaisingEvents = true
            };
            if (!process.Start()) throw new InvalidOperationException("BrowserSkill recording did not start.");

            recordingProcess?.Dispose();
            recordingProcess = process;
            Publish(session with { State = BrowserWorkflowRecordingState.Recording });
            monitorTask = MonitorRecordingAsync(process, session);
            return Current!;
        }
        catch (Exception ex) when (ex is not OperationCanceledException and not ObjectDisposedException)
        {
            if (current is { State: BrowserWorkflowRecordingState.Starting })
                Publish(current with { State = BrowserWorkflowRecordingState.Failed, Error = SafeError(ex) });
            throw;
        }
        finally { gate.Release(); }
    }

    public async Task<BrowserWorkflowRecordingSession> StopAsync(CancellationToken cancellationToken = default)
    {
        BrowserWorkflowRecordingSession session;
        Process? process;
        await gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            if (current is null) throw new InvalidOperationException("No browser demonstration is active.");
            session = current;
            if (session.State == BrowserWorkflowRecordingState.Completed) return session;
            if (session.State == BrowserWorkflowRecordingState.Failed) throw new InvalidOperationException(session.Error ?? "Browser recording failed.");
            process = recordingProcess;
            if (process is null) throw new InvalidOperationException("The BrowserSkill recording process is unavailable.");
            Publish(session with { State = BrowserWorkflowRecordingState.Stopping });
        }
        finally { gate.Release(); }

        try
        {
            await RunStopCommandAsync(session.OutputDirectory, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            string recoveryTracePath = Path.Combine(session.OutputDirectory, "trace.json");
            BrowserWorkflowRecordingSession recovery = process!.HasExited && File.Exists(recoveryTracePath)
                ? session with { State = BrowserWorkflowRecordingState.Completed }
                : session with { State = BrowserWorkflowRecordingState.Recording, Error = SafeError(ex) };
            Publish(recovery);
            throw;
        }
        using CancellationTokenSource timeout = new(StopTimeout);
        using CancellationTokenSource linked = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, timeout.Token);
        try
        {
            await process.WaitForExitAsync(linked.Token).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (timeout.IsCancellationRequested && !cancellationToken.IsCancellationRequested)
        {
            if (!process.HasExited) process.Kill(entireProcessTree: true);
            await process.WaitForExitAsync(CancellationToken.None).ConfigureAwait(false);
            var failed = session with { State = BrowserWorkflowRecordingState.Failed, Error = "BrowserSkill did not finish after the stop request." };
            Publish(failed);
            return failed;
        }

        string tracePath = Path.Combine(session.OutputDirectory, "trace.json");
        if (process.ExitCode != 0 || !File.Exists(tracePath))
        {
            var failed = session with { State = BrowserWorkflowRecordingState.Failed, Error = "BrowserSkill stopped without producing a trace package." };
            Publish(failed);
            return failed;
        }

        var completed = session with { State = BrowserWorkflowRecordingState.Completed };
        Publish(completed);
        return completed;
    }

    public static string[] BuildStartArguments(string browserInstanceId, string outputDirectory, string? startUrl, string? purpose)
    {
        browserInstanceId = ValidateBrowserInstanceId(browserInstanceId);
        ArgumentException.ThrowIfNullOrWhiteSpace(outputDirectory);
        string output = Path.GetFullPath(outputDirectory);
        startUrl = ValidateStartUrl(startUrl);
        purpose = ValidatePurpose(purpose);

        var arguments = new System.Collections.Generic.List<string>
        {
            "record", "start", "--browser", browserInstanceId,
            "--redact-values", "--json", "--output", output
        };
        if (startUrl is not null) { arguments.Add("--url"); arguments.Add(startUrl); }
        if (purpose is not null) { arguments.Add("--purpose"); arguments.Add(purpose); }
        return arguments.ToArray();
    }

    private async Task MonitorRecordingAsync(Process process, BrowserWorkflowRecordingSession session)
    {
        Task drainStdout = process.StandardOutput.BaseStream.CopyToAsync(Stream.Null);
        Task drainStderr = process.StandardError.BaseStream.CopyToAsync(Stream.Null);
        try
        {
            await process.WaitForExitAsync().ConfigureAwait(false);
            await Task.WhenAll(drainStdout, drainStderr).ConfigureAwait(false);
            BrowserWorkflowRecordingSession? active = Current;
            if (active?.Id != session.Id || active.State == BrowserWorkflowRecordingState.Stopping) return;
            string tracePath = Path.Combine(session.OutputDirectory, "trace.json");
            if (process.ExitCode == 0 && File.Exists(tracePath))
                Publish(active with { State = BrowserWorkflowRecordingState.Completed });
            else
                Publish(active with { State = BrowserWorkflowRecordingState.Failed, Error = "BrowserSkill exited without producing a trace package." });
        }
        catch (Exception ex)
        {
            BrowserWorkflowRecordingSession? active = Current;
            if (active?.Id == session.Id) Publish(active with { State = BrowserWorkflowRecordingState.Failed, Error = SafeError(ex) });
        }
    }

    private async Task RunStopCommandAsync(string outputDirectory, CancellationToken cancellationToken)
    {
        var process = new Process { StartInfo = CreateStartInfo("record", "stop", "--json", "--output", outputDirectory) };
        if (!process.Start()) throw new InvalidOperationException("BrowserSkill stop command did not start.");
        using (process)
        {
            Task drainStdout = process.StandardOutput.BaseStream.CopyToAsync(Stream.Null);
            Task drainStderr = process.StandardError.BaseStream.CopyToAsync(Stream.Null);
            using CancellationTokenSource timeout = new(StopTimeout);
            using CancellationTokenSource linked = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, timeout.Token);
            try { await process.WaitForExitAsync(linked.Token).ConfigureAwait(false); }
            catch (OperationCanceledException)
            {
                if (!process.HasExited) process.Kill(entireProcessTree: true);
                await process.WaitForExitAsync(CancellationToken.None).ConfigureAwait(false);
                if (timeout.IsCancellationRequested && !cancellationToken.IsCancellationRequested)
                    throw new TimeoutException("BrowserSkill did not respond to the recording stop request.");
                throw;
            }
            await Task.WhenAll(drainStdout, drainStderr).ConfigureAwait(false);
            if (process.ExitCode != 0) throw new InvalidOperationException("BrowserSkill could not stop the recording. The recording remains available to recover manually.");
        }
    }

    private ProcessStartInfo CreateStartInfo(params string[] arguments)
    {
        var info = new ProcessStartInfo(executablePath)
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            WorkingDirectory = recordingsRoot
        };
        foreach (string argument in arguments) info.ArgumentList.Add(argument);
        info.Environment["BSK_HOME"] = browserSkillHome;
        info.Environment["BSK_AUTO_START"] = "0";
        info.Environment["BSK_BROWSER_WAIT_MS"] = "0";
        info.Environment.Remove("BSK_DAEMONIZED");
        info.Environment.Remove("BSK_DAEMON_REPLACES_PID");
        return info;
    }

    private BrowserWorkflowRecordingSession Publish(BrowserWorkflowRecordingSession session)
    {
        Volatile.Write(ref current, session);
        try { SessionChanged?.Invoke(this, session); } catch (Exception ex) { Trace.WriteLine("[After Me Learn Mode] " + ex.Message); }
        return session;
    }

    private static string ValidateBrowserInstanceId(string? id)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);
        string normalized = id.Trim();
        if (normalized.Length > 128 || normalized.Any(char.IsControl)) throw new ArgumentException("Browser profile id is invalid.", nameof(id));
        return normalized;
    }

    private static string? ValidateStartUrl(string? url)
    {
        if (string.IsNullOrWhiteSpace(url)) return null;
        if (url.Length > 2048 || !Uri.TryCreate(url, UriKind.Absolute, out Uri? parsed)
            || (parsed.Scheme != Uri.UriSchemeHttp && parsed.Scheme != Uri.UriSchemeHttps))
            throw new ArgumentException("A browser recording URL must be an absolute HTTP or HTTPS URL.", nameof(url));
        return parsed.AbsoluteUri;
    }

    private static string? ValidatePurpose(string? purpose)
    {
        if (string.IsNullOrWhiteSpace(purpose)) return null;
        string normalized = purpose.Trim();
        if (normalized.Length > 300 || normalized.Any(char.IsControl)) throw new ArgumentException("Recording purpose must be at most 300 characters.", nameof(purpose));
        return normalized;
    }

    private static string SafeError(Exception exception) => exception.Message.Length <= 240 ? exception.Message : exception.Message[..240];

    public async ValueTask DisposeAsync()
    {
        if (disposed) return;
        if (Current is { State: BrowserWorkflowRecordingState.Recording or BrowserWorkflowRecordingState.Starting })
        {
            try { await StopAsync(CancellationToken.None).ConfigureAwait(false); }
            catch (Exception ex) { Trace.WriteLine("[After Me Learn Mode shutdown] " + ex.Message); }
        }
        await gate.WaitAsync().ConfigureAwait(false);
        try { disposed = true; recordingProcess?.Dispose(); recordingProcess = null; }
        finally { gate.Release(); gate.Dispose(); }
        if (monitorTask is not null)
        {
            try { await monitorTask.ConfigureAwait(false); } catch { }
        }
    }
}
