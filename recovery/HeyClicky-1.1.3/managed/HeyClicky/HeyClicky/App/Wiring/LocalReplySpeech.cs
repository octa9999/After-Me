using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using HeyClicky.Agents;
using HeyClicky;
using Windows.Foundation;
using Windows.Media.Core;
using Windows.Media.Playback;
using Windows.Media.SpeechSynthesis;
using Windows.Storage.Streams;

namespace HeyClicky.App.Wiring;

/// <summary>Speaks local-provider replies using the Windows voice installed on this device.</summary>
public sealed class LocalReplySpeech : IDisposable
{
	private readonly SpeechSynthesizer synthesizer = new SpeechSynthesizer();
	private readonly MediaPlayer player = new MediaPlayer
	{
		AudioCategory = MediaPlayerAudioCategory.Speech,
		Volume = Environment.GetEnvironmentVariable("HEYCLICKY_MUTE_AUDIO") == "1" ? 0 : 1
	};
	private readonly SemaphoreSlim speechGate = new SemaphoreSlim(1, 1);
	private readonly GroqOrpheusTtsClient? groqSpeech;
	private readonly string groqVoice = "hannah";
	private bool disposed;

	public LocalReplySpeech()
	{
		GroqOrpheusTtsSettings speech = GroqOrpheusTtsSettings.FromEnvironment();
		if (speech.IsReady)
		{
			groqSpeech = new GroqOrpheusTtsClient(speech.ApiKey);
			groqVoice = speech.Voice;
		}
	}

	public event Action? PlaybackStarted;

	public event Action? GroqOrpheusPlaybackStarted;

	public event Action? GroqOrpheusPlaybackCompleted;

	public async Task SpeakAsync(string text)
	{
		if (disposed)
			return;
		string spoken = Clean(text);
		if (spoken.Length == 0)
			return;
		// Keep spoken answers useful without turning very long agent reports into minutes of audio.
		if (spoken.Length > 1800)
			spoken = spoken[..1800] + ". The full answer is available in the chat.";
		await speechGate.WaitAsync();
		try
		{
			if (disposed) return;
			if (groqSpeech != null)
			{
				try
				{
					IReadOnlyList<byte[]> audioSegments = await groqSpeech.SynthesizeAsync(spoken, groqVoice);
					Log.Info("LocalSpeech", "Groq Orpheus generated WAV audio for the local reply.");
					foreach (byte[] audio in audioSegments)
						await PlayGroqAudioAsync(audio);
					GroqOrpheusPlaybackCompleted?.Invoke();
					return;
				}
				catch (Exception ex)
				{
					Log.Warn("LocalSpeech", "Groq Orpheus speech failed; using Windows speech fallback: " + ex.Message);
				}
			}
			SpeechSynthesisStream stream = await synthesizer.SynthesizeTextToStreamAsync(spoken);
			player.Source = MediaSource.CreateFromStream(stream, stream.ContentType);
			player.Play();
			PlaybackStarted?.Invoke();
		}
		catch (Exception ex)
		{
			Log.Warn("LocalSpeech", "Windows speech synthesis failed: " + ex.Message);
		}
		finally
		{
			speechGate.Release();
		}
	}

	private async Task PlayGroqAudioAsync(byte[] audio)
	{
		using var stream = new InMemoryRandomAccessStream();
		using var writer = new DataWriter(stream);
		writer.WriteBytes(audio);
		await writer.StoreAsync();
		writer.DetachStream();
		stream.Seek(0);
		using MediaSource source = MediaSource.CreateFromStream(stream, "audio/wav");
		var ended = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
		TypedEventHandler<MediaPlayer, object> mediaEnded = (_, _) => ended.TrySetResult(true);
		player.MediaEnded += mediaEnded;
		try
		{
			player.Source = source;
			player.Play();
			GroqOrpheusPlaybackStarted?.Invoke();
			PlaybackStarted?.Invoke();
			await ended.Task.WaitAsync(TimeSpan.FromMinutes(2));
		}
		finally
		{
			player.MediaEnded -= mediaEnded;
			player.Pause();
			player.Source = null;
		}
	}

	private static string Clean(string value)
	{
		if (string.IsNullOrWhiteSpace(value)) return string.Empty;
		string text = Regex.Replace(value, "```[\\s\\S]*?```", "code block omitted", RegexOptions.CultureInvariant);
		text = Regex.Replace(text, "!\\[[^\\]]*\\]\\([^)]*\\)", "image", RegexOptions.CultureInvariant);
		text = Regex.Replace(text, "\\[([^\\]]+)\\]\\([^)]*\\)", "$1", RegexOptions.CultureInvariant);
		text = Regex.Replace(text, "[#*_>`]", "", RegexOptions.CultureInvariant);
		return Regex.Replace(text, "\\s+", " ", RegexOptions.CultureInvariant).Trim();
	}

	public void Dispose()
	{
		if (disposed) return;
		disposed = true;
		player.Pause();
		player.Dispose();
		synthesizer.Dispose();
		groqSpeech?.Dispose();
		speechGate.Dispose();
	}
}
