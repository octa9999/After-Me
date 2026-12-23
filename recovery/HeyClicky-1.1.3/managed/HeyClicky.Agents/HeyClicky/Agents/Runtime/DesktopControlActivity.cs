using System;

namespace HeyClicky.Agents.Runtime;

public static class DesktopControlActivity
{
	public static bool ShouldPresentSidecar(string? activity)
	{
		if (string.IsNullOrWhiteSpace(activity) || !activity.StartsWith("Using: ", StringComparison.OrdinalIgnoreCase))
			return false;

		string tool = activity["Using: ".Length..].Trim();
		return tool.Equals("computer", StringComparison.OrdinalIgnoreCase)
			|| tool.StartsWith("windows_", StringComparison.OrdinalIgnoreCase)
			|| tool.StartsWith("open_clicky_desktop", StringComparison.OrdinalIgnoreCase);
	}
}
