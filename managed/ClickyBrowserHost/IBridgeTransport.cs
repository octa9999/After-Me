using System.Text.Json.Nodes;

namespace HeyClicky.BrowserHost;

public interface IBridgeTransport
{
    Task<JsonObject> PollAsync(string profile, string session, CancellationToken cancellationToken);
    Task ReplyAsync(string profile, string session, string id, JsonObject? result, string? error, CancellationToken cancellationToken);
    Task StopAsync(string profile, string session, CancellationToken cancellationToken);
    Task<bool> OpenIntegrationSettingsAsync(string profile, string session, CancellationToken cancellationToken);
    Task PublishPreviewAsync(string profile, string session, JsonObject preview, CancellationToken cancellationToken);
}
