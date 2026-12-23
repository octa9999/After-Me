using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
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
/// Retries transient Modal no-upstream responses before the Codex client sees
/// them. Only the Responses inference route is sent through this relay.
/// </summary>
public sealed class ModalResponsesRetryProxy : IAsyncDisposable
{
	public sealed record McpToolMapping(string Namespace, string ToolName);

	private static readonly TimeSpan[] DefaultRetryDelays = CreateDefaultRetryDelays();

	private readonly HttpListener listener = new();
	// Every upstream attempt is bounded. A dead Modal route must not hold a task
	// open indefinitely while the retry policy waits for capacity to recover.
	private readonly HttpClient http = new() { Timeout = Timeout.InfiniteTimeSpan };
	private readonly CancellationTokenSource stop = new();
	private readonly Task acceptLoop;
	private readonly string apiKey;
	private readonly Uri upstream;
	private readonly TimeSpan[] retryDelays;
	private readonly TimeSpan upstreamAttemptTimeout;
	private readonly TimeSpan overallRetryTimeout;
	private readonly ConcurrentDictionary<string, McpToolMapping> knownMcpToolMappings = new(StringComparer.Ordinal);
	private bool disposed;
	public int MaxRetryCount => retryDelays.Length;
	public static int DefaultRetryCount => DefaultRetryDelays.Length;

	public Uri BaseUrl { get; }

	/// <summary>Exposes payload shape only; callers never receive image or prompt contents.</summary>
	public event Action<string>? RequestObserved;

	/// <summary>Reports a scheduled retry without exposing request or response payloads.</summary>
	public event Action<int, int>? RetryScheduled;

	public ModalResponsesRetryProxy(string upstreamBaseUrl, string apiKey, TimeSpan[]? retryDelays = null, TimeSpan? upstreamAttemptTimeout = null, TimeSpan? overallRetryTimeout = null)
	{
		if (string.IsNullOrWhiteSpace(apiKey)) throw new ArgumentException("An API key is required.", nameof(apiKey));
		upstream = new Uri(upstreamBaseUrl.TrimEnd('/') + "/", UriKind.Absolute);
		this.apiKey = apiKey;
		this.retryDelays = retryDelays is null ? DefaultRetryDelays : (TimeSpan[])retryDelays.Clone();
		if (Array.Exists(this.retryDelays, delay => delay < TimeSpan.Zero)) throw new ArgumentOutOfRangeException(nameof(retryDelays));
		this.upstreamAttemptTimeout = upstreamAttemptTimeout ?? TimeSpan.FromSeconds(60);
		this.overallRetryTimeout = overallRetryTimeout ?? ModalEndpointReadiness.DefaultStartupTimeout;
		if (this.upstreamAttemptTimeout <= TimeSpan.Zero) throw new ArgumentOutOfRangeException(nameof(upstreamAttemptTimeout));
		if (this.overallRetryTimeout <= TimeSpan.Zero) throw new ArgumentOutOfRangeException(nameof(overallRetryTimeout));
		var socket = new TcpListener(IPAddress.Loopback, 0);
		socket.Start();
		int port = ((IPEndPoint)socket.LocalEndpoint).Port;
		socket.Stop();
		string prefix = $"http://127.0.0.1:{port}/";
		BaseUrl = new Uri(prefix.TrimEnd('/') + upstream.AbsolutePath.TrimEnd('/'), UriKind.Absolute);
		listener.Prefixes.Add(prefix);
		listener.Start();
		acceptLoop = Task.Run(AcceptAsync);
	}

	public static bool IsTransientUnavailable(HttpStatusCode statusCode) =>
		statusCode is HttpStatusCode.BadGateway or HttpStatusCode.ServiceUnavailable or HttpStatusCode.GatewayTimeout;

	public static string FlattenMcpTools(string body, out IReadOnlyDictionary<string, McpToolMapping> mappings)
	{
		var map = new Dictionary<string, McpToolMapping>(StringComparer.Ordinal);
		JsonObject root = JsonNode.Parse(body) as JsonObject ?? throw new InvalidDataException("Modal Responses request must be a JSON object.");
		if (root["tools"] is JsonArray tools)
		{
			var flattened = new JsonArray();
			foreach (JsonNode? node in tools)
			{
				if (node is JsonObject tool && (string?)tool["type"] == "namespace" && tool["tools"] is JsonArray nestedTools)
				{
					string? server = tool["name"]?.GetValue<string>();
					if (string.IsNullOrWhiteSpace(server)) continue;
					foreach (JsonNode? nestedNode in nestedTools)
					{
						if (nestedNode is not JsonObject nested || (string?)nested["type"] != "function" || nested["name"] is not JsonValue nameValue || !nameValue.TryGetValue<string>(out string? toolName)) continue;
						string wireName = "mcp__" + server + "__" + toolName;
						map[wireName] = new McpToolMapping(server, toolName);
						var function = new JsonObject { ["type"] = "function", ["name"] = wireName };
						foreach (var property in nested)
							if (property.Key is not ("type" or "name")) function[property.Key] = property.Value?.DeepClone();
						flattened.Add(function);
					}
					continue;
				}
				flattened.Add(node?.DeepClone());
			}
			root["tools"] = flattened;
		}
		RewriteToolChoice(root, map);
		mappings = map;
		return root.ToJsonString();
	}

