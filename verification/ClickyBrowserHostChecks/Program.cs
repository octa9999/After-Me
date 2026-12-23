using System.Buffers.Binary;
using System.Net;
using System.Net.Http.Headers;
using System.Text.Json.Nodes;
using HeyClicky.BrowserHost;

var passed = 0;
await Check("native message frames use a little-endian byte length", FrameRoundTrip);
await Check("truncated native message frames are rejected", TruncatedFrame);
await Check("oversized native message frames are rejected before allocation", OversizedFrame);
await Check("invalid extension handshakes receive an error response", InvalidHandshake);
await Check("host forwards app commands and returns extension results", CommandRoundTrip);
await Check("host stays connected when a stale result reply is rejected", StaleReply);
await Check("extension stop is forwarded to the app bridge", StopRoundTrip);
await Check("empty bridge polls are throttled instead of busy-looping", EmptyPollsAreThrottled);
await Check("openApp asks the running app to open integration settings and acknowledges success", OpenAppRoundTrip);
await Check("openApp reports unavailable app UI and rejects malformed request ids", OpenAppFailure);
await Check("bridge poll uses the app port, bearer token, and browser_poll MCP method", AuthenticatedPoll);
await Check("invalid bridge connection data is rejected", InvalidBridgeEndpoint);
await Check("host forwards bounded preview frames to the app bridge", PreviewRoundTrip);
Console.WriteLine($"{passed}/13 browser host checks passed.");

async Task Check(string name, Func<Task> test)
{
    await test();
    passed++;
    Console.WriteLine($"PASS {name}");
}

static async Task FrameRoundTrip()
{
    var source = new MemoryStream();
    var message = new JsonObject { ["type"] = "hello", ["protocol"] = 1 };
    await NativeMessagingCodec.WriteAsync(source, message);
    var bytes = source.ToArray();
    var expectedLength = BinaryPrimitives.ReadUInt32LittleEndian(bytes.AsSpan(0, 4));
    Assert(expectedLength == bytes.Length - 4, "header length does not match UTF-8 JSON bytes");
    source.Position = 0;
    var decoded = await NativeMessagingCodec.ReadAsync(source);
    Assert(decoded?["type"]?.GetValue<string>() == "hello", "frame did not decode its JSON object");
}

static async Task TruncatedFrame()
{
    await ExpectThrows<EndOfStreamException>(() => NativeMessagingCodec.ReadAsync(new MemoryStream([8, 0, 0, 0, (byte)'{'])));
}

static async Task OversizedFrame()
{
    var header = new byte[4];
    BinaryPrimitives.WriteUInt32LittleEndian(header, NativeMessagingCodec.MaximumMessageBytes + 1);
    await ExpectThrows<InvalidDataException>(() => NativeMessagingCodec.ReadAsync(new MemoryStream(header)));
}

static async Task InvalidHandshake()
{
    var incoming = new MemoryStream();
    await NativeMessagingCodec.WriteAsync(incoming, new JsonObject { ["type"] = "hello", ["protocol"] = "1", ["profileId"] = "not-a-guid" });
    incoming.Position = 0;
    var outgoing = new MemoryStream();
    var bridge = new FakeBridge();

    await BrowserHostSession.RunAsync(incoming, outgoing, bridge);

    outgoing.Position = 0;
    var response = await NativeMessagingCodec.ReadAsync(outgoing);
    Assert(response?["type"]?.GetValue<string>() == "error", "host did not return the defined handshake error");
    Assert(bridge.Polls == 0, "host polled the app before validating the extension handshake");
}

