using System;

namespace HeyClicky.Agents;

/// <summary>Speech-only Groq settings, independent of the selected chat provider.</summary>
public sealed class GroqOrpheusTtsSettings
{
	private GroqOrpheusTtsSettings(string apiKey, string voice)
	{
		ApiKey = apiKey;
		Voice = voice;
	}

	public string ApiKey { get; }

	public string Voice { get; }

	public bool IsReady => !string.IsNullOrWhiteSpace(ApiKey);

	public static GroqOrpheusTtsSettings FromEnvironment()
	{
		string apiKey = Environment.GetEnvironmentVariable("GROQ_API_KEY")?.Trim() ?? string.Empty;
		string voice = Environment.GetEnvironmentVariable("HEYCLICKY_GROQ_TTS_VOICE") ?? "hannah";
		return new GroqOrpheusTtsSettings(apiKey, GroqOrpheusTtsClient.ResolveVoice(voice));
	}
}
