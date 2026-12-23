using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;
using HeyClicky.Agents;
using HeyClicky.Core.Browser;
using HeyClicky.Core.Drive;
using HeyClicky.Platform.Capture;
using HeyClicky.Platform.Input;
using HeyClicky.Platform.Win32;

namespace HeyClicky.App.Wiring;

internal static class AgentSDesktopRunner
{
	private static readonly TimeSpan TaskTimeout = TimeSpan.FromMinutes(15);
	private const int DefaultMaxRounds = 64;
	private const int MaxAllowedRounds = 128;
	private const int MaxActionsPerTask = 256;

	public static async Task<JsonObject> RunAsync(RealStack real, string task, CancellationToken cancellationToken = default)
	{
		if (string.IsNullOrWhiteSpace(task) || task.Length > 8000)
			return Error("Agent S desktop tasks must contain 1 to 8000 characters.");

		OpenRouterLocalSettings settings = OpenRouterLocalSettings.FromEnvironment();
		if (!settings.IsModal || !settings.IsReady)
			return Error("Agent S desktop control requires the configured private Modal provider.");

		string baseDirectory = AppContext.BaseDirectory;
		int maxRounds;
		try
		{
			maxRounds = ConfiguredMaxRounds();
		}
		catch (ArgumentException ex)
		{
			return Error(ex.Message);
		}
		string runnerPath = Path.Combine(baseDirectory, "BundledResources", "AgentS", "agent_s_runner.py");
		string pythonPath = Environment.GetEnvironmentVariable("HEYCLICKY_AGENT_S_PYTHON")?.Trim()
			?? Path.Combine(baseDirectory, "AgentSRuntime", "Scripts", "python.exe");
		if (!File.Exists(runnerPath)) return Error("Agent S runner files are missing from this app build.");
		if (!File.Exists(pythonPath)) return Error("Agent S runtime is not installed. Run Install-AgentSRuntime.ps1 and restart HeyClicky.");

		var start = new ProcessStartInfo(pythonPath)
		{
			UseShellExecute = false,
			CreateNoWindow = true,
			RedirectStandardInput = true,
			RedirectStandardOutput = true,
			RedirectStandardError = true,
			WorkingDirectory = baseDirectory
		};
		start.ArgumentList.Add(runnerPath);
		start.Environment["PYTHONPATH"] = Path.Combine(baseDirectory, "BundledResources", "AgentS");
		start.Environment["PYTHONUTF8"] = "1";
		start.Environment["HEYCLICKY_MODAL_BASE_URL"] = settings.BaseUrl;
		start.Environment["HEYCLICKY_MODAL_API_KEY"] = settings.ApiKey;
		start.Environment["HEYCLICKY_MODAL_MODEL"] = settings.Model;
		start.Environment["HEYCLICKY_AGENT_S_MAX_STEPS"] = maxRounds.ToString(System.Globalization.CultureInfo.InvariantCulture);

		using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
		timeout.CancelAfter(TaskTimeout);
		using var process = new Process { StartInfo = start, EnableRaisingEvents = true };
		try
		{
			if (!process.Start()) return Error("Could not start the Agent S desktop runtime.");
			Task<string> stderrTask = process.StandardError.ReadToEndAsync(timeout.Token);
			ScreenCaptureFrame frame = await CaptureAsync(real.Capture, timeout.Token).ConfigureAwait(false);
			await SendAsync(process, new JsonObject
			{
				["task"] = task,
				["width"] = frame.PixelWidth,
				["height"] = frame.PixelHeight,
				["screenshot"] = Convert.ToBase64String(frame.Jpeg)
			}, timeout.Token).ConfigureAwait(false);

			var completedActions = new System.Collections.Generic.List<string>();
			for (int round = 1; round <= maxRounds; round++)
			{
				string? line = await process.StandardOutput.ReadLineAsync(timeout.Token).ConfigureAwait(false);
				if (line == null)
				{
					await process.WaitForExitAsync(timeout.Token).ConfigureAwait(false);
					string stderr = await stderrTask.ConfigureAwait(false);
					return Error("Agent S stopped before completing the desktop task." + SafeDiagnostic(stderr));
				}

				JsonObject? response = JsonNode.Parse(line) as JsonObject;
				if (response == null) return Error("Agent S returned an invalid response.");
				string status = (string?)response["status"] ?? "";
				if (status == "done")
				{
					return await ResultAsync(real, frame, completedActions, round).ConfigureAwait(false);
				}
				if (status == "wait")
				{
					await Task.Delay(800, timeout.Token).ConfigureAwait(false);
				}
				else if (status == "actions" && response["actions"] is JsonArray actions)
				{
					foreach (JsonNode? actionNode in actions)
					{
						if (completedActions.Count >= MaxActionsPerTask)
							return Error($"Agent S reached the {MaxActionsPerTask}-action safety limit. Actions completed: {string.Join(", ", completedActions)}.");
						if (actionNode is not JsonObject action)
							return Error("Agent S returned a malformed desktop action.");
						string actionName = (string?)action["action"] ?? "";
						string? failure = await ExecuteAsync(action, frame, timeout.Token).ConfigureAwait(false);
						if (failure != null) return Error(failure);
						completedActions.Add(actionName);
						frame = await CaptureAsync(real.Capture, timeout.Token).ConfigureAwait(false);
					}
				}
				else
				{
					return Error((string?)response["error"] ?? "Agent S could not produce a supported desktop action.");
				}

				await SendAsync(process, new JsonObject
				{
					["width"] = frame.PixelWidth,
					["height"] = frame.PixelHeight,
					["screenshot"] = Convert.ToBase64String(frame.Jpeg)
				}, timeout.Token).ConfigureAwait(false);
			}

			return Error($"Agent S reached the configured {maxRounds}-step limit. Actions completed: {string.Join(", ", completedActions)}.");
		}
		catch (OperationCanceledException) when (timeout.IsCancellationRequested)
		{
			return Error(cancellationToken.IsCancellationRequested ? "Agent S desktop control was stopped." : "Agent S desktop control timed out after 15 minutes.");
		}
		catch (Exception ex)
		{
			Log.Warn("AgentS", "Desktop task failed: " + ex.GetType().Name + ": " + ex.Message);
			return Error("Agent S desktop control failed: " + ex.GetType().Name + ": " + ex.Message);
		}
		finally
		{
			try
			{
				if (!process.HasExited) process.Kill(entireProcessTree: true);
			}
			catch { }
		}
	}

