using HeyClicky;
using System.Collections.Generic;
using System.Linq;

namespace HeyClicky.Core.Drive;

public static class DesktopDisplayFrameSelector
{
	public static ScreenCaptureFrame? Select(IReadOnlyList<ScreenCaptureFrame> frames, int? requestedDisplayIndex)
	{
		if (frames.Count == 0)
		{
			return null;
		}

		if (requestedDisplayIndex.HasValue)
		{
			return frames.FirstOrDefault(frame => frame.Display.Index == requestedDisplayIndex.Value);
		}

		return frames.FirstOrDefault(frame => frame.ContainsCursor)
			?? frames.FirstOrDefault(frame => frame.Display.IsPrimary)
			?? frames[0];
	}
}
