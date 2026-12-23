using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace HeyClicky.Agents;

/// <summary>Client for Groq-hosted Orpheus English speech generation.</summary>
public sealed class GroqOrpheusTtsClient : IDisposable
{
	public const string Model = "canopylabs/orpheus-v1-english";
	public const int MaxInputCharacters = 200;
	private static readonly HashSet<string> Voices = new(StringComparer.OrdinalIgnoreCase)
	{
		"autumn", "diana", "hannah", "austin", "daniel", "troy"
	};
	private readonly HttpClient http;
	private readonly bool ownsHttp;
	private readonly string apiKey;

	public GroqOrpheusTtsClient(HttpClient http, string apiKey)
	{
		this.http = http ?? throw new ArgumentNullException(nameof(http));
		this.apiKey = string.IsNullOrWhiteSpace(apiKey) ? throw new ArgumentException("A Groq API key is required.", nameof(apiKey)) : apiKey;
	}

	public GroqOrpheusTtsClient(string apiKey) : this(new HttpClient(), apiKey) => ownsHttp = true;

	public static string ResolveVoice(string? voice) => !string.IsNullOrWhiteSpace(voice) && Voices.Contains(voice.Trim()) ? voice.Trim().ToLowerInvariant() : "hannah";

	public static IReadOnlyList<string> SplitInput(string text)
	{
		if (string.IsNullOrEmpty(text)) return Array.Empty<string>();
		var chunks = new List<string>();
		int start = 0;
		while (start < text.Length)
		{
			int end = Math.Min(start + MaxInputCharacters, text.Length);
			if (end < text.Length)
			{
				int boundary = -1;
				for (int i = end - 1; i > start + MaxInputCharacters / 2; i--)
				{
					if (char.IsWhiteSpace(text[i]) || text[i] is '.' or '!' or '?' or ';' or ':' or ',')
					{
						boundary = i + 1;
						break;
					}
				}
				if (boundary > start) end = boundary;
			}
			chunks.Add(text[start..end]);
			start = end;
		}
		return chunks;
	}

	public async Task<IReadOnlyList<byte[]>> SynthesizeAsync(string text, string? voice = null, CancellationToken cancellationToken = default)
	{
		IReadOnlyList<string> chunks = SplitInput(text);
		var audio = new List<byte[]>(chunks.Count);
		foreach (string chunk in chunks)
		{
			using var request = new HttpRequestMessage(HttpMethod.Post, "https://api.groq.com/openai/v1/audio/speech");
			request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);
			request.Content = new StringContent(JsonSerializer.Serialize(new
			{
				model = Model,
				input = chunk,
				voice = ResolveVoice(voice),
				response_format = "wav"
			}), Encoding.UTF8, "application/json");
			using HttpResponseMessage response = await http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken).ConfigureAwait(false);
			if (!response.IsSuccessStatusCode)
				throw new HttpRequestException($"Groq Orpheus returned HTTP {(int)response.StatusCode}.");
			byte[] bytes = await response.Content.ReadAsByteArrayAsync(cancellationToken).ConfigureAwait(false);
			if (bytes.Length < 12 || Encoding.ASCII.GetString(bytes, 0, 4) != "RIFF" || Encoding.ASCII.GetString(bytes, 8, 4) != "WAVE")
				throw new InvalidDataException("Groq Orpheus returned an invalid WAV response.");
			audio.Add(bytes);
		}
		return audio;
	}

	public void Dispose()
	{
		if (ownsHttp) http.Dispose();
	}
}
