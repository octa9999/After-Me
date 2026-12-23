using System.Text.Json.Nodes;

namespace HeyClicky.BrowserHost;

public static class BrowserHostSession
{
    public static async Task RunAsync(Stream input, Stream output, IBridgeTransport bridge, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(input);
        ArgumentNullException.ThrowIfNull(output);
        ArgumentNullException.ThrowIfNull(bridge);

        var hello = await NativeMessagingCodec.ReadAsync(input, cancellationToken).ConfigureAwait(false);
        if (hello is null) return;
        var isHello = hello["type"] is JsonValue typeValue
            && typeValue.TryGetValue<string>(out var messageType)
            && string.Equals(messageType, "hello", StringComparison.Ordinal);
        var hasSupportedProtocol = hello["protocol"] is JsonValue protocolValue
            && protocolValue.TryGetValue<int>(out var protocol)
            && protocol == 1;
        var profileId = Guid.Empty;
        var hasValidProfile = hello["profileId"] is JsonValue profileValue
            && profileValue.TryGetValue<string>(out var profileText)
            && Guid.TryParse(profileText, out profileId);

        if (!isHello || !hasSupportedProtocol || !hasValidProfile)
        {
            await NativeMessagingCodec.WriteAsync(output, new JsonObject { ["type"] = "error", ["error"] = "Unsupported native messaging handshake." }, cancellationToken).ConfigureAwait(false);
            return;
        }

        var profile = profileId.ToString("D");
        var session = Guid.NewGuid().ToString("D");
        using var pollCancellation = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        Task<JsonObject>? pollTask = bridge.PollAsync(profile, session, pollCancellation.Token);
        Task<JsonObject?> readTask = NativeMessagingCodec.ReadAsync(input, cancellationToken);
        try
        {
            while (!cancellationToken.IsCancellationRequested)
            {
                var finished = await Task.WhenAny((Task)pollTask, readTask).ConfigureAwait(false);
                if (ReferenceEquals(finished, readTask))
                {
                    var message = await readTask.ConfigureAwait(false);
                    if (message is null) break;

                    var type = message["type"]?.GetValue<string>();
                    if (type == "openApp")
                    {
                        var requestId = message["id"] is JsonValue requestIdValue
                            && requestIdValue.TryGetValue<string>(out var parsedRequestId)
                            && !string.IsNullOrWhiteSpace(parsedRequestId)
                            && parsedRequestId.Length <= 128
                                ? parsedRequestId
                                : null;
                        bool opened = false;
                        string? error = null;
                        if (requestId is not null)
                        {
                            try
                            {
                                opened = await bridge.OpenIntegrationSettingsAsync(profile, session, cancellationToken).ConfigureAwait(false);
                                if (!opened) error = "The running HeyClicky app could not open integration settings.";
                            }
                            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) { throw; }
                            catch (Exception ex)
                            {
                                Console.Error.WriteLine($"Browser app-open request failed: {ex.GetType().Name}");
                                error = "The running HeyClicky app could not open integration settings.";
                            }
                        }
                        else error = "Invalid openApp request id.";

                        var result = new JsonObject
                        {
                            ["type"] = "openAppResult",
                            ["id"] = requestId ?? message["id"]?.DeepClone(),
                            ["ok"] = opened
                        };
                        if (error is not null) result["error"] = error;
                        await NativeMessagingCodec.WriteAsync(output, result, cancellationToken).ConfigureAwait(false);
                    }
                    else if (type == "stop")
                    {
                        await bridge.StopAsync(profile, session, cancellationToken).ConfigureAwait(false);
                    }
                    else if (type == "preview" && message["task"] is JsonValue taskValue && taskValue.TryGetValue<string>(out var taskId)
                        && !string.IsNullOrWhiteSpace(taskId) && taskId.Length <= 256
                        && message["data"] is JsonValue dataValue && dataValue.TryGetValue<string>(out var imageData) && imageData.Length <= 750000)
                    {
                        try { await bridge.PublishPreviewAsync(profile, session, message, cancellationToken).ConfigureAwait(false); }
                        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) { throw; }
                        catch (Exception ex) { Console.Error.WriteLine($"Browser preview rejected: {ex.GetType().Name}"); }
                    }
                    else if (type == "result" && message["id"] is JsonValue idValue && idValue.TryGetValue<string>(out var id))
                    {
                        var result = message["result"] as JsonObject;
                        var error = message["error"]?.GetValue<string>();
                        try { await bridge.ReplyAsync(profile, session, id, result, error, cancellationToken).ConfigureAwait(false); }
                        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) { throw; }
                        catch (Exception ex) { Console.Error.WriteLine($"Browser bridge reply failed: {ex.GetType().Name}"); }
                    }
                    readTask = NativeMessagingCodec.ReadAsync(input, cancellationToken);
                    continue;
                }

                try
                {
                    var response = await pollTask.ConfigureAwait(false);
                    var selected = response["selected"]?.GetValue<bool>() ?? false;
                    await NativeMessagingCodec.WriteAsync(output, new JsonObject
                    {
                        ["type"] = "ready",
                        ["selected"] = selected,
                        ["app"] = true
                    }, cancellationToken).ConfigureAwait(false);

                    if (response["command"] is JsonObject command)
                        await NativeMessagingCodec.WriteAsync(output, (JsonObject)command.DeepClone(), cancellationToken).ConfigureAwait(false);
                    else
                        await Task.Delay(TimeSpan.FromMilliseconds(100), pollCancellation.Token).ConfigureAwait(false);
                }
                catch (OperationCanceledException) when (pollCancellation.IsCancellationRequested)
                {
                    break;
                }
                catch (Exception ex)
                {
                    Console.Error.WriteLine($"Browser bridge request failed: {ex.GetType().Name}");
                    await NativeMessagingCodec.WriteAsync(output, new JsonObject
                    {
                        ["type"] = "ready",
                        ["selected"] = false,
                        ["app"] = false
                    }, cancellationToken).ConfigureAwait(false);
                    await Task.Delay(TimeSpan.FromSeconds(1), cancellationToken).ConfigureAwait(false);
                }

                pollTask = bridge.PollAsync(profile, session, pollCancellation.Token);
            }
        }
        finally
        {
            await pollCancellation.CancelAsync().ConfigureAwait(false);
            try { await pollTask.ConfigureAwait(false); } catch { }
        }
    }
}
