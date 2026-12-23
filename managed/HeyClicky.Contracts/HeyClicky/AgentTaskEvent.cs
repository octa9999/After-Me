namespace HeyClicky;

public sealed record AgentTaskEvent(string TaskId, AgentTaskEventKind Kind, string? Text = null)
{
	public string? BrowserPreviewPath { get; init; }

	public string? BrowserPreviewUrl { get; init; }

	public string? BrowserPreviewTitle { get; init; }
}