	public static string RestoreMcpToolNamespaces(string body, IReadOnlyDictionary<string, McpToolMapping> mappings)
	{
		if (mappings.Count == 0) return body;
		JsonNode? root = JsonNode.Parse(body);
		Restore(root, mappings);
		return root?.ToJsonString() ?? body;
	}

	private static void RewriteToolChoice(JsonObject root, IReadOnlyDictionary<string, McpToolMapping> map)
	{
		if (map.Count == 0 || root["tool_choice"] is not JsonObject choice || (string?)choice["type"] != "namespace") return;
		string? server = choice["name"]?.GetValue<string>();
		string? toolName = choice["tool"]?.GetValue<string>() ?? choice["function"]?.GetValue<string>();
		if (server is null || toolName is null) return;
		string wireName = "mcp__" + server + "__" + toolName;
		if (map.ContainsKey(wireName)) root["tool_choice"] = new JsonObject { ["type"] = "function", ["name"] = wireName };
	}

	private static void Restore(JsonNode? node, IReadOnlyDictionary<string, McpToolMapping> mappings)
	{
		if (node is JsonObject obj)
		{
			if ((string?)obj["type"] == "function_call" && obj["name"] is JsonValue nameValue && nameValue.TryGetValue<string>(out string? wireName))
			{
				McpToolMapping? mapping = mappings.TryGetValue(wireName, out McpToolMapping? exact) ? exact : null;
				if (mapping is null && obj["namespace"] is null)
				{
					McpToolMapping[] matches = mappings.Values.Where(candidate => candidate.ToolName.Equals(wireName, StringComparison.Ordinal)).Distinct().ToArray();
					if (matches.Length == 1) mapping = matches[0];
				}
				if (mapping is not null)
				{
					obj["name"] = mapping.ToolName;
					obj["namespace"] = mapping.Namespace;
					NormalizeMcpArguments(obj);
				}
			}
			foreach (var property in obj.ToArray()) Restore(property.Value, mappings);
		}
		else if (node is JsonArray array)
		{
			foreach (JsonNode? child in array) Restore(child, mappings);
		}
	}

	private static void NormalizeMcpArguments(JsonObject functionCall)
	{
		if (functionCall["arguments"] is not JsonValue argumentValue || !argumentValue.TryGetValue<string>(out string? arguments)) return;
		try
		{
			JsonNode? parsed = JsonNode.Parse(arguments);
			NormalizeNumericTabIds(parsed);
			functionCall["arguments"] = parsed?.ToJsonString() ?? arguments;
		}
		catch (System.Text.Json.JsonException) { }
	}

	private static void NormalizeNumericTabIds(JsonNode? node)
	{
		if (node is JsonObject obj)
		{
			if (obj["tabId"] is JsonValue tabIdValue && tabIdValue.TryGetValue<string>(out string? tabIdText) && int.TryParse(tabIdText, System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out int tabId))
				obj["tabId"] = tabId;
			foreach (var property in obj.ToArray()) NormalizeNumericTabIds(property.Value);
		}
		else if (node is JsonArray array)
		{
			foreach (JsonNode? child in array) NormalizeNumericTabIds(child);
		}
	}

	public static TimeSpan RetryDelay(int failedAttempt)
	{
		if (failedAttempt < 1) throw new ArgumentOutOfRangeException(nameof(failedAttempt));
		return DefaultRetryDelays[Math.Min(failedAttempt - 1, DefaultRetryDelays.Length - 1)];
	}