static async Task CommandRoundTrip()
{
    var profile = Guid.NewGuid().ToString("D");
    var incoming = new MemoryStream();
    await NativeMessagingCodec.WriteAsync(incoming, new JsonObject { ["type"] = "hello", ["protocol"] = 1, ["profileId"] = profile });
    await NativeMessagingCodec.WriteAsync(incoming, new JsonObject { ["type"] = "result", ["id"] = "cmd-1", ["result"] = new JsonObject { ["title"] = "Example" } });
    incoming.Position = 0;
    var outgoing = new MemoryStream();
    var bridge = new FakeBridge
    {
        FirstPoll = new JsonObject
        {
            ["selected"] = true,
            ["command"] = new JsonObject { ["type"] = "command", ["id"] = "cmd-1", ["operation"] = "tabs" }
        }
    };

    await BrowserHostSession.RunAsync(incoming, outgoing, bridge);

    outgoing.Position = 0;
    var ready = await NativeMessagingCodec.ReadAsync(outgoing);
    var command = await NativeMessagingCodec.ReadAsync(outgoing);
    Assert(ready?["type"]?.GetValue<string>() == "ready" && ready["selected"]?.GetValue<bool>() == true, "host did not report the selected profile");
    Assert(command?["type"]?.GetValue<string>() == "command" && command["operation"]?.GetValue<string>() == "tabs", "host did not forward the app command");
    Assert(bridge.Replies == 1 && bridge.LastResult?["title"]?.GetValue<string>() == "Example", "host did not return the extension result");
}

static async Task PreviewRoundTrip()
{
    var profile = Guid.NewGuid().ToString("D");
    var preview = new JsonObject { ["type"] = "preview", ["task"] = "thread/turn", ["owner"] = "thread", ["tabId"] = 7, ["url"] = "https://example.test/", ["title"] = "Fixture", ["data"] = "/9j/4AAQSkZJRg==" };
    var incoming = new MemoryStream();
    await NativeMessagingCodec.WriteAsync(incoming, new JsonObject { ["type"] = "hello", ["protocol"] = 1, ["profileId"] = profile });
    await NativeMessagingCodec.WriteAsync(incoming, preview);
    await NativeMessagingCodec.WriteAsync(incoming, new JsonObject { ["type"] = "preview", ["task"] = "thread/turn", ["data"] = new string('x', 750001) });
    incoming.Position = 0;
    var bridge = new FakeBridge { FirstPoll = new JsonObject { ["selected"] = true } };

    await BrowserHostSession.RunAsync(incoming, new MemoryStream(), bridge);

    Assert(bridge.PreviewCalls == 1 && bridge.LastPreview?["task"]?.GetValue<string>() == "thread/turn", "host did not forward only the bounded task-scoped preview");
    Assert(bridge.LastPreview?["data"]?.GetValue<string>() == "/9j/4AAQSkZJRg==", "host changed the local JPEG payload");
}

static async Task StopRoundTrip()
{
    var profile = Guid.NewGuid().ToString("D");
    var incoming = new MemoryStream();
    await NativeMessagingCodec.WriteAsync(incoming, new JsonObject { ["type"] = "hello", ["protocol"] = 1, ["profileId"] = profile });
    await NativeMessagingCodec.WriteAsync(incoming, new JsonObject { ["type"] = "stop" });
    incoming.Position = 0;
    var outgoing = new MemoryStream();
    var bridge = new FakeBridge { FirstPoll = new JsonObject { ["selected"] = true } };

    await BrowserHostSession.RunAsync(incoming, outgoing, bridge);

    Assert(bridge.Stops == 1, "host did not forward stop to the app bridge");
}

static async Task EmptyPollsAreThrottled()
{
    var profile = Guid.NewGuid().ToString("D");
    var hello = new MemoryStream();
    await NativeMessagingCodec.WriteAsync(hello, new JsonObject { ["type"] = "hello", ["protocol"] = 1, ["profileId"] = profile });
    var incoming = new BlockingAfterBytesStream(hello.ToArray());
    using var cancellation = new CancellationTokenSource(TimeSpan.FromMilliseconds(450));
    var bridge = new FakeBridge { RepeatPollsImmediately = true };

    await BrowserHostSession.RunAsync(incoming, new MemoryStream(), bridge, cancellation.Token);

    Assert(bridge.Polls <= 6, $"empty browser polls were not throttled (observed {bridge.Polls} requests in 450ms)");
}

