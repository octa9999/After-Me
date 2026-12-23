using System;
using System.Threading.Tasks;
using HeyClicky.App.Shell;
using Windows.UI;

namespace HeyClicky.App.Drive;

public sealed class OnboardingDriveContext
{
	public Displays.Monitor Display { get; set; }

	public Color Accent { get; set; }

	public Func<string, Task> SpeakLine { get; set; }

	public Func<int> AudioPlaybackBeganCount { get; set; }

	public Func<bool> IsResponding { get; set; }

	public string? FirstName { get; set; }

	public Action StepCompleted { get; set; }

	public Action<string, double> PlayChime { get; set; }

	public Action<string, float>? PlayDrawingSound { get; set; }
}