	private static int ConfiguredMaxRounds()
	{
		string? configured = Environment.GetEnvironmentVariable("HEYCLICKY_AGENT_S_MAX_STEPS")?.Trim();
		if (string.IsNullOrEmpty(configured)) return DefaultMaxRounds;
		if (!int.TryParse(configured, System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out int rounds)
			|| rounds < 1 || rounds > MaxAllowedRounds)
			throw new ArgumentException($"HEYCLICKY_AGENT_S_MAX_STEPS must be an integer from 1 to {MaxAllowedRounds}.");
		return rounds;
	}

	private static async Task<ScreenCaptureFrame> CaptureAsync(ScreenCaptureService capture, CancellationToken cancellationToken)
	{
		var frames = await capture.CaptureAllAtDisplayPointSizeAsync(jpegQuality: 90).ConfigureAwait(false);
		ScreenCaptureFrame? frame = frames.FirstOrDefault(item => item.ContainsCursor)
			?? frames.FirstOrDefault(item => item.Display.IsPrimary)
			?? frames.FirstOrDefault();
		if (frame == null || frame.Jpeg.Length == 0) throw new InvalidOperationException("No current desktop screenshot is available.");
		cancellationToken.ThrowIfCancellationRequested();
		return frame;
	}

	private static async Task<string?> ExecuteAsync(JsonObject action, ScreenCaptureFrame frame, CancellationToken cancellationToken)
	{
		string name = ((string?)action["action"] ?? "").Trim().ToLowerInvariant();
		double? x = Number(action["x"]), y = Number(action["y"]);
		PointD Point()
		{
			if (!x.HasValue || !y.HasValue || x < 0 || y < 0 || x >= frame.PixelWidth || y >= frame.PixelHeight)
				throw new InvalidDataException($"Agent S coordinates must fit the latest {frame.PixelWidth}x{frame.PixelHeight} screenshot.");
			return ClickyDriveActions.ScreenPoint(x.Value, y.Value, frame);
		}

		cancellationToken.ThrowIfCancellationRequested();
		switch (name)
		{
		case "move":
			await ClickyScreenActuator.GlideAsync(Point(), 0.35).ConfigureAwait(false);
			return null;
		case "click":
		case "double_click":
		case "right_click":
		{
			PointD point = Point();
			await ClickyScreenActuator.GlideAsync(point, 0.25).ConfigureAwait(false);
			ClickyMouseButton button = name == "right_click" ? ClickyMouseButton.Right : ClickyMouseButton.Left;
			int clicks = name == "double_click" ? 2 : 1;
			return await ClickyScreenActuator.ClickAsync(point, button, clicks).ConfigureAwait(false) == ClickyActuation.Done ? null : "Windows refused the mouse action.";
		}
		case "drag_to":
		{
			PointD destination = Point();
			PointD origin = ClickyScreenActuator.CurrentPointer;
			return await ClickyScreenActuator.DragAsync(new[] { origin, destination }).ConfigureAwait(false) == ClickyActuation.Done ? null : "Windows refused the drag action.";
		}
		case "type":
		{
			string text = (string?)action["text"] ?? "";
			if (text.Length is < 1 or > 5000) return "Agent S text input must contain 1 to 5000 characters.";
			return await ClickyScreenActuator.TypeAsync(text, cancellationToken).ConfigureAwait(false) == ClickyActuation.Done ? null : "Windows refused the text input.";
		}
		case "press":
		{
			string key = ((string?)action["key"] ?? "").Trim();
			if (key.Length is < 1 or > 64) return "Agent S returned an invalid key chord.";
			return await ClickyScreenActuator.PressAsync(key).ConfigureAwait(false) == ClickyActuation.Done ? null : "Windows refused the key input.";
		}
		case "scroll":
		{
			double? lines = Number(action["lines"]);
			if (!lines.HasValue || lines.Value == 0 || Math.Abs(lines.Value) > 25) return "Agent S scroll must be between -25 and 25 lines.";
			if (action["x"] is not null || action["y"] is not null)
			{
				PointD at = Point();
				await ClickyScreenActuator.GlideAsync(at, 0.25).ConfigureAwait(false);
			}
			return await ClickyScreenActuator.ScrollAsync((int)Math.Truncate(lines.Value)).ConfigureAwait(false) == ClickyActuation.Done ? null : "Windows refused the scroll action.";
		}
		default:
			return "Agent S returned an unsupported desktop action: " + name;
		}
	}

