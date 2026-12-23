using System.Collections.Concurrent;
using System.Diagnostics;
using System.Text.Json;

internal static class Program
{
    private const string InputSemaphoreName = @"Local\AfterMe.DesktopInput.v1";
    private static readonly ConcurrentDictionary<string, Semaphore> Leases = new(StringComparer.Ordinal);
    private static readonly SemaphoreSlim WriteGate = new(1, 1);

    private static async Task<int> Main(string[] args)
    {
        if (args.Length != 2 || !string.Equals(args[0], "--upstream", StringComparison.Ordinal)
            || string.IsNullOrWhiteSpace(args[1]))
        {
            Console.Error.WriteLine("Usage: OpenClicky.FlaUI.Proxy.exe --upstream <FlaUI.Mcp.exe>");
            return 2;
        }

        string executable = Path.GetFullPath(args[1]);
        if (!File.Exists(executable))
        {
            Console.Error.WriteLine("FlaUI MCP executable does not exist: " + executable);
            return 3;
        }

        using var cancellation = new CancellationTokenSource();
        Console.CancelKeyPress += (_, eventArgs) =>
        {
            eventArgs.Cancel = true;
            cancellation.Cancel();
        };

        using var process = new Process
        {
            StartInfo = new ProcessStartInfo
            {
                FileName = executable,
                WorkingDirectory = Path.GetDirectoryName(executable)!,
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardInput = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            },
            EnableRaisingEvents = true
        };

        try
        {
            if (!process.Start()) throw new InvalidOperationException("Could not start FlaUI MCP.");
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine("Could not start FlaUI MCP: " + ex.Message);
            return 4;
        }

        Task input = PumpClientInputAsync(process, cancellation.Token);
        Task output = PumpServerOutputAsync(process, cancellation.Token);
        Task errors = PumpServerErrorsAsync(process, cancellation.Token);
        Task exited = process.WaitForExitAsync();
        Task completed = await Task.WhenAny(input, output, exited).ConfigureAwait(false);

        if (completed == output && !cancellation.IsCancellationRequested)
            Console.Error.WriteLine("FlaUI MCP closed its protocol output.");
        else if (completed == exited && !cancellation.IsCancellationRequested)
            Console.Error.WriteLine("FlaUI MCP exited with code " + process.ExitCode + ".");

        cancellation.Cancel();
        try { process.StandardInput.Close(); } catch { }
        if (!process.HasExited)
        {
            try { process.Kill(entireProcessTree: true); } catch { }
        }

        try { await Task.WhenAll(input, output, errors).WaitAsync(TimeSpan.FromSeconds(3)).ConfigureAwait(false); } catch { }
        ReleaseAllLeases();
        return process.HasExited ? process.ExitCode : 1;
    }

    private static async Task PumpClientInputAsync(Process process, CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested)
        {
            string? line = await Console.In.ReadLineAsync(cancellationToken).ConfigureAwait(false);
            if (line is null) break;

            string? id = null;
            bool isToolCall = false;
            try
            {
                using JsonDocument document = JsonDocument.Parse(line);
                JsonElement root = document.RootElement;
                isToolCall = root.TryGetProperty("method", out JsonElement method)
                    && method.ValueKind == JsonValueKind.String
                    && string.Equals(method.GetString(), "tools/call", StringComparison.Ordinal);
                if (isToolCall && root.TryGetProperty("id", out JsonElement requestId)) id = requestId.GetRawText();
            }
            catch (JsonException)
            {
                // Forward malformed/alternate framing unchanged; the upstream owns protocol validation.
            }

            if (isToolCall && id is not null)
            {
                _ = ForwardToolCallAsync(process, id, line, cancellationToken);
                continue;
            }

            await WriteToServerAsync(process, line, cancellationToken).ConfigureAwait(false);
        }
    }

    private static async Task ForwardToolCallAsync(Process process, string id, string line, CancellationToken cancellationToken)
    {
        Semaphore? lease = null;
        try
        {
            lease = await AcquireInputAsync(cancellationToken).ConfigureAwait(false);
            if (!Leases.TryAdd(id, lease))
            {
                lease.Release();
                Console.Error.WriteLine("Duplicate MCP request id while a desktop action is active: " + id);
                return;
            }

            lease = null; // The response pump owns it until the matching JSON-RPC response arrives.
            await WriteToServerAsync(process, line, cancellationToken).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            lease?.Release();
        }
        catch (Exception ex)
        {
            lease?.Release();
            if (Leases.TryRemove(id, out Semaphore? outstanding)) outstanding.Release();
            Console.Error.WriteLine("Could not forward FlaUI tool call: " + ex.Message);
        }
    }

    private static async Task PumpServerOutputAsync(Process process, CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested)
        {
            string? line = await process.StandardOutput.ReadLineAsync(cancellationToken).ConfigureAwait(false);
            if (line is null) return;

            string? id = null;
            try
            {
                using JsonDocument document = JsonDocument.Parse(line);
                if (document.RootElement.TryGetProperty("id", out JsonElement responseId)) id = responseId.GetRawText();
            }
            catch (JsonException) { }

            await Console.Out.WriteLineAsync(line).ConfigureAwait(false);
            await Console.Out.FlushAsync(cancellationToken).ConfigureAwait(false);

            if (id is not null && Leases.TryRemove(id, out Semaphore? lease)) lease.Release();
        }
    }

    private static async Task PumpServerErrorsAsync(Process process, CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested)
        {
            string? line = await process.StandardError.ReadLineAsync(cancellationToken).ConfigureAwait(false);
            if (line is null) return;
            await Console.Error.WriteLineAsync(line).ConfigureAwait(false);
        }
    }

    private static async Task WriteToServerAsync(Process process, string line, CancellationToken cancellationToken)
    {
        await WriteGate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            await process.StandardInput.WriteLineAsync(line.AsMemory(), cancellationToken).ConfigureAwait(false);
            await process.StandardInput.FlushAsync(cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            WriteGate.Release();
        }
    }

    private static async Task<Semaphore> AcquireInputAsync(CancellationToken cancellationToken)
    {
        var semaphore = new Semaphore(1, 1, InputSemaphoreName);
        try
        {
            int result = await Task.Run(
                () => WaitHandle.WaitAny(new WaitHandle[] { semaphore, cancellationToken.WaitHandle }),
                CancellationToken.None).ConfigureAwait(false);
            if (result == 1) throw new OperationCanceledException(cancellationToken);
            if (cancellationToken.IsCancellationRequested)
            {
                semaphore.Release();
                cancellationToken.ThrowIfCancellationRequested();
            }

            return semaphore;
        }
        catch
        {
            semaphore.Dispose();
            throw;
        }
    }

    private static void ReleaseAllLeases()
    {
        foreach ((string id, Semaphore lease) in Leases)
        {
            if (Leases.TryRemove(id, out Semaphore? removed))
            {
                try { removed.Release(); } catch (SemaphoreFullException) { }
                removed.Dispose();
            }
        }
    }
}
