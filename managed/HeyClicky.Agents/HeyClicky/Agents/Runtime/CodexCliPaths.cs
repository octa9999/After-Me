using System;
using System.IO;
using System.Linq;

namespace HeyClicky.Agents.Runtime;

public static class CodexCliPaths
{
	public static string ResolveHome()
	{
		string? configured = Environment.GetEnvironmentVariable("CODEX_HOME")?.Trim();
		if (!string.IsNullOrWhiteSpace(configured))
		{
			return Path.GetFullPath(Environment.ExpandEnvironmentVariables(configured));
		}

		string profile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
		return Path.Combine(profile, ".codex");
	}

	public static string ResolveExecutable()
	{
		string? configured = Environment.GetEnvironmentVariable("OPEN_CLICKY_CODEX_PATH")?.Trim();
		if (!string.IsNullOrWhiteSpace(configured) && File.Exists(configured))
		{
			return Path.GetFullPath(configured);
		}

		string localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
		string installed = Path.Combine(localAppData, "Programs", "OpenAI", "Codex", "bin", "codex.exe");
		if (File.Exists(installed))
		{
			return installed;
		}

		string? path = Environment.GetEnvironmentVariable("PATH");
		if (!string.IsNullOrWhiteSpace(path))
		{
			string? fromPath = path.Split(Path.PathSeparator)
				.Select(directory => Path.Combine(directory.Trim(), OperatingSystem.IsWindows() ? "codex.exe" : "codex"))
				.FirstOrDefault(File.Exists);
			if (fromPath != null)
			{
				return fromPath;
			}
		}

		string bundled = Path.Combine(AppContext.BaseDirectory, "CodexRuntime", "bin", "codex.exe");
		return bundled;
	}
}
