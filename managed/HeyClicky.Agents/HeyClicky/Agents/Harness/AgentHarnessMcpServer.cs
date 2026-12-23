using System.Collections.Generic;

namespace HeyClicky.Agents.Harness;

public sealed record AgentHarnessMcpServer(string Name, string Url, string? BearerToken)
{
	public IReadOnlyDictionary<string, string> Headers { get; set; } = new Dictionary<string, string>();

	public bool SendsTurnIdentity { get; set; }
}