	private static TimeSpan[] CreateDefaultRetryDelays()
	{
		// Keep retries within the same finite startup window used by readiness.
		// The relay separately bounds each upstream request and the overall window.
		var delays = new System.Collections.Generic.List<TimeSpan>
		{
			TimeSpan.FromSeconds(2), TimeSpan.FromSeconds(4), TimeSpan.FromSeconds(8), TimeSpan.FromSeconds(15),
			TimeSpan.FromSeconds(30), TimeSpan.FromSeconds(45), TimeSpan.FromSeconds(60), TimeSpan.FromSeconds(60)
		};
		TimeSpan elapsed = TimeSpan.Zero;
		foreach (TimeSpan delay in delays) elapsed += delay;
		TimeSpan remaining = ModalEndpointReadiness.DefaultStartupTimeout - elapsed;
		while (remaining > TimeSpan.Zero)
		{
			TimeSpan next = remaining < TimeSpan.FromSeconds(15) ? remaining : TimeSpan.FromSeconds(15);
			delays.Add(next);
			remaining -= next;
		}
		return delays.ToArray();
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
			string basePath = upstream.AbsolutePath.TrimEnd('/');
			if (basePath.Length > 0 && path.StartsWith(basePath, StringComparison.Ordinal)) path = path[basePath.Length..];
			var target = new Uri(upstream, path.TrimStart('/') + context.Request.Url?.Query);
			byte[]? requestBody = null;
			IReadOnlyDictionary<string, McpToolMapping> mcpToolMappings = knownMcpToolMappings.ToDictionary(pair => pair.Key, pair => pair.Value, StringComparer.Ordinal);
			if (context.Request.HasEntityBody)
			{
				using var input = new MemoryStream();
				await context.Request.InputStream.CopyToAsync(input, stop.Token).ConfigureAwait(false);
				requestBody = input.ToArray();
				if (context.Request.ContentType?.Contains("json", StringComparison.OrdinalIgnoreCase) == true)
				{
					try
					{
						string body = Encoding.UTF8.GetString(requestBody);
						try { RequestObserved?.Invoke(SummarizeImageInputs(body)); }
						catch { }
						string flattened = FlattenMcpTools(body, out IReadOnlyDictionary<string, McpToolMapping> currentMappings);
						foreach (var mapping in currentMappings) knownMcpToolMappings[mapping.Key] = mapping.Value;
						mcpToolMappings = knownMcpToolMappings.ToDictionary(pair => pair.Key, pair => pair.Value, StringComparer.Ordinal);
						requestBody = Encoding.UTF8.GetBytes(flattened);
					}
					catch (System.Text.Json.JsonException) { }
				}
			}

			HttpResponseMessage? response = null;
			Exception? lastTransportFailure = null;
			Stopwatch retryTimer = Stopwatch.StartNew();
			for (int attempt = 0; attempt <= MaxRetryCount; attempt++)
			{
				TimeSpan remaining = overallRetryTimeout - retryTimer.Elapsed;
				if (remaining <= TimeSpan.Zero) break;
				using var request = new HttpRequestMessage(new HttpMethod(context.Request.HttpMethod), target);
				if (requestBody is not null)
				{
					request.Content = new ByteArrayContent(requestBody);
					if (context.Request.ContentType is { } contentType) request.Content.Headers.TryAddWithoutValidation("Content-Type", contentType);
				}
				if (context.Request.Headers["Accept"] is { } accept) request.Headers.TryAddWithoutValidation("Accept", accept);
				request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", apiKey);
				using var attemptCts = CancellationTokenSource.CreateLinkedTokenSource(stop.Token);
				attemptCts.CancelAfter(upstreamAttemptTimeout < remaining ? upstreamAttemptTimeout : remaining);
				try
				{
					response = await http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, attemptCts.Token).ConfigureAwait(false);
				}
				catch (OperationCanceledException) when (!stop.IsCancellationRequested)
				{
					lastTransportFailure = new TimeoutException();
				}
				catch (HttpRequestException ex)
				{
					lastTransportFailure = ex;
				}
				if (response is null)
				{
					if (attempt == MaxRetryCount || retryTimer.Elapsed >= overallRetryTimeout) break;
					try { RetryScheduled?.Invoke(attempt + 1, MaxRetryCount); }
					catch { }
					TimeSpan delay = retryDelays[attempt];
					remaining = overallRetryTimeout - retryTimer.Elapsed;
					if (remaining > TimeSpan.Zero)
						await Task.Delay(delay < remaining ? delay : remaining, stop.Token).ConfigureAwait(false);
					continue;
				}
				if (!IsTransientUnavailable(response.StatusCode) || attempt == MaxRetryCount)
					break;
				try { RetryScheduled?.Invoke(attempt + 1, MaxRetryCount); }
				catch { }
				response.Dispose();
				response = null;
				remaining = overallRetryTimeout - retryTimer.Elapsed;
				if (remaining <= TimeSpan.Zero) break;
				TimeSpan retryDelay = retryDelays[attempt];
				await Task.Delay(retryDelay < remaining ? retryDelay : remaining, stop.Token).ConfigureAwait(false);
			}

