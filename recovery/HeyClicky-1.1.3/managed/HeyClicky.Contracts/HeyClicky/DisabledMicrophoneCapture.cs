using System;

namespace HeyClicky;

/// <summary>
/// Fails closed for app builds that intentionally do not support voice input.
/// </summary>
public sealed class DisabledMicrophoneCapture : IMicrophoneCapture
{
	public int SampleRate => 24000;

	public float Level => 0;

	public bool IsRunning => false;

	public event Action<ReadOnlyMemory<byte>>? Frame
	{
		add { }
		remove { }
	}

	public void Start()
	{
		throw new NotSupportedException("Microphone input is disabled in Open Clicky.");
	}

	public void Stop()
	{
	}

	public void Dispose()
	{
	}
}
