using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Text.Json;
using System.Text.RegularExpressions;
using HeyClicky.Core.Voice;

namespace HeyClicky.Core.Dictation;

/// <summary>Offline, multilingual faster-whisper Small transcription using CPU int8.</summary>
public static class FasterWhisperTranscriber
{
    private const int MaxAudioDurationSeconds = 6 * 60;
    private static readonly Regex LanguageCodePattern = new("^[a-z]{2,3}$", RegexOptions.CultureInvariant | RegexOptions.Compiled);
    private static readonly SemaphoreSlim ProcessEnvironmentGate = new(1, 1);

    public static Task<string> TranscribeAsync(ReadOnlyMemory<byte> pcm16Mono, int sampleRate, string language, CancellationToken cancellationToken = default)
        => TranscribeAsync(pcm16Mono, sampleRate, language, FasterWhisperOptions.FromApplicationDirectory(), new WhisperProcessRunner(), cancellationToken);

    public static async Task<string> TranscribeAsync(
        ReadOnlyMemory<byte> pcm16Mono,
        int sampleRate,
        string language,
        FasterWhisperOptions options,
        IWhisperProcessRunner runner,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(runner);
        ValidateAudio(pcm16Mono, sampleRate);
        var languageCode = NormalizeLanguage(language);
        ValidateRuntime(options);
        if (options.Timeout <= TimeSpan.Zero) throw new ArgumentOutOfRangeException(nameof(options), "Transcription timeout must be greater than zero.");

        var tempRoot = options.TemporaryDirectory ?? Path.GetTempPath();
        Directory.CreateDirectory(tempRoot);
        var work = Path.Combine(tempRoot, "heyclicky-faster-whisper-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(work);
        try
        {
            var wavPath = Path.Combine(work, "input.wav");
            await File.WriteAllBytesAsync(wavPath, Pcm16.WavFromPcm16Mono(pcm16Mono.Span, sampleRate), cancellationToken).ConfigureAwait(false);
            var args = new[]
            {
                Path.GetFullPath(options.ScriptPath), "--model", Path.GetFullPath(options.ModelDirectory),
                "--audio", wavPath, "--language", languageCode
            };
            await ProcessEnvironmentGate.WaitAsync(cancellationToken).ConfigureAwait(false);
            var previousPythonIoEncoding = Environment.GetEnvironmentVariable("PYTHONIOENCODING");
            try
            {
                // Python inherits the Windows ANSI code page by default. Its exception reporter can itself
                // fail when a model or dependency includes non-ASCII text in an error message.
                Environment.SetEnvironmentVariable("PYTHONIOENCODING", "utf-8:backslashreplace");
                var result = await runner.RunAsync(Path.GetFullPath(options.PythonPath), args, work, options.Timeout, cancellationToken).ConfigureAwait(false);
                if (result.ExitCode != 0)
                {
                    var error = (result.StandardError ?? string.Empty).Trim();
                    if (error.Length > 4096) error = error[..4096] + "…";
                    throw new InvalidOperationException(string.IsNullOrWhiteSpace(error)
                        ? $"Local faster-whisper exited with code {result.ExitCode}."
                        : $"Local faster-whisper failed: {error}");
                }

                try
                {
                    using var json = JsonDocument.Parse(result.StandardOutput);
                    if (!json.RootElement.TryGetProperty("text", out var text) || text.ValueKind != JsonValueKind.String)
                        throw new InvalidDataException("Local faster-whisper returned no transcript text.");
                    return text.GetString()?.Trim() ?? string.Empty;
                }
                catch (JsonException exception)
                {
                    throw new InvalidDataException("Local faster-whisper returned an invalid response.", exception);
                }
            }
            finally
            {
                Environment.SetEnvironmentVariable("PYTHONIOENCODING", previousPythonIoEncoding);
                ProcessEnvironmentGate.Release();
            }
        }
        finally
        {
            try { Directory.Delete(work, recursive: true); }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
    }

    private static void ValidateAudio(ReadOnlyMemory<byte> pcm, int sampleRate)
    {
        if (sampleRate is < 8_000 or > 192_000) throw new ArgumentOutOfRangeException(nameof(sampleRate));
        if (pcm.IsEmpty || (pcm.Length & 1) != 0) throw new ArgumentException("PCM16 mono audio must contain a non-empty, even number of bytes.", nameof(pcm));
        if (pcm.Length > checked((long)sampleRate * sizeof(short) * MaxAudioDurationSeconds))
            throw new ArgumentException("Local faster-whisper accepts at most six minutes of audio per transcription.", nameof(pcm));
    }

    private static string NormalizeLanguage(string language)
    {
        if (string.IsNullOrWhiteSpace(language)) throw new ArgumentException("A language code is required.", nameof(language));
        var normalized = language.Trim().ToLowerInvariant();
        if (normalized is "multi" or "auto") return "auto";
        if (!LanguageCodePattern.IsMatch(normalized)) throw new ArgumentException("Language must be a two- or three-letter code, 'multi', or 'auto'.", nameof(language));
        return normalized;
    }

    private static void ValidateRuntime(FasterWhisperOptions options)
    {
        if (!File.Exists(options.PythonPath)) throw new FileNotFoundException("The bundled faster-whisper Python runtime was not found.", options.PythonPath);
        if (!File.Exists(options.ScriptPath)) throw new FileNotFoundException("The local faster-whisper script was not found.", options.ScriptPath);
        if (!File.Exists(Path.Combine(options.ModelDirectory, "model.bin"))
            || !File.Exists(Path.Combine(options.ModelDirectory, "config.json"))
            || !File.Exists(Path.Combine(options.ModelDirectory, "tokenizer.json")))
            throw new DirectoryNotFoundException("The multilingual faster-whisper Small model files were not found.");
    }
}

public sealed class FasterWhisperOptions
{
    public required string PythonPath { get; init; }
    public required string ScriptPath { get; init; }
    public required string ModelDirectory { get; init; }
    public string? TemporaryDirectory { get; init; }
    public TimeSpan Timeout { get; init; } = TimeSpan.FromMinutes(5);

    public static FasterWhisperOptions FromApplicationDirectory()
    {
        var envRoot = Environment.GetEnvironmentVariable("HEYCLICKY_WHISPER_RUNTIME");
        var roots = new List<string>();
        if (!string.IsNullOrWhiteSpace(envRoot))
        {
            var configuredRoot = Path.GetFullPath(envRoot);
            roots.Add(Path.Combine(configuredRoot, "faster-whisper"));
            roots.Add(configuredRoot);
        }
        var baseDirectory = AppContext.BaseDirectory;
        roots.Add(Path.Combine(baseDirectory, "speech-runtime", "faster-whisper"));
        roots.Add(Path.GetFullPath(Path.Combine(baseDirectory, "..", "speech-runtime", "faster-whisper")));
        roots.Add(Path.GetFullPath(Path.Combine(baseDirectory, "verification", "speech-runtime", "faster-whisper")));
        var root = roots.FirstOrDefault(path => File.Exists(Path.Combine(path, "python", "python.exe"))) ?? roots[0];
        return new FasterWhisperOptions
        {
            PythonPath = Path.Combine(root, "python", "python.exe"),
            ScriptPath = Path.Combine(root, "transcribe.py"),
            ModelDirectory = Path.Combine(root, "model")
        };
    }
}