	private static async Task<JsonObject> ResultAsync(RealStack real, ScreenCaptureFrame frame, System.Collections.Generic.IReadOnlyList<string> actions, int rounds)
	{
		string visible = "";
		try { visible = await real.Agents.DescribeDesktopScreenshotAsync(frame.Jpeg).ConfigureAwait(false) ?? ""; }
		catch (Exception ex) { Log.Warn("AgentS", "Final screen reading failed: " + ex.Message); }
		var result = new JsonObject
		{
			["result"] = $"Agent S completed after {rounds} plan rounds. Actions: {(actions.Count == 0 ? "none" : string.Join(", ", actions))}.",
			["width"] = frame.PixelWidth,
			["height"] = frame.PixelHeight,
			["imageUrl"] = "data:image/jpeg;base64," + Convert.ToBase64String(frame.Jpeg)
		};
		if (!string.IsNullOrWhiteSpace(visible)) result["visibleScreen"] = visible;
		return result;
	}

	private static async Task SendAsync(Process process, JsonObject value, CancellationToken cancellationToken)
	{
		await process.StandardInput.WriteLineAsync(value.ToJsonString().AsMemory(), cancellationToken).ConfigureAwait(false);
		await process.StandardInput.FlushAsync(cancellationToken).ConfigureAwait(false);
	}

	private static double? Number(JsonNode? node) => ComputerToolArguments.TryReadNumber(node, out double number) ? number : null;

	private static string SafeDiagnostic(string stderr)
	{
		string summary = stderr.Trim();
		if (summary.Length > 240) summary = summary[^240..];
		return summary.Length == 0 ? "" : " Detail: " + summary.Replace(Environment.NewLine, " ", StringComparison.Ordinal);
	}

	private static JsonObject Error(string message) => new() { ["error"] = message };
}
