using System;
using System.Runtime.InteropServices;
using HeyClicky.Platform.Win32;

namespace HeyClicky.Platform.Capture;

/// <summary>CPU fallback for machines where Desktop Duplication is unavailable.</summary>
internal static class GdiScreenCapture
{
	private const uint Srccopy = 0x00CC0020;
	private const uint CaptureBlt = 0x40000000;
	private const uint DibRgbColors = 0;
	private const int Halftone = 4;

	[StructLayout(LayoutKind.Sequential)]
	private struct BitmapInfoHeader
	{
		public uint Size;
		public int Width;
		public int Height;
		public ushort Planes;
		public ushort BitCount;
		public uint Compression;
		public uint SizeImage;
		public int XPelsPerMeter;
		public int YPelsPerMeter;
		public uint ClrUsed;
		public uint ClrImportant;
	}

	[DllImport("user32.dll", SetLastError = true)] private static extern nint GetDC(nint hwnd);
	[DllImport("user32.dll", SetLastError = true)] private static extern int ReleaseDC(nint hwnd, nint dc);
	[DllImport("gdi32.dll", SetLastError = true)] private static extern nint CreateCompatibleDC(nint dc);
	[DllImport("gdi32.dll", SetLastError = true)] private static extern nint CreateCompatibleBitmap(nint dc, int width, int height);
	[DllImport("gdi32.dll", SetLastError = true)] private static extern nint SelectObject(nint dc, nint obj);
	[DllImport("gdi32.dll", SetLastError = true)] private static extern bool StretchBlt(nint dst, int x, int y, int width, int height, nint src, int sx, int sy, int sourceWidth, int sourceHeight, uint rop);
	[DllImport("gdi32.dll", SetLastError = true)] private static extern int SetStretchBltMode(nint dc, int mode);
	[DllImport("gdi32.dll", SetLastError = true)] private static extern bool SetBrushOrgEx(nint dc, int x, int y, nint previous);
	[DllImport("gdi32.dll", SetLastError = true)] private static extern int GetDIBits(nint dc, nint bitmap, uint start, uint lines, byte[] bits, ref BitmapInfoHeader info, uint usage);
	[DllImport("gdi32.dll")] private static extern bool DeleteObject(nint obj);
	[DllImport("gdi32.dll")] private static extern bool DeleteDC(nint dc);

	public static bool TryCapture(DisplayInfo display, int width, int height, byte[] pixels)
	{
		if (!OperatingSystem.IsWindows() || width <= 0 || height <= 0 || pixels.Length < width * height * 4)
			return false;

		// DisplayEnumerator reports physical desktop coordinates. Keep GDI on the same
		// per-monitor DPI basis so downscaled screenshots still map to the correct input point.
		using var dpi = DpiAwarenessScope.PerMonitorV2();
		nint screenDc = GetDC(0);
		if (screenDc == 0) return false;
		nint memoryDc = 0;
		nint bitmap = 0;
		nint previous = 0;
		try
		{
			memoryDc = CreateCompatibleDC(screenDc);
			bitmap = CreateCompatibleBitmap(screenDc, width, height);
			if (memoryDc == 0 || bitmap == 0) return false;
			previous = SelectObject(memoryDc, bitmap);
			if (previous == 0 || SetStretchBltMode(memoryDc, Halftone) == 0)
				return false;
			SetBrushOrgEx(memoryDc, 0, 0, 0);
			if (!StretchBlt(memoryDc, 0, 0, width, height, screenDc,
				(int)display.BoundsPx.X, (int)display.BoundsPx.Y,
				(int)display.BoundsPx.Width, (int)display.BoundsPx.Height, Srccopy | CaptureBlt))
				return false;

			var info = new BitmapInfoHeader
			{
				Size = (uint)Marshal.SizeOf<BitmapInfoHeader>(),
				Width = width,
				Height = -height,
				Planes = 1,
				BitCount = 32
			};
			SelectObject(memoryDc, previous);
			previous = 0;
			int rows = GetDIBits(memoryDc, bitmap, 0, (uint)height, pixels, ref info, DibRgbColors);
			if (rows != height) return false;
			for (int i = 3; i < width * height * 4; i += 4) pixels[i] = byte.MaxValue;
			return true;
		}
		finally
		{
			if (previous != 0 && memoryDc != 0) SelectObject(memoryDc, previous);
			if (bitmap != 0) DeleteObject(bitmap);
			if (memoryDc != 0) DeleteDC(memoryDc);
			ReleaseDC(0, screenDc);
		}
	}
}
