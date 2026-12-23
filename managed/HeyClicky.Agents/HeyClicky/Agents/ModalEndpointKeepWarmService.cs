using System;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

namespace HeyClicky.Agents;

/// <summary>
/// Sends authenticated, read-only readiness pings often enough to keep a
/// scale-to-zero Modal server available while HeyClicky is running.
/// </summary>
public sealed class ModalEndpointKeepWarmService : IAsyncDisposable
{
	public static readonly TimeSpan DefaultPingInterval = TimeSpan.FromMinutes(1);

	private readonly OpenRouterLocalSettings settings;
	private readonly HttpClient http;
	private readonly TimeSpan interval;
	private readonly Action onWaiting;
	private readonly TimeSpan readinessTimeout;
	private readonly TimeSpan pollInterval;
	private readonly CancellationTokenSource shutdown = new();
	private readonly object gate = new();
	private Task? loop;
	private bool disposed;

	public event Action<string>? PingFailed;

	public event Action<DateTimeOffset>? PingSucceeded;

	public ModalEndpointKeepWarmService(
		OpenRouterLocalSettings settings,
		HttpClient http,
		TimeSpan? interval = null,
		Action? onWaiting = null,
		TimeSpan? readinessTimeout = null,
		TimeSpan? pollInterval = null)
	{
		ArgumentNullException.ThrowIfNull(settings);
		ArgumentNullException.ThrowIfNull(http);
		if (!settings.IsModal || !settings.IsReady)
			throw new InvalidOperationException("A ready Modal provider is required to keep its private model endpoint warm.");

		this.interval = interval ?? DefaultPingInterval;
		this.readinessTimeout = readinessTimeout ?? ModalEndpointReadiness.DefaultStartupTimeout;
		this.pollInterval = pollInterval ?? TimeSpan.FromSeconds(15);
		if (this.interval <= TimeSpan.Zero) throw new ArgumentOutOfRangeException(nameof(interval));
		if (this.readinessTimeout <= TimeSpan.Zero) throw new ArgumentOutOfRangeException(nameof(readinessTimeout));
		if (this.pollInterval < TimeSpan.Zero) throw new ArgumentOutOfRangeException(nameof(pollInterval));

		this.settings = settings;
		this.http = http;
		this.onWaiting = onWaiting ?? (() => { });
	}

	public void Start()
	{
		lock (gate)
		{
			ObjectDisposedException.ThrowIf(disposed, this);
			loop ??= RunAsync();
		}
	}

	private async Task RunAsync()
	{
		try
		{
			while (true)
			{
				try
				{
					await ModalEndpointReadiness.WaitUntilReadyAsync(settings, http, onWaiting, shutdown.Token, readinessTimeout, pollInterval).ConfigureAwait(false);
					try { PingSucceeded?.Invoke(DateTimeOffset.UtcNow); }
					catch { }
				}
				catch (OperationCanceledException) when (shutdown.IsCancellationRequested)
				{
					break;
				}
				catch (Exception ex)
				{
					try { PingFailed?.Invoke(ex.Message); }
					catch { }
				}
				await Task.Delay(interval, shutdown.Token).ConfigureAwait(false);
			}
		}
		catch (OperationCanceledException) when (shutdown.IsCancellationRequested)
		{
		}
	}

	public async ValueTask DisposeAsync()
	{
		Task? activeLoop;
		lock (gate)
		{
			if (disposed) return;
			disposed = true;
			shutdown.Cancel();
			activeLoop = loop;
		}
		if (activeLoop is not null)
		{
			try { await activeLoop.ConfigureAwait(false); }
			catch (OperationCanceledException) { }
		}
		shutdown.Dispose();
	}
}
