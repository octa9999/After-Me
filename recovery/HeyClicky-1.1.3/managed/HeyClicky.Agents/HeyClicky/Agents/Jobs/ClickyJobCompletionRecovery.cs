using System;
using System.Text.RegularExpressions;

namespace HeyClicky.Agents.Jobs;

public static class ClickyJobCompletionRecovery
{
	public const int MaxAutomaticContinuations = 16;
	public const string RecoveryContext = "The previous assistant turn ended by announcing a next step instead of completing it. Continue the user's original request now in this same task and conversation: do the announced work with tools actually available, verify the result, and report only what you actually completed. Do not treat an unavailable tool or one blocked website as completion while other safe requested sources or actions remain; inspect the tools and continue with a safe alternative. Do not repeat housekeeping, create another plan, or ask the user to restate the request. If a real user-only step is required, prepare everything possible and use the normal WAIT_FOR handoff.";

	private static readonly Regex DeferredAction = new(
		@"\b(?:let me|i(?:'ll| will)|now setting|now setting up|i'm going to)\b.{0,180}\b(?:try|search|check|look|open|read|set up|setup|run|continue|find|plan|create|write|type|scroll|click|move|draw|select|fill|submit|upload|download|save|send|reply|comment|like|follow|navigate|press|wait|launch|start|install|screenshot|capture|inspect|review|analy[sz]e|add|configure|debug|fix|retry|verify)\b|\b(?:i|we)\s+(?:(?:still\s+)?need to|have to|must)\s+(?!not\b|never\b|n't\b).{0,120}\b(?:try|search|check|look|open|read|set up|setup|run|continue|find|plan|create|write|type|scroll|click|move|draw|select|fill|submit|upload|download|save|send|reply|comment|like|follow|navigate|press|wait|launch|start|install|screenshot|capture|inspect|review|analy[sz]e|add|configure|debug|fix|retry|verify)\b|\bi\s+should\s+(?!not\b|never\b|n't\b).{0,120}\b(?:try|search|check|look|open|read|set up|setup|run|continue|find|plan|create|write|type|scroll|click|move|draw|select|fill|submit|upload|download|save|send|reply|comment|like|follow|navigate|press|wait|launch|start|install|screenshot|capture|inspect|review|analy[sz]e|add|configure|debug|fix|retry|verify)\b.{0,120}\b(?:before|until|when|next|first|now|then)\b|\bnow\s+(?:setting|setting up|preparing|making)\b.{0,100}\b(?:plan|search|work|instructions|AGENTS\.md|WORK\.md)\b|\bnow\s+(?:running|performing|executing|starting)\b.{0,140}\b(?:actions?|steps?|batch)\b|\bnow\s+(?:typing|scrolling|clicking|moving|drawing|selecting|filling|submitting|uploading|downloading|saving|sending|replying|commenting|liking|following|navigating|pressing|waiting|taking|capturing|inspecting|reviewing|analy[sz]ing)\b.{0,140}\b(?:line|lines|page|screen|field|button|tab|form|message|text|cursor|step|action|query|result|file|screenshot|image|content)\b|\b(?:can't|cannot|couldn't|could not)\s+(?:continue|run|execute|complete|install|open|search|find|read|create|build|type|scroll|click|use)\b.{0,160}\b(?:request|task|command|error|failed|not recognized|unavailable|because|without|setup|work)\b",
		RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Compiled);

	public static bool ShouldContinue(string? response, bool commandExecutionFailed = false)
	{
		if (response?.Contains("<WAIT_FOR>", StringComparison.OrdinalIgnoreCase) == true
			|| response?.Contains("<COMPUTER_USE_REQUEST>", StringComparison.OrdinalIgnoreCase) == true)
		{
			return false;
		}
		if (string.IsNullOrWhiteSpace(response))
			return commandExecutionFailed;

		// SUMMARY and ANSWER are user-visible text. Keep them in the completion check
		// so a model cannot hide unfinished narration inside a structured reply block.
		string visibleText = Regex.Replace(response, "(?s)<(?:NEXT_ACTIONS|DONE_TITLE|ARTIFACTS|LEARNED)>.*?</(?:NEXT_ACTIONS|DONE_TITLE|ARTIFACTS|LEARNED)>", " ");
		if (Regex.IsMatch(visibleText, @"\b(?:wait|await)\b.{0,80}\b(?:approval|approve|permission|confirmation|confirm)\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant))
			return false;
		return commandExecutionFailed || DeferredAction.IsMatch(visibleText);
	}

	public static bool ShouldAutoContinue(string? response, bool hasConversationThread, bool commandExecutionFailed = false)
	{
		return hasConversationThread && ShouldContinue(response, commandExecutionFailed);
	}
}
