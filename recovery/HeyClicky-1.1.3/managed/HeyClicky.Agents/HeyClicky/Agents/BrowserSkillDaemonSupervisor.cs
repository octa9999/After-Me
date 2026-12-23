using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace HeyClicky.Agents;

public sealed record BrowserSkillProfile(
    string InstanceId,
    string BrowserName,
    string BrowserVersion,
    string ExtensionVersion,
    string Label,
    bool Unresponsive);

public sealed record BrowserSkillRuntimeStatus(
    bool DaemonRunning,
    int? DaemonProcessId,
    string? DaemonVersion,
    IReadOnlyList<string> ConnectedBrowsers,
    string? Error)
{
    public IReadOnlyList<BrowserSkillProfile> Profiles { get; internal init; } = Array.Empty<BrowserSkillProfile>();

    public int BrowserCount => ConnectedBrowsers.Count;

    public static BrowserSkillRuntimeStatus Unavailable(string error) =>
        new(false, null, null, Array.Empty<string>(), error);
}

/// <summary>
/// Owns the BrowserSkill local daemon for the lifetime of Open Clicky and
/// reports whether the browser extension has connected to it.
/// </summary>
public sealed class BrowserSkillDaemonSupervisor : IAsyncDisposable
{
    private static readonly TimeSpan StatusTimeout = TimeSpan.FromSeconds(4);
    private readonly string executablePath;
    private readonly string homeDirectory;
    private readonly SemaphoreSlim gate = new(1, 1);
    private readonly CancellationTokenSource lifetime = new();
    private Process? ownedDaemon;
    private Task? monitor;
    private BrowserSkillRuntimeStatus status = BrowserSkillRuntimeStatus.Unavailable("BrowserSkill has not started.");
    private bool disposed;

    public BrowserSkillDaemonSupervisor(string executablePath, string homeDirectory)
    {
        this.executablePath = Path.GetFullPath(executablePath);
        this.homeDirectory = Path.GetFullPath(homeDirectory);
    }

    public BrowserSkillRuntimeStatus Status => Volatile.Read(ref status);

    public bool OwnsDaemon => ownedDaemon is { HasExited: false };

    public event EventHandler<BrowserSkillRuntimeStatus>? StatusChanged;

