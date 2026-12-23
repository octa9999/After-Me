#nullable enable
using System;
using System.Threading;
using System.Threading.Tasks;

namespace HeyClicky.Platform.Input;

/// <summary>Process-wide exclusive lease for operations that send physical mouse or keyboard input.</summary>
public static class DesktopInputArbiter
{
    /// <summary>Named kernel object so separate automation processes serialize physical input too.</summary>
    public const string SemaphoreName = @"Local\AfterMe.DesktopInput.v1";

    private static readonly Semaphore Gate = new(1, 1, SemaphoreName);

    public static async ValueTask<DesktopInputLease> AcquireAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Semaphore.WaitOne is synchronous. Keep it off the caller's UI/agent thread while still
        // waiting on cancellation without polling.
        int waitResult = await Task.Run(
            () => WaitHandle.WaitAny(new WaitHandle[] { Gate, cancellationToken.WaitHandle }),
            CancellationToken.None).ConfigureAwait(false);

        if (waitResult == 1) throw new OperationCanceledException(cancellationToken);
        if (cancellationToken.IsCancellationRequested)
        {
            Gate.Release();
            cancellationToken.ThrowIfCancellationRequested();
        }

        return new DesktopInputLease(() => Gate.Release());
    }

    public static DesktopInputLease Acquire()
    {
        Gate.WaitOne();
        return new DesktopInputLease(() => Gate.Release());
    }
}

public sealed class DesktopInputLease : IDisposable, IAsyncDisposable
{
    private Action? release;

    internal DesktopInputLease(Action release) => this.release = release;

    public void Dispose() => Interlocked.Exchange(ref release, null)?.Invoke();

    public ValueTask DisposeAsync()
    {
        Dispose();
        return ValueTask.CompletedTask;
    }
}
