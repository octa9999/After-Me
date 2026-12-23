using System;

namespace HeyClicky.Agents.Harness;

public sealed class AgentHarnessException : Exception
{
	public bool IsNotAvailable { get; }

	public AgentHarnessException(string message, bool notAvailable = false)
	{
		IsNotAvailable = notAvailable;
	}
}
