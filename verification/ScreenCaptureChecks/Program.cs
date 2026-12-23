using HeyClicky.Platform.Capture;
using HeyClicky.Platform.Input;
using System.Diagnostics;

if (args.Contains("--input-arbiter-child", StringComparer.Ordinal))
{
    Console.WriteLine("WAITING");
    Console.Out.Flush();
    await using var lease = await DesktopInputArbiter.AcquireAsync();
    Console.WriteLine("ACQUIRED");
    await Task.Delay(80);
    return;
}

if (args.Contains("--input-arbiter-only", StringComparer.Ordinal))
{
    await DesktopInputArbiterChecks.RunAsync();
    return;
}

if (!OperatingSystem.IsWindows())
    throw new PlatformNotSupportedException("Screen capture verification requires Windows.");

using var capture = new ScreenCaptureService();
var displays = capture.GetDisplays();
if (displays.Count == 0)
    throw new InvalidOperationException("Windows reported no attached displays.");

var frames = await capture.CaptureAllAtDisplayPointSizeAsync(jpegQuality: 90);
if (frames.Count == 0)
    throw new InvalidOperationException("No screenshot frame was captured.");

foreach (var frame in frames)
{
    if (frame.PixelWidth < 1 || frame.PixelHeight < 1 || frame.Jpeg.Length < 4 ||
        frame.Jpeg[0] != 0xFF || frame.Jpeg[1] != 0xD8 ||
        frame.Jpeg[^2] != 0xFF || frame.Jpeg[^1] != 0xD9)
        throw new InvalidOperationException("The screen capture did not produce a valid JPEG frame.");

    int expectedLongEdge = ScreenCaptureService.DisplayPointSizeMaxDimension(frame.Display);
    if (Math.Max(frame.PixelWidth, frame.PixelHeight) != expectedLongEdge)
        throw new InvalidOperationException($"The computer-use screenshot was not captured at display-scaled resolution; expected long edge {expectedLongEdge}, got {frame.PixelWidth}x{frame.PixelHeight}.");
}

Console.WriteLine($"PASS: captured {frames.Count}/{displays.Count} display(s); " +
    string.Join(", ", frames.Select(f => $"{f.PixelWidth}x{f.PixelHeight}")) +
    $"; backend={capture.LastTimings?.Backend}");
