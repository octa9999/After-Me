using System;

namespace HeyClicky.Agents;

public static class LocalRuntimeEnvironment
{
	private static readonly string[] UserSettings =
	{
		"HEYCLICKY_PROVIDER",
		"HEYCLICKY_OPENROUTER_LOCAL", "OPENROUTER_API_KEY", "HEYCLICKY_OPENROUTER_BASE_URL", "HEYCLICKY_OPENROUTER_MODEL",
		"HEYCLICKY_ZAI_LOCAL", "ZAI_API_KEY", "HEYCLICKY_ZAI_BASE_URL", "HEYCLICKY_ZAI_MODEL",
		"HEYCLICKY_GROQ_LOCAL", "GROQ_API_KEY", "HEYCLICKY_GROQ_BASE_URL", "HEYCLICKY_GROQ_MODEL", "HEYCLICKY_GROQ_TTS_VOICE",
		"HEYCLICKY_MODAL_LOCAL", "HEYCLICKY_MODAL_API_KEY", "HEYCLICKY_MODAL_BASE_URL", "HEYCLICKY_MODAL_MODEL",
		"CLICKY_LOCAL_CODEX_REASONING_EFFORT", "HEYCLICKY_WHISPER_RUNTIME", "HEYCLICKY_AGENT_S_PYTHON"
	};

	public static void ImportUserFallbacks()
	{
		ImportUserFallbacks(
			name => Environment.GetEnvironmentVariable(name, EnvironmentVariableTarget.Process),
			name => Environment.GetEnvironmentVariable(name, EnvironmentVariableTarget.User),
			(name, value) => Environment.SetEnvironmentVariable(name, value, EnvironmentVariableTarget.Process));
	}

	public static void ImportUserFallbacks(Func<string, string?> processValue, Func<string, string?> userValue, Action<string, string?> setProcessValue)
	{
		ArgumentNullException.ThrowIfNull(processValue);
		ArgumentNullException.ThrowIfNull(userValue);
		ArgumentNullException.ThrowIfNull(setProcessValue);

		foreach (string name in UserSettings)
		{
			if (processValue(name) is not null)
			{
				continue;
			}

			string? value = userValue(name);
			if (!string.IsNullOrWhiteSpace(value))
			{
				setProcessValue(name, value);
			}
		}
	}
}