static async Task OpenAppRoundTrip()
{
    var profile = Guid.NewGuid().ToString("D");
    var incoming = new MemoryStream();
    await NativeMessagingCodec.WriteAsync(incoming, new JsonObject { ["type"] = "hello", ["protocol"] = 1, ["profileId"] = profile });
    await NativeMessagingCodec.WriteAsync(incoming, new JsonObject { ["type"] = "openApp", ["id"] = "open-1" });
    incoming.Position = 0;
    var outgoing = new MemoryStream();
    var bridge = new FakeBridge { OpenAppResult = true, FirstPoll = new JsonObject { ["selected"] = true } };

    await BrowserHostSession.RunAsync(incoming, outgoing, bridge);

    outgoing.Position = 0;
    _ = await NativeMessagingCodec.ReadAsync(outgoing); // ready
    var result = await NativeMessagingCodec.ReadAsync(outgoing);
    Assert(bridge.OpenAppCalls == 1, "host did not ask the running app to open integration settings");
    Assert(result?["type"]?.GetValue<string>() == "openAppResult" && result["id"]?.GetValue<string>() == "open-1" && result["ok"]?.GetValue<bool>() == true, "host did not acknowledge the matching openApp request");
}

static async Task OpenAppFailure()
{
    var profile = Guid.NewGuid().ToString("D");
    var incoming = new MemoryStream();
    await NativeMessagingCodec.WriteAsync(incoming, new JsonObject { ["type"] = "hello", ["protocol"] = 1, ["profileId"] = profile });
    await NativeMessagingCodec.WriteAsync(incoming, new JsonObject { ["type"] = "openApp", ["id"] = new string('x', 129) });
    incoming.Position = 0;
    var outgoing = new MemoryStream();
    var bridge = new FakeBridge { OpenAppResult = false, FirstPoll = new JsonObject { ["selected"] = true } };

    await BrowserHostSession.RunAsync(incoming, outgoing, bridge);

    outgoing.Position = 0;
    _ = await NativeMessagingCodec.ReadAsync(outgoing); // ready
    var result = await NativeMessagingCodec.ReadAsync(outgoing);
    Assert(bridge.OpenAppCalls == 0, "host forwarded a malformed request id to the app");
    Assert(result?["type"]?.GetValue<string>() == "openAppResult" && result["ok"]?.GetValue<bool>() == false && result["error"] is JsonValue, "host did not report a malformed openApp request");
}

static async Task StaleReply()
{
    var profile = Guid.NewGuid().ToString("D");
    var incoming = new MemoryStream();
    await NativeMessagingCodec.WriteAsync(incoming, new JsonObject { ["type"] = "hello", ["protocol"] = 1, ["profileId"] = profile });
    await NativeMessagingCodec.WriteAsync(incoming, new JsonObject { ["type"] = "result", ["id"] = "expired-command", ["result"] = new JsonObject() });
    incoming.Position = 0;
    var outgoing = new MemoryStream();
    var bridge = new FakeBridge
    {
        FailReplies = true,
        FirstPoll = new JsonObject
        {
            ["selected"] = true,
            ["command"] = new JsonObject { ["type"] = "command", ["id"] = "untracked-maintenance-command", ["operation"] = "sweep" }
        }
    };

    await BrowserHostSession.RunAsync(incoming, outgoing, bridge);

    Assert(bridge.Replies == 1, "host did not acknowledge the extension's stale result attempt");
}

