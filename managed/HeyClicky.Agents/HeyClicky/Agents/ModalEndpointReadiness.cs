using System;
using System.Diagnostics;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Threading;
using System.Threading.Tasks;

namespace HeyClicky.Agents;

public static class ModalEndpointReadiness
{
	// Matches the private Modal deployment's 30-minute STARTUP_TIMEOUT for the B200 model.
	private static readonly TimeSpan StartupTimeout = TimeSpan.FromMinutes(30);
	private static readonly TimeSpan RetryInterval = TimeSpan.FromSeconds(15);
	private static readonly TimeSpan ProbeTimeout = TimeSpan.FromSeconds(10);
	public static TimeSpan DefaultStartupTimeout => StartupTimeout;

	public static async Task WaitUntilReadyAsync(
		OpenRouterLocalSettings settings,
		HttpClient http,
		Action onWaiting,
		CancellationToken cancellationToken,
		TimeSpan? timeout = null,
		TimeSpan? pollInterval = null)
	{
		ArgumentNullException.ThrowIfNull(settings);
		ArgumentNullException.ThrowIfNull(http);
		ArgumentNullException.ThrowIfNull(onWaiting);
		if (!settings.IsModal || !settings.IsReady)
			throw new InvalidOperationException("A ready Modal provider is required to check the private model server.");

		TimeSpan limit = timeout ?? StartupTimeout;
		TimeSpan interval = pollInterval ?? RetryInterval;
		if (limit <= TimeSpan.Zero) throw new ArgumentOutOfRangeException(nameof(timeout));
		if (interval < TimeSpan.Zero) throw new ArgumentOutOfRangeException(nameof(pollInterval));

		Uri readyUri = BuildReadyUri(settings.BaseUrl);
		var stopwatch = Stopwatch.StartNew();
		bool announced = false;
		while (true)
		{
			cancellationToken.ThrowIfCancellationRequested();
			if (stopwatch.Elapsed >= limit)
				throw new TimeoutException("Modal private model server did not become ready before the startup timeout. Check that the deployed endpoint has a ready container and available GPU capacity.");
			// SGLang's /ready route reports whether the inference server can accept
			// requests without generating a token. Avoid using /health here because
			// some SGLang versions generate a token for health checks.
			using var request = new HttpRequestMessage(HttpMethod.Get, readyUri);
			request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", settings.ApiKey);
			TimeSpan remaining = limit - stopwatch.Elapsed;
			using var probeCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
			probeCts.CancelAfter(ProbeTimeout < remaining ? ProbeTimeout : remaining);
			HttpResponseMessage response;
			try
			{
				response = await http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, probeCts.Token).ConfigureAwait(false);
			}
			catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
			{
				if (!announced)
				{
					announced = true;
					onWaiting();
				}
				if (stopwatch.Elapsed >= limit)
					throw new TimeoutException("Modal private model server did not become ready before the startup timeout. Check that the deployed endpoint has a ready container and available GPU capacity.");
				await Task.Delay(interval < limit - stopwatch.Elapsed ? interval : limit - stopwatch.Elapsed, cancellationToken).ConfigureAwait(false);
				continue;
			}
			using (response)
			{
				if (response.IsSuccessStatusCode) return;
				if (response.StatusCode is not (HttpStatusCode.BadGateway or HttpStatusCode.ServiceUnavailable or HttpStatusCode.GatewayTimeout))
					throw new HttpRequestException($"Modal private model readiness check failed with HTTP {(int)response.StatusCode}.", null, response.StatusCode);
				if (!announced)
				{
					announced = true;
					onWaiting();
				}
			}
			if (stopwatch.Elapsed >= limit)
				throw new TimeoutException("Modal private model server did not become ready before the startup timeout. Check that the deployed endpoint has a ready container and available GPU capacity.");

			remaining = limit - stopwatch.Elapsed;
			await Task.Delay(interval < remaining ? interval : remaining, cancellationToken).ConfigureAwait(false);
		}
	}

	private static Uri BuildReadyUri(string baseUrl)
	{
		var builder = new UriBuilder(new Uri(baseUrl.TrimEnd('/') + "/", UriKind.Absolute));
		string path = builder.Path.TrimEnd('/');
		if (path.EndsWith("/v1", StringComparison.OrdinalIgnoreCase))
			path = path[..^3];
		builder.Path = path + "/ready";
		builder.Query = string.Empty;
		builder.Fragment = string.Empty;
		return builder.Uri;
	}
}
