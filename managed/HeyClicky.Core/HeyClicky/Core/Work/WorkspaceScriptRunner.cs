using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace HeyClicky.Core.Work;

public sealed record WorkspaceScriptResult(bool Started, bool Cancelled, bool TimedOut, int? ExitCode, string Output);

/// <summary>Runs only explicitly confirmed workspace scripts with a bounded duration and output buffer.</summary>
public static class WorkspaceScriptRunner
{
	public static readonly TimeSpan DefaultTimeout = TimeSpan.FromSeconds(45);
	public const int MaximumOutputCharacters = 32_000;

	public static async Task<WorkspaceScriptResult> RunAsync(WorkspaceWorkbench workbench, string scriptPath, bool confirmed, TimeSpan? timeout = null, CancellationToken cancellationToken = default)
	{
		if (!confirmed) return new WorkspaceScriptResult(Started: false, Cancelled: true, TimedOut: false, ExitCode: null, "Script execution was cancelled.");
		string extension = Path.GetExtension(scriptPath);
		_ = workbench.ReadText(scriptPath);
		ProcessStartInfo startInfo = StartInfo(workbench, scriptPath, extension);
		using Process process = new() { StartInfo = startInfo, EnableRaisingEvents = true };
		if (!process.Start()) throw new InvalidOperationException("Windows did not start the selected script.");
		Task<string> stdout = ReadBoundedAsync(process.StandardOutput, MaximumOutputCharacters);
		Task<string> stderr = ReadBoundedAsync(process.StandardError, MaximumOutputCharacters);
		bool timedOut = false;
		using CancellationTokenSource timeoutSource = new(timeout ?? DefaultTimeout);
		using CancellationTokenSource linked = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, timeoutSource.Token);
		try
		{
			await process.WaitForExitAsync(linked.Token).ConfigureAwait(false);
		}
		catch (OperationCanceledException)
		{
			timedOut = timeoutSource.IsCancellationRequested && !cancellationToken.IsCancellationRequested;
			try
			{
				if (!process.HasExited) process.Kill(entireProcessTree: true);
			}
			catch (InvalidOperationException) { }
			catch (System.ComponentModel.Win32Exception) { }
			await process.WaitForExitAsync(CancellationToken.None).ConfigureAwait(false);
		}
		string[] outputs = await Task.WhenAll(stdout, stderr).ConfigureAwait(false);
		string output = outputs[0];
		if (outputs[1].Length > 0) output += (output.Length > 0 ? Environment.NewLine : string.Empty) + outputs[1];
		if (timedOut) output += (output.Length > 0 ? Environment.NewLine : string.Empty) + "Stopped: execution exceeded " + (timeout ?? DefaultTimeout).TotalSeconds.ToString("0") + " seconds.";
		if (cancellationToken.IsCancellationRequested) throw new OperationCanceledException(cancellationToken);
		return new WorkspaceScriptResult(Started: true, Cancelled: false, TimedOut: timedOut, ExitCode: timedOut ? null : process.ExitCode, output);
	}

	private static ProcessStartInfo StartInfo(WorkspaceWorkbench workbench, string scriptPath, string extension)
	{
		string fullPath = Path.GetFullPath(scriptPath);
		string executable;
		ProcessStartInfo info;
		switch (extension.ToLowerInvariant())
		{
			case ".ps1":
				executable = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), "WindowsPowerShell", "v1.0", "powershell.exe");
				if (!File.Exists(executable)) throw new InvalidOperationException("Windows PowerShell is not available.");
				info = new ProcessStartInfo(executable);
				info.ArgumentList.Add("-NoLogo");
				info.ArgumentList.Add("-NoProfile");
				info.ArgumentList.Add("-NonInteractive");
				info.ArgumentList.Add("-ExecutionPolicy");
				info.ArgumentList.Add("RemoteSigned");
				info.ArgumentList.Add("-File");
				info.ArgumentList.Add(fullPath);
				break;
			case ".py":
				executable = FindOnPath("py.exe") ?? FindOnPath("python.exe") ?? throw new InvalidOperationException("Python is not available on PATH.");
				info = new ProcessStartInfo(executable);
				if (Path.GetFileName(executable).Equals("py.exe", StringComparison.OrdinalIgnoreCase)) info.ArgumentList.Add("-3");
				info.ArgumentList.Add(fullPath);
				break;
			case ".js":
			case ".mjs":
				executable = FindOnPath("node.exe") ?? throw new InvalidOperationException("Node.js is not available on PATH.");
				info = new ProcessStartInfo(executable);
				info.ArgumentList.Add(fullPath);
				break;
			default:
				throw new InvalidOperationException("Only PowerShell (.ps1), Python (.py), and JavaScript (.js) files can be run.");
		}
		info.WorkingDirectory = workbench.RootPath;
		info.UseShellExecute = false;
		info.CreateNoWindow = true;
		info.RedirectStandardOutput = true;
		info.RedirectStandardError = true;
		info.StandardOutputEncoding = Encoding.UTF8;
		info.StandardErrorEncoding = Encoding.UTF8;
		return info;
	}

	private static string? FindOnPath(string fileName)
	{
		string? path = Environment.GetEnvironmentVariable("PATH");
		if (path == null) return null;
		return path.Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries)
			.Select(directory => Path.Combine(directory.Trim('"'), fileName))
			.FirstOrDefault(File.Exists);
	}

	private static async Task<string> ReadBoundedAsync(TextReader reader, int limit)
	{
		StringBuilder output = new(Math.Min(limit, 4096));
		char[] buffer = new char[2048];
		bool truncated = false;
		while (true)
		{
			int count = await reader.ReadAsync(buffer.AsMemory()).ConfigureAwait(false);
			if (count == 0) break;
			int remaining = limit - output.Length;
			if (remaining > 0) output.Append(buffer, 0, Math.Min(count, remaining));
			if (count > remaining) truncated = true;
		}
		if (truncated) output.Append("\n… output truncated …");
		return output.ToString();
	}
}
