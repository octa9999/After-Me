using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
namespace HeyClicky;

public interface IAgentService : IAsyncDisposable
{
	IReadOnlyList<AgentTaskSnapshot> Tasks { get; }

	bool IsRuntimeReady { get; }

	bool HasActiveDesktopControl { get; }

	bool IsLocalProviderMode { get; }

	event EventHandler? TasksChanged;

	event EventHandler<AgentTaskEvent>? TaskEvent;

	Task EnsureRuntimeReadyAsync(CancellationToken ct = default(CancellationToken));

	Task<string> LaunchAsync(string prompt, IReadOnlyList<byte[]>? imagesJpeg = null, CancellationToken ct = default(CancellationToken));

	Task SteerAsync(string taskId, string text, CancellationToken ct = default(CancellationToken));

	Task StopAsync(string taskId);
}