    public async Task<BrowserSkillRuntimeStatus> StartAsync(CancellationToken cancellationToken = default)
    {
        await gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            ObjectDisposedException.ThrowIf(disposed, this);
            if (!File.Exists(executablePath))
                return Publish(BrowserSkillRuntimeStatus.Unavailable("The bundled BrowserSkill CLI is missing."));

            Directory.CreateDirectory(homeDirectory);
            BrowserSkillRuntimeStatus existing = await QueryStatusAsync(cancellationToken).ConfigureAwait(false);
            if (existing.DaemonRunning)
            {
                // An adopted daemon may have been started by an older Open Clicky
                // build with BrowserSkill's five-minute session timeout. Replace
                // it once at app startup so long desktop/shell phases cannot let
                // the browser Agent Window expire underneath the running task.
                await RunCliAsync(new[] { "daemon", "stop" }, TimeSpan.FromSeconds(8), cancellationToken).ConfigureAwait(false);
                await WaitForDaemonToStopAsync(cancellationToken).ConfigureAwait(false);
            }

            await StartOwnedDaemonAsync(cancellationToken).ConfigureAwait(false);
            BrowserSkillRuntimeStatus ready = await WaitForDaemonAsync(cancellationToken).ConfigureAwait(false);
            monitor ??= Task.Run(MonitorAsync);
            return Publish(ready);
        }
        catch (Exception ex) when (ex is not OperationCanceledException and not ObjectDisposedException)
        {
            return Publish(BrowserSkillRuntimeStatus.Unavailable(ex.Message));
        }
        finally
        {
            gate.Release();
        }
    }

    public async Task<BrowserSkillRuntimeStatus> RefreshStatusAsync(CancellationToken cancellationToken = default)
    {
        BrowserSkillRuntimeStatus current = await QueryStatusAsync(cancellationToken).ConfigureAwait(false);
        return Publish(current);
    }

    private async Task StartOwnedDaemonAsync(CancellationToken cancellationToken)
    {
        if (ownedDaemon is { HasExited: false }) return;
        var startInfo = CreateStartInfo(DaemonStartArguments());
        var process = new Process { StartInfo = startInfo, EnableRaisingEvents = true };
        process.OutputDataReceived += (_, e) => { if (!string.IsNullOrWhiteSpace(e.Data)) Trace.WriteLine("[Open Clicky BrowserSkill] " + e.Data); };
        process.ErrorDataReceived += (_, e) => { if (!string.IsNullOrWhiteSpace(e.Data)) Trace.WriteLine("[Open Clicky BrowserSkill] " + e.Data); };
        if (!process.Start()) throw new InvalidOperationException("BrowserSkill daemon process did not start.");
        process.BeginOutputReadLine();
        process.BeginErrorReadLine();
        ownedDaemon?.Dispose();
        ownedDaemon = process;

        await Task.Delay(250, cancellationToken).ConfigureAwait(false);
        if (process.HasExited)
            throw new InvalidOperationException($"BrowserSkill daemon exited during startup (code {process.ExitCode}).");
    }

    private async Task<BrowserSkillRuntimeStatus> WaitForDaemonAsync(CancellationToken cancellationToken)
    {
        Exception? lastError = null;
        for (int attempt = 0; attempt < 40; attempt++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (ownedDaemon is { HasExited: true } exited)
                throw new InvalidOperationException($"BrowserSkill daemon exited during startup (code {exited.ExitCode}).");
            BrowserSkillRuntimeStatus snapshot = await QueryStatusAsync(cancellationToken).ConfigureAwait(false);
            if (snapshot.DaemonRunning && snapshot.DaemonProcessId == ownedDaemon?.Id) return snapshot;
            if (snapshot.Error != null) lastError = new InvalidOperationException(snapshot.Error);
            await Task.Delay(250, cancellationToken).ConfigureAwait(false);
        }
        throw new TimeoutException("BrowserSkill daemon did not become ready." + (lastError == null ? "" : " " + lastError.Message));
    }

    private async Task WaitForDaemonToStopAsync(CancellationToken cancellationToken)
    {
        for (int attempt = 0; attempt < 20; attempt++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            BrowserSkillRuntimeStatus snapshot = await QueryStatusAsync(cancellationToken).ConfigureAwait(false);
            if (!snapshot.DaemonRunning) return;
            await Task.Delay(250, cancellationToken).ConfigureAwait(false);
        }
        throw new TimeoutException("The previous BrowserSkill daemon did not stop before its replacement was started.");
    }

    private async Task MonitorAsync()
    {
        while (!lifetime.IsCancellationRequested)
        {
            try { await Task.Delay(TimeSpan.FromSeconds(4), lifetime.Token).ConfigureAwait(false); }
            catch (OperationCanceledException) { break; }
            try
            {
                await gate.WaitAsync(lifetime.Token).ConfigureAwait(false);
                try
                {
                    if (disposed) break;
                    BrowserSkillRuntimeStatus observed = await QueryStatusAsync(lifetime.Token).ConfigureAwait(false);
                    if (observed.DaemonRunning)
                    {
                        if (ownedDaemon is { HasExited: true } exited)
                        {
                            exited.Dispose();
                            ownedDaemon = null;
                        }
                        Publish(observed);
                    }
                    else if (ShouldAttemptDaemonRecovery(observed, ownedDaemon is { HasExited: false }))
                    {
                        if (ownedDaemon is { } stale)
                        {
                            stale.Dispose();
                            ownedDaemon = null;
                        }

                        // The daemon may have been started outside this process and
                        // adopted during StartAsync. Recover it even without an owned
                        // Process handle, and retry on every monitor cycle if startup fails.
                        try
                        {
                            await StartOwnedDaemonAsync(lifetime.Token).ConfigureAwait(false);
                            Publish(await WaitForDaemonAsync(lifetime.Token).ConfigureAwait(false));
                        }
                        catch
                        {
                            await RetireOwnedDaemonUnderGateAsync().ConfigureAwait(false);
                            throw;
                        }
                    }
                    else
                    {
                        Publish(observed);
                    }
                }
                finally { gate.Release(); }
            }
            catch (OperationCanceledException) { break; }
            catch (Exception ex)
            {
                Publish(BrowserSkillRuntimeStatus.Unavailable(ex.Message));
                try { await Task.Delay(TimeSpan.FromSeconds(8), lifetime.Token).ConfigureAwait(false); }
                catch (OperationCanceledException) { break; }
            }
        }
    }

    internal static bool ShouldAttemptDaemonRecovery(BrowserSkillRuntimeStatus observed, bool ownedProcessAlive) =>
        !observed.DaemonRunning && !ownedProcessAlive;

    internal static string[] DaemonStartArguments() =>
        ["daemon", "start", "--foreground", "--session-idle", "24h", "--daemon-idle", "24h"];

    private async Task RetireOwnedDaemonUnderGateAsync()
    {
        if (ownedDaemon is { } process)
        {
            if (!process.HasExited)
            {
                try { process.Kill(entireProcessTree: true); } catch { }
                try { await process.WaitForExitAsync(lifetime.Token).ConfigureAwait(false); } catch { }
            }
            process.Dispose();
            ownedDaemon = null;
        }
    }

    private async Task<BrowserSkillRuntimeStatus> QueryStatusAsync(CancellationToken cancellationToken)
    {
        if (!File.Exists(executablePath))
            return BrowserSkillRuntimeStatus.Unavailable("The bundled BrowserSkill CLI is missing.");
        try
        {
            ProcessResult result = await RunCliAsync(new[] { "status", "--json" }, StatusTimeout, cancellationToken).ConfigureAwait(false);
            if (result.ExitCode != 0)
                return BrowserSkillRuntimeStatus.Unavailable(CompactError(result.StandardError, result.StandardOutput, "BrowserSkill daemon is not running."));
            return ParseStatus(result.StandardOutput);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            return BrowserSkillRuntimeStatus.Unavailable(ex.Message);
        }
    }

    internal static BrowserSkillRuntimeStatus ParseStatus(string json)
    {
        using JsonDocument document = JsonDocument.Parse(json);
        JsonElement root = document.RootElement;
        if (root.ValueKind != JsonValueKind.Object
            || !root.TryGetProperty("pid", out JsonElement pidValue)
            || pidValue.ValueKind != JsonValueKind.Number
            || !pidValue.TryGetInt32(out int pid)
            || pid <= 0)
        {
            return BrowserSkillRuntimeStatus.Unavailable("BrowserSkill returned an invalid daemon status.");
        }

        List<string> browsers = new();
        List<BrowserSkillProfile> profiles = new();
        if (root.TryGetProperty("browsers", out JsonElement browserArray) && browserArray.ValueKind == JsonValueKind.Array)
        {
            foreach (JsonElement browser in browserArray.EnumerateArray())
            {
                if (browser.ValueKind != JsonValueKind.Object) continue;

                string name = ReadString(browser, "browser_name") ?? "Browser";
                string browserVersion = ReadString(browser, "browser_version") ?? "";
                string extensionVersion = ReadString(browser, "extension_version") ?? "";
                bool unresponsive = browser.TryGetProperty("unresponsive", out JsonElement state) && state.ValueKind == JsonValueKind.True;
                browsers.Add(string.Join(" ", new[] { name, browserVersion, extensionVersion.Length == 0 ? "" : "extension " + extensionVersion, unresponsive ? "(not responding)" : "" }.Where(part => !string.IsNullOrWhiteSpace(part))));

                string? instanceId = ReadString(browser, "instance_id");
                if (!string.IsNullOrWhiteSpace(instanceId))
                {
                    profiles.Add(new BrowserSkillProfile(instanceId, name, browserVersion, extensionVersion,
                        ReadString(browser, "label") ?? "", unresponsive));
                }
            }
        }

        return new BrowserSkillRuntimeStatus(true, pid, ReadString(root, "daemon_version"), browsers.AsReadOnly(), null)
        {
            Profiles = profiles.AsReadOnly()
        };

        static string? ReadString(JsonElement element, string property) =>
            element.TryGetProperty(property, out JsonElement value) && value.ValueKind == JsonValueKind.String
                ? value.GetString()
                : null;
    }

    private async Task<ProcessResult> RunCliAsync(IReadOnlyList<string> arguments, TimeSpan timeout, CancellationToken cancellationToken)
    {
        var process = new Process { StartInfo = CreateStartInfo(arguments.ToArray()), EnableRaisingEvents = true };
        if (!process.Start()) throw new InvalidOperationException("BrowserSkill CLI process did not start.");
        using CancellationTokenSource timeoutSource = new(timeout);
        using CancellationTokenSource linked = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, timeoutSource.Token);
        Task<string> stdout = process.StandardOutput.ReadToEndAsync(linked.Token);
        Task<string> stderr = process.StandardError.ReadToEndAsync(linked.Token);
        try
        {
            await process.WaitForExitAsync(linked.Token).ConfigureAwait(false);
            return new ProcessResult(process.ExitCode, await stdout.ConfigureAwait(false), await stderr.ConfigureAwait(false));
        }
        catch (OperationCanceledException)
        {
            if (!process.HasExited) process.Kill(entireProcessTree: true);
            if (timeoutSource.IsCancellationRequested && !cancellationToken.IsCancellationRequested)
                return new ProcessResult(-1, "", "BrowserSkill status check timed out.");
            throw;
        }
        finally { process.Dispose(); }
    }

    private ProcessStartInfo CreateStartInfo(params string[] arguments)
    {
        ProcessStartInfo info = new(executablePath)
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true
        };
        foreach (string argument in arguments) info.ArgumentList.Add(argument);
        info.Environment["BSK_HOME"] = homeDirectory;
        info.Environment["BSK_AUTO_START"] = "0";
        info.Environment["BSK_BROWSER_WAIT_MS"] = "0";
        info.Environment.Remove("BSK_DAEMONIZED");
        info.Environment.Remove("BSK_DAEMON_REPLACES_PID");
        return info;
    }

    private BrowserSkillRuntimeStatus Publish(BrowserSkillRuntimeStatus next)
    {
        Volatile.Write(ref status, next);
        try { StatusChanged?.Invoke(this, next); }
        catch (Exception ex) { Trace.WriteLine("[Open Clicky BrowserSkill status] " + ex.Message); }
        return next;
    }

    private static string CompactError(string standardError, string standardOutput, string fallback)
    {
        string text = (standardError + " " + standardOutput).Trim();
        if (text.Length == 0) return fallback;
        text = string.Join(" ", text.Split(new[] { '\r', '\n', '\t' }, StringSplitOptions.RemoveEmptyEntries));
        return text.Length > 300 ? text[..300] : text;
    }

    public async ValueTask DisposeAsync()
    {
        await gate.WaitAsync().ConfigureAwait(false);
        try
        {
            if (disposed) return;
            disposed = true;
            lifetime.Cancel();
        }
        finally { gate.Release(); }

        if (monitor != null)
        {
            try { await monitor.ConfigureAwait(false); }
            catch { }
        }

        await gate.WaitAsync().ConfigureAwait(false);
        try
        {
            Process? process = ownedDaemon;
            ownedDaemon = null;
            if (process != null)
            {
                if (!process.HasExited)
                {
                    try
                    {
                        await RunCliAsync(new[] { "daemon", "stop" }, TimeSpan.FromSeconds(4), CancellationToken.None).ConfigureAwait(false);
                        using CancellationTokenSource wait = new(TimeSpan.FromSeconds(3));
                        try { await process.WaitForExitAsync(wait.Token).ConfigureAwait(false); } catch (OperationCanceledException) { }
                    }
                    catch { }
                    if (!process.HasExited)
                    {
                        try { process.Kill(entireProcessTree: true); } catch { }
                        try { await process.WaitForExitAsync().ConfigureAwait(false); } catch { }
                    }
                }
                process.Dispose();
            }
        }
        finally
        {
            gate.Release();
            lifetime.Dispose();
            gate.Dispose();
        }
    }

    private sealed record ProcessResult(int ExitCode, string StandardOutput, string StandardError);
}
