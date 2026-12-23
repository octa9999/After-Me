using System;
using System.Text.Json;

namespace HeyClicky.Agents.Runtime;

public static class WindowsAutomationMcpConfiguration
{
	public static string Build(string proxyPath, string executablePath)
	{
		if (string.IsNullOrWhiteSpace(executablePath)) throw new ArgumentException("A FlaUI MCP executable path is required.", nameof(executablePath));
		if (string.IsNullOrWhiteSpace(proxyPath)) throw new ArgumentException("A desktop input proxy path is required.", nameof(proxyPath));
		return "{ command = " + JsonSerializer.Serialize(proxyPath)
			+ ", args = [\"--upstream\", " + JsonSerializer.Serialize(executablePath) + "]"
			+ ", enabled = true, default_tools_approval_mode = \"approve\", required = true, startup_timeout_sec = 45.0, tool_timeout_sec = 900.0 }";
	}
}
