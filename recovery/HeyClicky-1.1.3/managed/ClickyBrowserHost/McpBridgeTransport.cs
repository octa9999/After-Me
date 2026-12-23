using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace HeyClicky.BrowserHost;

public sealed class McpBridgeTransport : IBridgeTransport, IDisposable
{
    private sealed record Connection(Uri Endpoint, string Token)
    {
        public string Identity => $"{Endpoint.Port}:{Token}";
    }

    private readonly string connectionFilePath;
    private readonly HttpClient http;
    private readonly SemaphoreSlim initializeGate = new(1, 1);
    private string? initializedConnection;
    private long requestId;
    private bool disposed;

    public McpBridgeTransport(string connectionFilePath, HttpMessageHandler? handler = null)
    {
        this.connectionFilePath = Path.GetFullPath(connectionFilePath);
        http = new HttpClient(handler ?? new SocketsHttpHandler { AllowAutoRedirect = false }, disposeHandler: handler is null)
        {
            Timeout = TimeSpan.FromSeconds(35)
        };
    }

    public static string DefaultConnectionFilePath()
    {
        var dataRoot = Environment.GetEnvironmentVariable("HEYCLICKY_DATA_DIR");
        if (string.IsNullOrWhiteSpace(dataRoot))
            dataRoot = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "HeyClicky");
        return Path.Combine(Path.GetFullPath(dataRoot.Trim()), "BrowserBridge", "connection.json");
    }

    public async Task<JsonObject> PollAsync(string profile, string session, CancellationToken cancellationToken)
    {
        var connection = await ReadConnectionAsync(cancellationToken).ConfigureAwait(false);
        await EnsureInitializedAsync(connection, cancellationToken).ConfigureAwait(false);
        return await CallToolAsync(connection, "browser_poll", new JsonObject
        {
            ["profile"] = profile,
            ["session"] = session
        }, cancellationToken).ConfigureAwait(false);
    }

    public async Task ReplyAsync(string profile, string session, string id, JsonObject? result, string? error, CancellationToken cancellationToken)
    {
        var connection = await ReadConnectionAsync(cancellationToken).ConfigureAwait(false);
        await EnsureInitializedAsync(connection, cancellationToken).ConfigureAwait(false);
        var arguments = new JsonObject
        {
            ["profile"] = profile,
            ["session"] = session,
            ["id"] = id
        };
        if (result is not null) arguments["result"] = result.DeepClone();
        if (error is not null) arguments["error"] = error;
        await CallToolAsync(connection, "browser_reply", arguments, cancellationToken).ConfigureAwait(false);
    }

    public async Task StopAsync(string profile, string session, CancellationToken cancellationToken)
    {
        var connection = await ReadConnectionAsync(cancellationToken).ConfigureAwait(false);
        await EnsureInitializedAsync(connection, cancellationToken).ConfigureAwait(false);
        await CallToolAsync(connection, "browser_reply", new JsonObject
        {
            ["profile"] = profile,
            ["session"] = session,
            ["type"] = "stop"
        }, cancellationToken).ConfigureAwait(false);
    }

    public async Task<bool> OpenIntegrationSettingsAsync(string profile, string session, CancellationToken cancellationToken)
    {
        var connection = await ReadConnectionAsync(cancellationToken).ConfigureAwait(false);
        await EnsureInitializedAsync(connection, cancellationToken).ConfigureAwait(false);
        var result = await CallToolAsync(connection, "browser_open_integration_settings", new JsonObject
        {
            ["profile"] = profile,
            ["session"] = session
        }, cancellationToken).ConfigureAwait(false);
        return result["ok"]?.GetValue<bool>() == true;
    }

    public async Task PublishPreviewAsync(string profile, string session, JsonObject preview, CancellationToken cancellationToken)
    {
        var connection = await ReadConnectionAsync(cancellationToken).ConfigureAwait(false);
        await EnsureInitializedAsync(connection, cancellationToken).ConfigureAwait(false);
        var arguments = (JsonObject)preview.DeepClone();
        arguments["profile"] = profile;
        arguments["session"] = session;
        await CallToolAsync(connection, "browser_preview", arguments, cancellationToken).ConfigureAwait(false);
    }

    private async Task EnsureInitializedAsync(Connection connection, CancellationToken cancellationToken)
    {
        if (initializedConnection == connection.Identity) return;
        await initializeGate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            if (initializedConnection == connection.Identity) return;
            await SendRpcAsync(connection, "initialize", new JsonObject
            {
                ["protocolVersion"] = "2025-03-26",
                ["capabilities"] = new JsonObject(),
                ["clientInfo"] = new JsonObject { ["name"] = "clicky-browser-host", ["version"] = "1" }
            }, cancellationToken).ConfigureAwait(false);
            await SendNotificationAsync(connection, "notifications/initialized", new JsonObject(), cancellationToken).ConfigureAwait(false);
            initializedConnection = connection.Identity;
        }
        finally
        {
            initializeGate.Release();
        }
    }

    private async Task<JsonObject> CallToolAsync(Connection connection, string name, JsonObject arguments, CancellationToken cancellationToken)
    {
        var response = await SendRpcAsync(connection, "tools/call", new JsonObject
        {
            ["name"] = name,
            ["arguments"] = arguments
        }, cancellationToken).ConfigureAwait(false);

        if (response["error"] is JsonObject error)
            throw new IOException($"Local browser bridge rejected {name}: {error["message"]?.GetValue<string>() ?? "JSON-RPC error"}.");
        var result = response["result"] as JsonObject
            ?? throw new InvalidDataException("Local browser bridge returned no JSON-RPC result.");
        if (result["isError"]?.GetValue<bool>() == true)
            throw new IOException($"Local browser bridge reported an error for {name}.");
        return result["structuredContent"] is JsonObject structured
            ? (JsonObject)structured.DeepClone()
            : new JsonObject();
    }

    private async Task<JsonObject> SendRpcAsync(Connection connection, string method, JsonObject parameters, CancellationToken cancellationToken)
    {
        var id = Interlocked.Increment(ref requestId);
        var body = new JsonObject
        {
            ["jsonrpc"] = "2.0",
            ["id"] = id,
            ["method"] = method,
            ["params"] = parameters
        };
        return await SendAsync(connection, body, expectResponse: true, cancellationToken).ConfigureAwait(false)
            ?? throw new InvalidDataException("Local browser bridge returned an empty JSON-RPC response.");
    }

    private async Task SendNotificationAsync(Connection connection, string method, JsonObject parameters, CancellationToken cancellationToken)
    {
        _ = await SendAsync(connection, new JsonObject
        {
            ["jsonrpc"] = "2.0",
            ["method"] = method,
            ["params"] = parameters
        }, expectResponse: false, cancellationToken).ConfigureAwait(false);
    }

    private async Task<JsonObject?> SendAsync(Connection connection, JsonObject body, bool expectResponse, CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, connection.Endpoint)
        {
            Content = new StringContent(body.ToJsonString(), System.Text.Encoding.UTF8, "application/json")
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", connection.Token);
        request.Headers.TryAddWithoutValidation("Mcp-Session-Id", connection.Token[..Math.Min(16, connection.Token.Length)]);

        using var response = await http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken).ConfigureAwait(false);
        if (response.StatusCode == HttpStatusCode.Accepted && !expectResponse) return null;
        if (!response.IsSuccessStatusCode)
            throw new IOException($"Local browser bridge returned HTTP {(int)response.StatusCode}.");
        if (!expectResponse) return null;
        var bytes = await response.Content.ReadAsByteArrayAsync(cancellationToken).ConfigureAwait(false);
        return JsonNode.Parse(bytes) as JsonObject ?? throw new InvalidDataException("Local browser bridge response was not a JSON object.");
    }

    private async Task<Connection> ReadConnectionAsync(CancellationToken cancellationToken)
    {
        string content;
        try
        {
            content = await File.ReadAllTextAsync(connectionFilePath, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            throw new IOException("HeyClicky's local browser connection file is unavailable.", ex);
        }

        JsonObject json;
        try { json = JsonNode.Parse(content) as JsonObject ?? throw new JsonException(); }
        catch (JsonException ex) { throw new InvalidDataException("HeyClicky's local browser connection file is invalid.", ex); }

        var port = json["port"]?.GetValue<int>() ?? 0;
        var token = json["token"]?.GetValue<string>();
        if (port is < 1 or > 65535 || string.IsNullOrWhiteSpace(token))
            throw new InvalidDataException("HeyClicky's local browser connection file has an invalid port or token.");

        return new Connection(new Uri($"http://127.0.0.1:{port}/mcp", UriKind.Absolute), token);
    }

    public void Dispose()
    {
        if (disposed) return;
        disposed = true;
        http.Dispose();
        initializeGate.Dispose();
    }
}
