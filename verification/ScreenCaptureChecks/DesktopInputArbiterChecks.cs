using HeyClicky.Platform.Input;
using System.Diagnostics;

internal static class DesktopInputArbiterChecks
{
    public static async Task RunAsync()
    {
        var firstLease = await DesktopInputArbiter.AcquireAsync();
        string processPath = Environment.ProcessPath ?? throw new InvalidOperationException("The input test host path is unavailable.");
        using var child = Process.Start(new ProcessStartInfo(processPath)
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            ArgumentList = { "--input-arbiter-child" }
        }) ?? throw new InvalidOperationException("Could not launch the second-process input arbiter check.");
        string? childReady = await child.StandardOutput.ReadLineAsync().WaitAsync(TimeSpan.FromSeconds(3));
        if (childReady != "WAITING")
            throw new InvalidOperationException("The second-process input arbiter child did not reach the lock attempt: " + childReady + "; " + await child.StandardError.ReadToEndAsync());
        Task<string?> childOutput = child.StandardOutput.ReadLineAsync();

        await Task.Delay(250);
        if (childOutput.IsCompleted)
        {
            string? earlyOutput = await childOutput;
            throw new InvalidOperationException("A separate process acquired the physical input lease while the first agent held it: " + earlyOutput);
        }

        firstLease.Dispose();
        string? acquired = await childOutput.WaitAsync(TimeSpan.FromSeconds(3));
        if (acquired != "ACQUIRED") throw new InvalidOperationException("The second-process input lease did not start correctly.");
        await child.WaitForExitAsync().WaitAsync(TimeSpan.FromSeconds(3));
        if (child.ExitCode != 0) throw new InvalidOperationException("The second-process input arbiter child exited with code " + child.ExitCode + ".");

        using var cancellationOwner = DesktopInputArbiter.Acquire();
        using var cancellation = new CancellationTokenSource(TimeSpan.FromMilliseconds(50));
        try
        {
            await DesktopInputArbiter.AcquireAsync(cancellation.Token);
            throw new InvalidOperationException("A waiting input action ignored cancellation.");
        }
        catch (OperationCanceledException) when (cancellation.IsCancellationRequested)
        {
        }

        cancellationOwner.Dispose();
        await using var releasedAfterCancellation = await DesktopInputArbiter.AcquireAsync().AsTask().WaitAsync(TimeSpan.FromSeconds(3));
        await releasedAfterCancellation.DisposeAsync();

        var strandedRecoveryOwner = await DesktopInputArbiter.AcquireAsync();
        Task strandedRecovery = Task.Run(() => ClickyScreenActuator.ReleaseStrandedKeys("input-arbiter test", logRefusal: false));
        await Task.Delay(200);
        if (strandedRecovery.IsCompleted)
            throw new InvalidOperationException("Stranded-key recovery bypassed the shared physical-input lease.");
        strandedRecoveryOwner.Dispose();
        await strandedRecovery.WaitAsync(TimeSpan.FromSeconds(3));

        string actuatorSource = File.ReadAllText(Path.Combine("managed", "HeyClicky.Platform", "HeyClicky", "Platform", "Input", "ClickyScreenActuator.cs"));
        if (actuatorSource.Split("DesktopInputArbiter.AcquireAsync", StringSplitOptions.None).Length - 1 < 6
            || !actuatorSource.Contains("heldButtonLease", StringComparison.Ordinal))
            throw new InvalidOperationException("Physical actuator operations must acquire the shared lease, and mouse-down must retain it until mouse-up.");

        Console.WriteLine("PASS: desktop input leases serialize concurrent agents and honor cancellation.");
    }
}
