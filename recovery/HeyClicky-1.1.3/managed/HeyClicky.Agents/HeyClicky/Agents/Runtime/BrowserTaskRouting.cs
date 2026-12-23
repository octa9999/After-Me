using System;
using System.Text.RegularExpressions;

namespace HeyClicky.Agents.Runtime;

/// <summary>
/// Adds task-specific surface guidance when a request names the user's existing
/// account or explicitly asks HeyClicky to inspect/control the visible desktop.
/// </summary>
public static class BrowserTaskRouting
{
	private static readonly Regex ExistingAppPattern = new(
		@"\bmy\s+(?:discord|instagram|linkedin|whatsapp|gmail|outlook|slack|messenger|facebook|youtube|tiktok|browser)\b|\b(?:mera|mere|apna|apne)\s+browser\b|\b(?:discord|instagram|linkedin|whatsapp|gmail|outlook|slack|messenger|facebook|youtube|tiktok)\b.{0,36}\b(?:already\s+|currently\s+)?open\b|\b(?:already\s+open|currently\s+open|current\s+tab|this\s+tab)\b",
		RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Compiled);

	private static readonly Regex DesktopReferencePattern = new(
		@"\b(?:screen|desktop|computer|pc|screenshot)\b",
		RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Compiled);

	private static readonly Regex DesktopActionPattern = new(
		@"\b(?:look|see|view|inspect|control|use|click|type|scroll|move|launch|open|draw|record|capture)\b",
		RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Compiled);

	private static readonly Regex BrowserTaskPattern = new(
		@"\b(?:use|control|open|search|check|browse|work\s+in)\s+(?:the\s+|my\s+)?browser\b|\bbrowser\b.{0,64}\b(?:find|search|research|look\s+up|open|check|extract|collect)\b|\b(?:in|on)\s+my\s+browser\b",
		RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Compiled);

	public static string? ContextFor(string? prompt)
	{
		if (string.IsNullOrWhiteSpace(prompt)) return null;

		bool existingApp = ExistingAppPattern.IsMatch(prompt);
		bool visibleDesktop = DesktopReferencePattern.IsMatch(prompt) && DesktopActionPattern.IsMatch(prompt);
		bool browserTask = BrowserTaskPattern.IsMatch(prompt);
		if (!existingApp && !visibleDesktop && !browserTask) return null;

		var context = new System.Text.StringBuilder();
		if (browserTask)
		{
			context.Append("The user explicitly asked you to do this through a browser. Use the browser tool to open or inspect pages and perform the requested research/actions; do not replace browser work with a plan or a narration of what you might try. Continue through the actual search/results pages until the requested deliverable is complete or a concrete blocker prevents further work. If a site is unavailable, blocked, or presents a CAPTCHA, do not bypass it: move on and continue with another public source. Collect only verifiable public information, deduplicate entries, and retain the source URL for each result. Before finishing, check the requested count and fields; if you cannot complete the count, return the verified partial results and state the specific blocker rather than implying completion.");
		}
		if (existingApp)
		{
			context.Append("The user referred to their own browser or an already-open app/account. Before opening anything, call the browser `tabs` operation, inspect the current:true tab and choose the matching existing signed-in tab. Do not create a duplicate tab or navigate to a `/login` URL when a matching page is already open; only use the site's normal home URL if no matching tab exists. If the user says the page is visibly open but browser tabs cannot find it, take a computer screenshot and continue from the visible screen instead of claiming it is unavailable. A request that includes exact message text and explicitly says to send/DM it authorizes that exact message to that recipient; send no extra text and verify the sent message in the page. If a user step is genuinely required, keep the tab with `why: \"waiting\"` before returning `<WAIT_FOR>`. On resume, list tabs and recover by URL; pressing \"Done\" is a prompt to verify, not evidence that the action succeeded. Never claim the user confirmed completion unless they explicitly said so.");
		}
		if (visibleDesktop)
		{
			if (context.Length > 0) context.Append(' ');
			context.Append("The user explicitly asked you to inspect or operate the visible Windows screen. First take a computer screenshot using `action: screenshot` and inspect every returned display image. For multi-step work, perform one visible computer action at a time using the latest screenshot and repeat until the requested outcome is complete; verify with a final fresh screenshot. Do not claim screen control is unavailable or ask the user to operate the PC unless the tool returns a specific error or required approval.");
		}
		return context.ToString();
	}

	public static string AppendToLaunchContext(string? prompt, string? existingContext)
	{
		string? routing = ContextFor(prompt);
		if (routing == null) return existingContext ?? string.Empty;
		return string.IsNullOrWhiteSpace(existingContext)
			? routing
			: existingContext.TrimEnd() + "\n\n" + routing;
	}
}
