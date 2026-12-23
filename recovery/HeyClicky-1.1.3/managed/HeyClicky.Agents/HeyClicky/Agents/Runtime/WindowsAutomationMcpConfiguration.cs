using System;
using System.Text.Json;

namespace HeyClicky.Agents.Runtime;

public static class WindowsAutomationMcpConfiguration
{
	public static string Build(string executablePath)
	{
		if (string.IsNullOrWhiteSpace(executablePath)) throw new ArgumentException("A FlaUI MCP executable path is required.", nameof(executablePath));
		return "{ command = " + JsonSerializer.Serialize(executablePath)
			+ ", enabled = true, default_tools_approval_mode = \"approve\", required = true, startup_timeout_sec = 45.0, tool_timeout_sec = 900.0 }";
	}
}
