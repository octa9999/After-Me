using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;

namespace HeyClicky.Agents;

/// <summary>
/// Loopback-only adapter for Groq's Responses API. The bundled Codex runtime
/// sends a few optional fields Groq does not currently implement.
/// </summary>
public sealed class GroqResponsesCompatibilityProxy : IAsyncDisposable
{
	private static readonly string[] UnsupportedFields =
	{
		"previous_response_id", "store", "truncation", "include",
		"safety_identifier", "prompt_cache_key", "prompt"
	};
	private readonly HttpListener listener = new();
	private readonly HttpClient http = new();
	private readonly CancellationTokenSource stop = new();
	private readonly Task acceptLoop;
	private readonly string apiKey;
	private readonly Uri upstream;
	private readonly string upstreamPrefix;
	private readonly string listenPrefix;
	private bool disposed;

	public Uri BaseUrl { get; }

	public GroqResponsesCompatibilityProxy(string upstreamBaseUrl, string apiKey)
	{
		if (string.IsNullOrWhiteSpace(apiKey)) throw new ArgumentException("An API key is required.", nameof(apiKey));
		upstream = new Uri(upstreamBaseUrl.TrimEnd('/') + "/", UriKind.Absolute);
		this.apiKey = apiKey;
		upstreamPrefix = upstream.AbsolutePath.TrimEnd('/');
		if (upstreamPrefix.Length == 0) upstreamPrefix = "";
		var socket = new TcpListener(IPAddress.Loopback, 0);
		socket.Start();
		int port = ((IPEndPoint)socket.LocalEndpoint).Port;
		socket.Stop();
		listenPrefix = $"http://127.0.0.1:{port}/";
		BaseUrl = new Uri(listenPrefix.TrimEnd('/') + upstreamPrefix, UriKind.Absolute);
		listener.Prefixes.Add(listenPrefix);
		listener.Start();
		acceptLoop = Task.Run(AcceptAsync);
	}

	public static string SanitizeRequestBody(string body)
	{
		var json = JsonNode.Parse(body) as JsonObject ?? throw new InvalidDataException("Groq Responses request must be a JSON object.");
		foreach (string field in UnsupportedFields) json.Remove(field);
		json.Remove("client_metadata");
		if (json["reasoning"] is JsonObject reasoning) reasoning.Remove("summary");
		if (json["tools"] is JsonArray tools)
		{
			var supportedTools = new JsonArray(tools
				.Where(tool => tool is JsonObject item && item["type"]?.GetValue<string>() == "function")
				.Select(tool => tool!.DeepClone()).ToArray());
			json["tools"] = supportedTools;
		}
		return json.ToJsonString();
	}

	private async Task AcceptAsync()
	{
		while (!stop.IsCancellationRequested)
		{
			HttpListenerContext context;
			try { context = await listener.GetContextAsync().WaitAsync(stop.Token).ConfigureAwait(false); }
			catch (OperationCanceledException) { break; }
			catch (HttpListenerException) when (stop.IsCancellationRequested) { break; }
			catch (ObjectDisposedException) { break; }
			_ = Task.Run(() => HandleAsync(context));
		}
	}

	private async Task HandleAsync(HttpListenerContext context)
	{
		try
		{
			if (!IsAuthorized(context.Request.Headers["Authorization"]))
			{
				context.Response.StatusCode = (int)HttpStatusCode.Unauthorized;
				context.Response.Close();
				return;
			}
			string path = context.Request.Url?.AbsolutePath ?? "/";
			if (upstreamPrefix.Length > 0 && path.StartsWith(upstreamPrefix, StringComparison.Ordinal)) path = path[upstreamPrefix.Length..];
			var target = new Uri(upstream, path.TrimStart('/') + context.Request.Url?.Query);
			using var request = new HttpRequestMessage(new HttpMethod(context.Request.HttpMethod), target);
			if (context.Request.HasEntityBody)
			{
				using var input = new MemoryStream();
				await context.Request.InputStream.CopyToAsync(input, stop.Token).ConfigureAwait(false);
				byte[] bytes = input.ToArray();
				if (context.Request.ContentType?.Contains("json", StringComparison.OrdinalIgnoreCase) == true)
				{
					string body = Encoding.UTF8.GetString(bytes);
					try
					{
						string sanitized = SanitizeRequestBody(body);
						bytes = Encoding.UTF8.GetBytes(sanitized);
					}
					catch (Exception ex) when (ex is System.Text.Json.JsonException or InvalidDataException) { }
				}
				request.Content = new ByteArrayContent(bytes);
				if (context.Request.ContentType is { } contentType) request.Content.Headers.TryAddWithoutValidation("Content-Type", contentType);
			}
			if (context.Request.Headers["Accept"] is { } accept) request.Headers.TryAddWithoutValidation("Accept", accept);
			request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", apiKey);
			using var response = await http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, stop.Token).ConfigureAwait(false);
			context.Response.StatusCode = (int)response.StatusCode;
			if (response.Content.Headers.ContentType is { } mediaType) context.Response.ContentType = mediaType.ToString();
			if (!response.IsSuccessStatusCode)
			{
				byte[] errorBody = await response.Content.ReadAsByteArrayAsync(stop.Token).ConfigureAwait(false);
				context.Response.ContentLength64 = errorBody.Length;
				await context.Response.OutputStream.WriteAsync(errorBody, stop.Token).ConfigureAwait(false);
				context.Response.Close();
				return;
			}
			foreach (var header in response.Headers)
				if (!header.Key.Equals("Transfer-Encoding", StringComparison.OrdinalIgnoreCase)) context.Response.Headers[header.Key] = string.Join(",", header.Value);
			foreach (var header in response.Content.Headers)
				if (!header.Key.Equals("Content-Type", StringComparison.OrdinalIgnoreCase) && !header.Key.Equals("Content-Length", StringComparison.OrdinalIgnoreCase)) context.Response.Headers[header.Key] = string.Join(",", header.Value);
			await using var responseStream = await response.Content.ReadAsStreamAsync(stop.Token).ConfigureAwait(false);
			await responseStream.CopyToAsync(context.Response.OutputStream, stop.Token).ConfigureAwait(false);
			context.Response.Close();
		}
		catch (OperationCanceledException) { try { context.Response.Abort(); } catch { } }
		catch { try { context.Response.StatusCode = (int)HttpStatusCode.BadGateway; context.Response.Close(); } catch { } }
	}

	private bool IsAuthorized(string? authorization)
	{
		const string prefix = "Bearer ";
		if (authorization is null || !authorization.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)) return false;
		byte[] supplied = Encoding.UTF8.GetBytes(authorization[prefix.Length..]);
		byte[] expected = Encoding.UTF8.GetBytes(apiKey);
		return supplied.Length == expected.Length && CryptographicOperations.FixedTimeEquals(supplied, expected);
	}

	public async ValueTask DisposeAsync()
	{
		if (disposed) return;
		disposed = true;
		stop.Cancel();
		listener.Close();
		try { await acceptLoop.ConfigureAwait(false); } catch { }
		http.Dispose();
		stop.Dispose();
	}
}
