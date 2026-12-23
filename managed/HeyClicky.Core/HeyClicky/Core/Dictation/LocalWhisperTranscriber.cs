using System.Diagnostics;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using HeyClicky.Core.Voice;

namespace HeyClicky.Core.Dictation;

/// <summary>Offline transcription backed by the bundled whisper.cpp command line runtime.</summary>
public static class LocalWhisperTranscriber
{
    private const int MaxAudioDurationSeconds = 6 * 60;
    private const int MaxCapturedCharacters = 64 * 1024;
    private static readonly Regex LanguageCodePattern = new("^[a-z]{2,3}$", RegexOptions.CultureInvariant | RegexOptions.Compiled);

    public static Task<string> TranscribeAsync(
        ReadOnlyMemory<byte> pcm16Mono,
        int sampleRate,
        string language,
        CancellationToken cancellationToken = default)
        => TranscribeAsync(pcm16Mono, sampleRate, language, LocalWhisperOptions.FromApplicationDirectory(), new WhisperProcessRunner(), cancellationToken);

    /// <summary>Options/runner overload used by packaging and deterministic local verification.</summary>
    public static async Task<string> TranscribeAsync(
        ReadOnlyMemory<byte> pcm16Mono,
        int sampleRate,
        string language,
        LocalWhisperOptions options,
        IWhisperProcessRunner runner,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(runner);
        ValidateAudio(pcm16Mono, sampleRate);
        var cliLanguage = NormalizeLanguage(language);
        ValidateRuntimeFiles(options);
        if (options.Timeout <= TimeSpan.Zero)
            throw new ArgumentOutOfRangeException(nameof(options), "Whisper timeout must be greater than zero.");

        Directory.CreateDirectory(options.TemporaryDirectory ?? Path.GetTempPath());
        var workDirectory = Path.Combine(options.TemporaryDirectory ?? Path.GetTempPath(), "heyclicky-whisper-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(workDirectory);
        try
        {
            var wavPath = Path.Combine(workDirectory, "input.wav");
            var outputBase = Path.Combine(workDirectory, "transcript");
            var wav = Pcm16.WavFromPcm16Mono(pcm16Mono.Span, sampleRate);
            await File.WriteAllBytesAsync(wavPath, wav, cancellationToken).ConfigureAwait(false);

            string[] arguments =
            [
                "--model", Path.GetFullPath(options.ModelPath),
                "--file", wavPath,
                "--language", cliLanguage,
                "--output-txt",
                "--output-file", outputBase,
                "--no-prints",
                "--no-gpu"
            ];
            var result = await runner.RunAsync(Path.GetFullPath(options.ExecutablePath), arguments, workDirectory, options.Timeout, cancellationToken).ConfigureAwait(false);
            if (result.ExitCode != 0)
            {
                var diagnostic = Bound(result.StandardError, MaxCapturedCharacters);
                throw new InvalidOperationException(string.IsNullOrWhiteSpace(diagnostic)
                    ? $"Local Whisper exited with code {result.ExitCode}."
                    : $"Local Whisper exited with code {result.ExitCode}: {diagnostic}");
            }

            var transcriptPath = outputBase + ".txt";
            if (!File.Exists(transcriptPath))
                throw new InvalidDataException("Local Whisper completed without producing a transcript file.");

            var transcript = (await File.ReadAllTextAsync(transcriptPath, cancellationToken).ConfigureAwait(false)).Trim();
            if (transcript.Length == 0)
                return string.Empty;
            return transcript;
        }
        finally
        {
            TryDeleteDirectory(workDirectory);
        }
    }

    private static void ValidateAudio(ReadOnlyMemory<byte> pcm, int sampleRate)
    {
        if (sampleRate is < 8_000 or > 192_000)
            throw new ArgumentOutOfRangeException(nameof(sampleRate), "Sample rate must be between 8 kHz and 192 kHz.");
        if (pcm.IsEmpty || (pcm.Length & 1) != 0)
            throw new ArgumentException("PCM16 mono audio must contain a non-empty, even number of bytes.", nameof(pcm));

        var maximumBytes = checked((long)sampleRate * sizeof(short) * MaxAudioDurationSeconds);
        if (pcm.Length > maximumBytes)
            throw new ArgumentException("Local Whisper accepts at most six minutes of PCM audio per transcription.", nameof(pcm));
    }

    private static string NormalizeLanguage(string language)
    {
        if (string.IsNullOrWhiteSpace(language))
            throw new ArgumentException("A Whisper language code is required.", nameof(language));
        var normalized = language.Trim().ToLowerInvariant();
        if (normalized is "multi" or "auto") return "auto";
        if (!LanguageCodePattern.IsMatch(normalized))
            throw new ArgumentException("Language must be a two- or three-letter Whisper language code, 'multi', or 'auto'.", nameof(language));
        return normalized;
    }

    private static void ValidateRuntimeFiles(LocalWhisperOptions options)
    {
        if (string.IsNullOrWhiteSpace(options.ExecutablePath) || !File.Exists(options.ExecutablePath))
            throw new FileNotFoundException("The local Whisper CLI executable was not found.", options.ExecutablePath);
        if (string.IsNullOrWhiteSpace(options.ModelPath) || !File.Exists(options.ModelPath))
            throw new FileNotFoundException("The local Whisper model file was not found.", options.ModelPath);
    }

    private static string Bound(string? value, int maxCharacters)
    {
        if (string.IsNullOrWhiteSpace(value)) return string.Empty;
        var trimmed = value.Trim();
        return trimmed.Length <= maxCharacters ? trimmed : trimmed[..maxCharacters] + "…";
    }

    private static void TryDeleteDirectory(string path)
    {
        try { if (Directory.Exists(path)) Directory.Delete(path, recursive: true); }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }
}

public sealed class LocalWhisperOptions
{
    public required string ExecutablePath { get; init; }
    public required string ModelPath { get; init; }
    public string? TemporaryDirectory { get; init; }
    public TimeSpan Timeout { get; init; } = TimeSpan.FromMinutes(5);

