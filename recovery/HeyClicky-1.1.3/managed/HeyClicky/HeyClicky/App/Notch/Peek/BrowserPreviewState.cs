using HeyClicky.Agents;

namespace HeyClicky.App.Notch.Peek;

internal sealed record BrowserPreviewFrame(string TaskId, string Path, string? Url, string? Title);

internal sealed class BrowserPreviewState
{
	public BrowserPreviewFrame? Current { get; private set; }

	public bool Apply(AgentTaskEvent taskEvent, bool taskIsActive)
	{
		if (taskEvent.Kind == AgentTaskEventKind.BrowserPreviewChanged)
		{
			if (!taskIsActive || string.IsNullOrWhiteSpace(taskEvent.BrowserPreviewPath))
			{
				if (Current?.TaskId == taskEvent.TaskId)
				{
					Current = null;
					return true;
				}
				return false;
			}

			Current = new BrowserPreviewFrame(
				taskEvent.TaskId,
				taskEvent.BrowserPreviewPath,
				taskEvent.BrowserPreviewUrl,
				taskEvent.BrowserPreviewTitle);
			return true;
		}

		if (Current?.TaskId != taskEvent.TaskId)
		{
			return false;
		}

		if (taskEvent.Kind is AgentTaskEventKind.BrowserPreviewCleared
			or AgentTaskEventKind.Finished
			or AgentTaskEventKind.Failed
			or AgentTaskEventKind.Stopped)
		{
			Current = null;
			return true;
		}

		return false;
	}
}
