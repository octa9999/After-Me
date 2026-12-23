using System;
using System.IO;
using HeyClicky.Agents.Runtime;

namespace HeyClicky.Agents;

public sealed record OpenRouterLocalSettings(bool Enabled, string ApiKey, string BaseUrl, string Model, string? SelectedProvider = null)
{
	public bool IsZai => ProviderId == "zai";

	public bool IsGroq => ProviderId == "groq";

	public bool IsModal => ProviderId == "modal";

	public bool IsCodex => ProviderId == "codex";

	public string ProviderId => SelectedProvider ?? (BaseUrl.Contains("api.z.ai", StringComparison.OrdinalIgnoreCase) ? "zai" : BaseUrl.Contains("api.groq.com", StringComparison.OrdinalIgnoreCase) ? "groq" : "openrouter");

	public string ProviderName => IsCodex ? "Codex with ChatGPT" : IsZai ? "Z.AI" : IsGroq ? "Groq" : IsModal ? "Modal private endpoint" : "OpenRouter";

	public bool IsReady => IsCodex
		? Enabled && File.Exists(CodexCliPaths.ResolveExecutable())
		: Enabled && !string.IsNullOrWhiteSpace(ApiKey)
		&& Uri.TryCreate(BaseUrl, UriKind.Absolute, out Uri? endpoint)
		&& (endpoint.Scheme == Uri.UriSchemeHttps || endpoint.Scheme == Uri.UriSchemeHttp);

	public bool ShouldUseCodexAccountSurface => IsCodex || IsReady;

	public static OpenRouterLocalSettings FromEnvironment()
	{
		// Legacy provider environment variables are intentionally ignored by the
		// Open Clicky app. Inference and authentication go through the user's
		// existing Codex CLI login instead of separate API credentials.
		return CodexDefaults;
	}

	public static OpenRouterLocalSettings CodexDefaults
	{
		get
		{
			string model = Environment.GetEnvironmentVariable("OPEN_CLICKY_CODEX_MODEL")?.Trim()
				?? Environment.GetEnvironmentVariable("CLICKY_LOCAL_CODEX_MODEL")?.Trim()
				?? "gpt-5-codex";
			return new OpenRouterLocalSettings(true, "", "", model, "codex");
		}
	}

	public string ToProviderToml()
	{
		return string.Join("\n", new[]
		{
			$"[model_providers.{ProviderId}]",
			"name = " + TomlString(ProviderName),
			"base_url = " + TomlString(BaseUrl),
			"env_key = \"OPENAI_API_KEY\"",
			"wire_api = \"responses\""
		});
	}

	private static bool IsTrue(string value)
	{
		return value.Equals("1", StringComparison.OrdinalIgnoreCase)
			|| value.Equals("true", StringComparison.OrdinalIgnoreCase)
			|| value.Equals("yes", StringComparison.OrdinalIgnoreCase)
			|| value.Equals("on", StringComparison.OrdinalIgnoreCase);
	}

	private static string TomlString(string value)
	{
		return "\"" + value.Replace("\\", "\\\\", StringComparison.Ordinal).Replace("\"", "\\\"", StringComparison.Ordinal).Replace("\r", "\\r", StringComparison.Ordinal).Replace("\n", "\\n", StringComparison.Ordinal) + "\"";
	}
}
