using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace HeyClicky.Agents.Runtime;

/// <summary>
/// Builds per-process overrides that keep Open Clicky's Codex sessions from starting
/// every MCP server declared in the user's personal Codex configuration.
/// </summary>
public static class CodexMcpConfigIsolation
{
	private static readonly Regex McpHeader = new Regex(
		"^[ \\t]*\\[[ \\t]*mcp_servers[ \\t]*\\.[ \\t]*(?:\"((?:[^\"\\\\]|\\\\.)*)\"|'([^']*)'|([A-Za-z0-9_-]+))[ \\t]*(?:\\.|\\])",
		RegexOptions.Multiline | RegexOptions.CultureInvariant);

	public static IReadOnlyList<string> ReadDeclaredServerNames(string codexHome)
	{
		if (string.IsNullOrWhiteSpace(codexHome))
		{
			return Array.Empty<string>();
		}

		string configPath = Path.Combine(codexHome, "config.toml");
		try
		{
			return ParseDeclaredServerNames(File.ReadAllText(configPath));
		}
		catch (FileNotFoundException)
		{
			return Array.Empty<string>();
		}
		catch (DirectoryNotFoundException)
		{
			return Array.Empty<string>();
		}
		catch (UnauthorizedAccessException)
		{
			return Array.Empty<string>();
		}
		catch (IOException)
		{
			return Array.Empty<string>();
		}
	}

	public static IReadOnlyList<string> ParseDeclaredServerNames(string configToml)
	{
		if (string.IsNullOrEmpty(configToml))
		{
			return Array.Empty<string>();
		}

		return McpHeader.Matches(configToml)
			.Cast<Match>()
			.Select(match => match.Groups[1].Success ? UnescapeBasicKey(match.Groups[1].Value) : match.Groups[2].Success ? match.Groups[2].Value : match.Groups[3].Value)
			.Where(name => !string.IsNullOrWhiteSpace(name))
			.Distinct(StringComparer.Ordinal)
			.ToArray();
	}

	public static IReadOnlyDictionary<string, string> DisableServerOverrides(IEnumerable<string> serverNames)
	{
		Dictionary<string, string> overrides = new Dictionary<string, string>(StringComparer.Ordinal);
		foreach (string name in serverNames.Where(name => !string.IsNullOrWhiteSpace(name)).Distinct(StringComparer.Ordinal))
		{
			overrides[$"mcp_servers.{FormatTomlKey(name)}.enabled"] = "false";
		}
		return overrides;
	}

	private static string UnescapeBasicKey(string value)
	{
		return Regex.Replace(value, "\\\\(.)", "$1");
	}

	private static string FormatTomlKey(string value)
	{
		return Regex.IsMatch(value, "^[A-Za-z0-9_-]+$", RegexOptions.CultureInvariant)
			? value
			: JsonSerializer.Serialize(value);
	}
}