    public static LocalWhisperOptions FromApplicationDirectory()
    {
        var envRoot = Environment.GetEnvironmentVariable("HEYCLICKY_WHISPER_RUNTIME");
        var baseDirectory = AppContext.BaseDirectory;
        var roots = new List<string>();
        if (!string.IsNullOrWhiteSpace(envRoot)) roots.Add(Path.GetFullPath(envRoot));
        roots.Add(Path.Combine(baseDirectory, "speech-runtime"));
        roots.Add(Path.GetFullPath(Path.Combine(baseDirectory, "..", "speech-runtime")));
        roots.Add(Path.Combine(baseDirectory, "verification", "speech-runtime"));

        var runtimeRoot = roots.FirstOrDefault(root =>
            File.Exists(Path.Combine(root, "Release", "whisper-cli.exe")) && File.Exists(Path.Combine(root, "ggml-tiny.bin")));
        runtimeRoot ??= roots.FirstOrDefault(root => Directory.Exists(root)) ?? roots[0];
        return new LocalWhisperOptions
        {
            ExecutablePath = Path.Combine(runtimeRoot, "Release", "whisper-cli.exe"),
            ModelPath = Path.Combine(runtimeRoot, "ggml-tiny.bin")
        };
    }
}

public interface IWhisperProcessRunner
{
    Task<WhisperProcessResult> RunAsync(string executablePath, IReadOnlyList<string> arguments, string workingDirectory, TimeSpan timeout, CancellationToken cancellationToken);
}

public sealed record WhisperProcessResult(int ExitCode, string StandardOutput, string StandardError);

public sealed class WhisperProcessRunner : IWhisperProcessRunner
{
    private const int MaxCapturedCharacters = 64 * 1024;

    public async Task<WhisperProcessResult> RunAsync(string executablePath, IReadOnlyList<string> arguments, string workingDirectory, TimeSpan timeout, CancellationToken cancellationToken)
    {
        var startInfo = new ProcessStartInfo
        {
            FileName = executablePath,
            WorkingDirectory = workingDirectory,
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true
        };
        foreach (var argument in arguments) startInfo.ArgumentList.Add(argument);

        using var process = new Process { StartInfo = startInfo, EnableRaisingEvents = true };
        var stdout = new BoundedTextBuffer(MaxCapturedCharacters);
        var stderr = new BoundedTextBuffer(MaxCapturedCharacters);
        process.OutputDataReceived += (_, eventArgs) => { if (eventArgs.Data is not null) stdout.AppendLine(eventArgs.Data); };
        process.ErrorDataReceived += (_, eventArgs) => { if (eventArgs.Data is not null) stderr.AppendLine(eventArgs.Data); };
        if (!process.Start()) throw new InvalidOperationException("The local Whisper CLI process could not be started.");
        process.BeginOutputReadLine();
        process.BeginErrorReadLine();

        using var timeoutSource = new CancellationTokenSource(timeout);
        using var linkedSource = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, timeoutSource.Token);
        try
        {
            await process.WaitForExitAsync(linkedSource.Token).ConfigureAwait(false);
            return new WhisperProcessResult(process.ExitCode, stdout.ToString(), stderr.ToString());
        }
        catch (OperationCanceledException)
        {
            try { if (!process.HasExited) process.Kill(entireProcessTree: true); }
            catch (InvalidOperationException) { }
            catch (System.ComponentModel.Win32Exception) { }
            try { await process.WaitForExitAsync(CancellationToken.None).ConfigureAwait(false); }
            catch (InvalidOperationException) { }

            if (cancellationToken.IsCancellationRequested) throw;
            throw new TimeoutException($"Local Whisper exceeded its {timeout.TotalSeconds:0} second timeout.");
        }
    }

    private sealed class BoundedTextBuffer(int maxCharacters)
    {
        private readonly StringBuilder _builder = new();
        private readonly object _gate = new();

        public void AppendLine(string line)
        {
            lock (_gate)
            {
                var remaining = maxCharacters - _builder.Length;
                if (remaining <= 0) return;
                if (_builder.Length > 0) _builder.AppendLine();
                remaining = maxCharacters - _builder.Length;
                if (remaining > 0) _builder.Append(line.AsSpan(0, Math.Min(remaining, line.Length)));
            }
        }

        public override string ToString()
        {
            lock (_gate) return _builder.ToString();
        }
    }
}