static async Task AuthenticatedPoll()
{
    var requests = new List<(Uri? Uri, AuthenticationHeaderValue? Authorization, string? Session, JsonObject Body)>();
    using var handler = new RecordingHandler(async (request, cancellationToken) =>
    {
        var body = JsonNode.Parse(await request.Content!.ReadAsStringAsync(cancellationToken))!.AsObject();
        request.Headers.TryGetValues("Mcp-Session-Id", out var sessionValues);
        requests.Add((request.RequestUri, request.Headers.Authorization, sessionValues?.SingleOrDefault(), body));
        var method = body["method"]?.GetValue<string>();
        if (method == "notifications/initialized") return new HttpResponseMessage(HttpStatusCode.Accepted);
        var response = method == "initialize"
            ? new JsonObject { ["protocolVersion"] = "2025-03-26", ["capabilities"] = new JsonObject(), ["serverInfo"] = new JsonObject { ["name"] = "test", ["version"] = "1" } }
            : new JsonObject { ["structuredContent"] = method == "tools/call" && body["params"]?["name"]?.GetValue<string>() == "browser_open_integration_settings"
                ? new JsonObject { ["ok"] = true }
                : new JsonObject { ["selected"] = true } };
        return new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(new JsonObject { ["jsonrpc"] = "2.0", ["id"] = body["id"]?.DeepClone(), ["result"] = response }.ToJsonString())
        };
    });
    var directory = Path.Combine(Path.GetTempPath(), "clicky-host-check-" + Guid.NewGuid().ToString("N"));
    Directory.CreateDirectory(directory);
    var connectionPath = Path.Combine(directory, "connection.json");
    await File.WriteAllTextAsync(connectionPath, new JsonObject { ["port"] = 45678, ["token"] = "test-bearer-token" }.ToJsonString());
    try
    {
        using var bridge = new McpBridgeTransport(connectionPath, handler);
        var result = await bridge.PollAsync("profile-id", "session-id", CancellationToken.None);
        await bridge.ReplyAsync("profile-id", "session-id", "cmd-9", new JsonObject { ["title"] = "Example" }, null, CancellationToken.None);
        await bridge.StopAsync("profile-id", "session-id", CancellationToken.None);
        var opened = await bridge.OpenIntegrationSettingsAsync("profile-id", "session-id", CancellationToken.None);
        Assert(result["selected"]?.GetValue<bool>() == true, "browser_poll structuredContent was not returned");
        Assert(opened, "integration settings open result was not returned");
        Assert(requests.Count == 6, "expected initialize, initialized notification, poll, result, stop, and open integration settings requests");
        Assert(requests.All(r => r.Uri?.Scheme == "http" && r.Uri.Host == "127.0.0.1" && r.Uri.Port == 45678 && r.Uri.AbsolutePath == "/mcp"), "bridge request left the expected loopback endpoint");
        Assert(requests.All(r => r.Authorization?.Scheme == "Bearer" && r.Authorization.Parameter == "test-bearer-token"), "bridge bearer token was missing");
        Assert(requests.All(r => r.Session == "test-bearer-toke"), "MCP session header did not use the connection token prefix");
        Assert(requests[2].Body["params"]?["name"]?.GetValue<string>() == "browser_poll", "host did not call browser_poll");
        Assert(requests[2].Body["params"]?["arguments"]?["profile"]?.GetValue<string>() == "profile-id", "profile was not forwarded");
        Assert(requests[2].Body["params"]?["arguments"]?["session"]?.GetValue<string>() == "session-id", "session was not forwarded");
        Assert(requests[3].Body["params"]?["name"]?.GetValue<string>() == "browser_reply", "host did not call browser_reply for a result");
        Assert(requests[3].Body["params"]?["arguments"]?["id"]?.GetValue<string>() == "cmd-9", "command id was not forwarded");
        Assert(requests[3].Body["params"]?["arguments"]?["result"]?["title"]?.GetValue<string>() == "Example", "command result was not forwarded");
        Assert(requests[4].Body["params"]?["name"]?.GetValue<string>() == "browser_reply", "host did not call browser_reply for stop");
        Assert(requests[4].Body["params"]?["arguments"]?["type"]?.GetValue<string>() == "stop", "stop message was not forwarded");
        Assert(requests[5].Body["params"]?["name"]?.GetValue<string>() == "browser_open_integration_settings", "host did not request integration settings through the app bridge");
        Assert(requests[5].Body["params"]?["arguments"]?["profile"]?.GetValue<string>() == "profile-id", "open integration settings request omitted profile");
        Assert(requests[5].Body["params"]?["arguments"]?["session"]?.GetValue<string>() == "session-id", "open integration settings request omitted session");
    }
    finally
    {
        Directory.Delete(directory, recursive: true);
    }
}

