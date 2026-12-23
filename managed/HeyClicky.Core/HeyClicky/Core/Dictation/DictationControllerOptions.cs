using System;
using System.Threading;
using System.Threading.Tasks;

namespace HeyClicky.Core.Dictation;

public sealed class DictationControllerOptions
{
	public Func<string> UsageContext { get; set; } = () => "companion";

	public Func<bool> IsOnboardingTutorialRestricting { get; set; } = () => false;

	public Func<bool> CanStartRecording { get; set; } = () => true;

	public Func<bool> IsMicrophoneDenied { get; set; } = () => false;

	public Func<bool> UseLocalSpeech { get; set; } = () => false;

	public Func<ReadOnlyMemory<byte>, int, string, CancellationToken, Task<string>> TranscribeLocally { get; set; } = (_, _, _, _) => Task.FromException<string>(new InvalidOperationException("Local speech recognition is unavailable."));

	public Action<string, float> PlayCue { get; set; } = delegate
	{
	};
}