			if (response is null)
			{
				context.Response.StatusCode = (int)HttpStatusCode.ServiceUnavailable;
				context.Response.ContentType = "application/json";
				string message = lastTransportFailure is null
					? "Modal endpoint did not become available before the inference retry deadline. Check that GET /ready returns HTTP 200, then retry the task."
					: "Modal endpoint could not be reached before the inference retry deadline. Check deployment availability and confirm GET /ready returns HTTP 200, then retry the task.";
				byte[] errorBody = Encoding.UTF8.GetBytes("{\"error\":{\"message\":" + System.Text.Json.JsonSerializer.Serialize(message) + "}}");
				context.Response.ContentLength64 = errorBody.Length;
				await context.Response.OutputStream.WriteAsync(errorBody, stop.Token).ConfigureAwait(false);
				context.Response.Close();
				return;
			}
			using (response)
			{
				context.Response.StatusCode = (int)response.StatusCode;
				foreach (var header in response.Headers)
					if (!header.Key.Equals("Transfer-Encoding", StringComparison.OrdinalIgnoreCase)) context.Response.Headers[header.Key] = string.Join(",", header.Value);
				foreach (var header in response.Content.Headers)
					if (!header.Key.Equals("Transfer-Encoding", StringComparison.OrdinalIgnoreCase) && !header.Key.Equals("Content-Length", StringComparison.OrdinalIgnoreCase)) context.Response.Headers[header.Key] = string.Join(",", header.Value);
				if (mcpToolMappings.Count > 0 && response.Content.Headers.ContentType?.MediaType?.Equals("text/event-stream", StringComparison.OrdinalIgnoreCase) == true)
				{
					await StreamAdaptedResponseAsync(response.Content, context.Response, mcpToolMappings, stop.Token).ConfigureAwait(false);
				}
				else if (mcpToolMappings.Count > 0 && response.Content.Headers.ContentType?.MediaType?.Contains("json", StringComparison.OrdinalIgnoreCase) == true)
				{
					string responseBody = await response.Content.ReadAsStringAsync(stop.Token).ConfigureAwait(false);
					byte[] adapted = Encoding.UTF8.GetBytes(RestoreMcpToolNamespaces(responseBody, mcpToolMappings));
					await context.Response.OutputStream.WriteAsync(adapted, stop.Token).ConfigureAwait(false);
				}
				else
				{
					await using var responseStream = await response.Content.ReadAsStreamAsync(stop.Token).ConfigureAwait(false);
					await responseStream.CopyToAsync(context.Response.OutputStream, stop.Token).ConfigureAwait(false);
				}
				context.Response.Close();
			}
		}
		catch (OperationCanceledException) { try { context.Response.Abort(); } catch { } }
		catch { try { context.Response.StatusCode = (int)HttpStatusCode.BadGateway; context.Response.Close(); } catch { } }
	}

	private static string SummarizeImageInputs(string body)
	{
		JsonNode? root = JsonNode.Parse(body);
		int inputImages = 0;
		int imageBlocks = 0;
		long encodedCharacters = 0;
		Visit(root);
		return $"input_image={inputImages}; mcp_image={imageBlocks}; encoded_image_chars={encodedCharacters}";

		void Visit(JsonNode? node)
		{
			if (node is JsonObject obj)
			{
				string? type = obj["type"] is JsonValue typeValue && typeValue.TryGetValue<string>(out string? typeText) ? typeText : null;
				if (type == "input_image") inputImages++;
				if (type == "image") imageBlocks++;
				foreach (string key in new[] { "image_url", "data" })
					if (obj[key] is JsonValue value && value.TryGetValue<string>(out string? text)) encodedCharacters += text?.Length ?? 0;
				foreach (JsonNode? child in obj.Select(pair => pair.Value)) Visit(child);
			}
			else if (node is JsonArray array)
			{
				foreach (JsonNode? child in array) Visit(child);
			}
		}
	}

	private static async Task StreamAdaptedResponseAsync(HttpContent content, HttpListenerResponse output, IReadOnlyDictionary<string, McpToolMapping> mappings, CancellationToken cancellationToken)
	{
		output.SendChunked = true;
		using var reader = new StreamReader(await content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false), Encoding.UTF8);
		while (await reader.ReadLineAsync(cancellationToken).ConfigureAwait(false) is { } line)
		{
			if (line.StartsWith("data:", StringComparison.Ordinal))
			{
				string data = line[5..].TrimStart();
				if (data != "[DONE]")
				{
					try { line = "data: " + RestoreMcpToolNamespaces(data, mappings); }
					catch (System.Text.Json.JsonException) { }
				}
			}
			byte[] bytes = Encoding.UTF8.GetBytes(line + "\n");
			await output.OutputStream.WriteAsync(bytes, cancellationToken).ConfigureAwait(false);
			if (line.Length == 0) await output.OutputStream.FlushAsync(cancellationToken).ConfigureAwait(false);
		}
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
