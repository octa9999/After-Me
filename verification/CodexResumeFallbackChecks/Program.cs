using HeyClicky.Agents.Runtime;
using System.IO;

var unsupported = new CodexRpcException(-32601, "paginated_threads is not supported yet", "thread/resume");
if (!unsupported.IsUnsupportedPaginatedThreadsResume)
    throw new Exception("An unsupported paginated thread resume must trigger a fresh-thread fallback.");

var unrelatedResumeError = new CodexRpcException(-32601, "unknown method", "thread/resume");
if (unrelatedResumeError.IsUnsupportedPaginatedThreadsResume)
    throw new Exception("An unrelated thread/resume error must not be treated as a compatibility fallback.");

var otherMethodError = new CodexRpcException(-32601, "paginated_threads is not supported yet", "thread/list");
if (otherMethodError.IsUnsupportedPaginatedThreadsResume)
    throw new Exception("Pagination errors on methods other than thread/resume must not be treated as a resume fallback.");

var agentService = File.ReadAllText(Path.Combine("managed", "HeyClicky.Agents", "HeyClicky", "Agents", "AgentService.cs"));
if (!agentService.Contains("ex2.IsMissingRollout || ex2.IsUnsupportedPaginatedThreadsResume", StringComparison.Ordinal)
    || !agentService.Contains("cannot resume paginated threads", StringComparison.Ordinal))
    throw new Exception("The unsupported-resume classifier must route failed persisted chats into a fresh Codex thread.");

Console.WriteLine("Codex unsupported paginated resume classifier contract passed.");