static async Task InvalidBridgeEndpoint()
{
    var directory = Path.Combine(Path.GetTempPath(), "clicky-host-check-" + Guid.NewGuid().ToString("N"));
    Directory.CreateDirectory(directory);
    var connectionPath = Path.Combine(directory, "connection.json");
    await File.WriteAllTextAsync(connectionPath, "{\"port\":0,\"token\":\"x\"}");
    try
    {
        using var bridge = new McpBridgeTransport(connectionPath, new RecordingHandler((_, _) => throw new InvalidOperationException("invalid endpoint made an HTTP request")));
        await ExpectThrows<InvalidDataException>(() => bridge.PollAsync("profile-id", "session-id", CancellationToken.None));
    }
    finally
    {
        Directory.Delete(directory, recursive: true);
    }
}

static async Task ExpectThrows<TException>(Func<Task> action) where TException : Exception
{
    try { await action(); }
    catch (TException) { return; }
    throw new InvalidOperationException($"expected {typeof(TException).Name}");
}

static void Assert(bool condition, string message)
{
    if (!condition) throw new InvalidOperationException(message);
}

sealed class FakeBridge : IBridgeTransport
{
    public JsonObject FirstPoll { get; init; } = new();
    public int Polls { get; private set; }
    public int Replies { get; private set; }
    public int Stops { get; private set; }
    public bool FailReplies { get; init; }
    public bool RepeatPollsImmediately { get; init; }
    public JsonObject? LastResult { get; private set; }
    public bool OpenAppResult { get; init; }
    public int OpenAppCalls { get; private set; }
    public int PreviewCalls { get; private set; }
    public JsonObject? LastPreview { get; private set; }

    public Task<JsonObject> PollAsync(string profile, string session, CancellationToken cancellationToken)
    {
        Polls++;
        if (Polls == 1) return Task.FromResult((JsonObject)FirstPoll.DeepClone());
        if (RepeatPollsImmediately) return Task.FromResult(new JsonObject { ["selected"] = true });
        return Task.Delay(Timeout.Infinite, cancellationToken).ContinueWith<JsonObject>(_ => new JsonObject(), TaskScheduler.Default);
    }

    public Task ReplyAsync(string profile, string session, string id, JsonObject? result, string? error, CancellationToken cancellationToken)
    {
        Replies++;
        LastResult = result;
        if (FailReplies) throw new IOException("simulated stale reply");
        return Task.CompletedTask;
    }

    public Task StopAsync(string profile, string session, CancellationToken cancellationToken)
    {
        Stops++;
        return Task.CompletedTask;
    }

    public Task<bool> OpenIntegrationSettingsAsync(string profile, string session, CancellationToken cancellationToken)
    {
        OpenAppCalls++;
        return Task.FromResult(OpenAppResult);
    }

    public Task PublishPreviewAsync(string profile, string session, JsonObject preview, CancellationToken cancellationToken)
    {
        PreviewCalls++;
        LastPreview = (JsonObject)preview.DeepClone();
        return Task.CompletedTask;
    }
}

sealed class BlockingAfterBytesStream(byte[] initial) : Stream
{
    private readonly MemoryStream source = new(initial, writable: false);
    public override bool CanRead => true;
    public override bool CanSeek => false;
    public override bool CanWrite => false;
    public override long Length => throw new NotSupportedException();
    public override long Position { get => throw new NotSupportedException(); set => throw new NotSupportedException(); }
    public override void Flush() => throw new NotSupportedException();
    public override int Read(byte[] buffer, int offset, int count) => source.Read(buffer, offset, count);
    public override ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
    {
        var read = source.Read(buffer.Span);
        return read > 0 ? ValueTask.FromResult(read) : WaitForInputAsync(cancellationToken);
    }
    private static async ValueTask<int> WaitForInputAsync(CancellationToken cancellationToken)
    {
        await Task.Delay(Timeout.Infinite, cancellationToken);
        return 0;
    }
    public override Task<int> ReadAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken) =>
        ReadAsync(buffer.AsMemory(offset, count), cancellationToken).AsTask();
    public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
    public override void SetLength(long value) => throw new NotSupportedException();
    public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
}

sealed class RecordingHandler(Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> callback) : HttpMessageHandler
{
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) => callback(request, cancellationToken);
}
