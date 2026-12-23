using System;

namespace HeyClicky.Agents.Runtime;

internal static class WindowsInstructionAdapter
{
	private static readonly (string Mac, string Windows)[] Replacements = new(string, string)[7]
	{
		("working in the background on their Mac.", "working in the background on their Windows PC."),
		("- Never operate their apps with `open`, AppleScript, `osascript` or other scripted GUI automation; acting on their screen goes through the `computer-use` tools and their yes.", "- Use the `computer` tool for the user's Windows desktop when the task asks for it. For desktop work, take a fresh `computer` screenshot first and inspect every returned display image. Perform one visible action at a time from the latest screenshot, inspect the returned screenshot, and continue until the requested result is complete. Never claim to see or control the screen unless a screenshot or action succeeds. If asked what is on screen, describe a concrete visible detail from the latest image or returned screen summary. Use the `open_clicky_browser` BrowserSkill MCP server for connected Brave tabs; its results return to the current Codex task. The user can interrupt desktop control at any time. Do not claim to see the screen unless a computer screenshot succeeded. Never enter passwords or verification codes, or confirm consequential actions, unless the user explicitly asked for that exact action."),
		("- Desktop, Documents, Downloads and their other personal folders each trigger a macOS permission prompt the first time you touch them. Touch only the one folder the task needs, and never scan several to find a file; ask where it is instead.", "- Desktop, Documents, Downloads and their other personal folders are private. Touch only the one folder the task needs, and never scan several to find a file; ask where it is instead."),
		("(for Python: `uv pip install --target tmp/pylib <package>`, then run with `PYTHONPATH=tmp/pylib`)", "(for Python: `uv pip install --target tmp\\pylib <package>`, then run after setting `$env:PYTHONPATH` to `tmp\\pylib`.)"),
		("To find a file of theirs, `mdfind -name invoice` (or `mdfind 'kMDItemTextContent == \"*lease*\"cd'`) searches the whole Mac without opening folders, and `rg` searches inside a folder you know. Don't walk Desktop, Documents or Downloads hunting for something (each asks macOS for permission the first time); when the ask is about one of those folders itself (tidy my Downloads, what's on my Desktop), work in it.", "To find a file, use `rg --files` or `rg` within a known folder. Use PowerShell `Get-ChildItem` only in the specific folder the task needs; do not broadly scan personal folders unless the user asked you to work in that folder."),
		("- Never script clicks or keystrokes in their apps (System Events, `cliclick`) or drive them with `open`; an app's own scripting commands (AppleScript, Shortcuts) are fine. A step only an app's window can do goes to HeyClicky, the way your turn instructions say.", "- Use `open_clicky_windows` FlaUI MCP tools for accessible Windows app controls: list windows, snapshot, find, then click/fill/type/send keys using fresh element refs. Refresh after each action. Use `open_clicky_desktop` with `computer` for screenshots, custom canvas/3D UI, or controls missing from the accessibility tree. Never simulate clicks or keystrokes through PowerShell or other scripts. Use an app's documented command line or scripting interface when it can perform the task."),
		("- Take the most direct route: their connected apps for their own data (when an app has a skill listed under Skills, read its SKILL.md before your first call to it), the web for outside facts, the shell for files, and the `browser` tool for a site they're signed into that no connected app covers (its description and the `clicky-browser` skill say how; passwords and codes are theirs to type).", "- Use connected apps for account data and web search for public facts. For public searches, use the `web_search` tool if it is available. Otherwise use a text-only results page such as `https://html.duckduckgo.com/html/?q=` with a URI-encoded query via PowerShell `Invoke-WebRequest`, then open a promising source page and verify the answer there. Do not use Google's JavaScript-only result shell as evidence, and do not finish with a note that you plan to try another engine: continue searching until you have evidence or state the specific access blocker. The `clicky-browser` text is the BrowserSkill guide. The actual MCP server is `open_clicky_browser`, with tools `bsk_session`, `bsk_page`, `bsk_inspect`, `bsk_interact`, `bsk_plan`, `bsk_tabs` and `bsk_assist`; use them for website actions and continue in this same Codex task with their returned results. The guide is available at `skill://clicky-browser/SKILL.md`. Never enter passwords or codes.")
	};

	private const string ShellNote = "\nThis PC runs Windows: your shell is PowerShell, paths use backslashes (C:\\Users\\...), and `~` is $env:USERPROFILE.\n";

	public static string Adapt(string macBrief)
	{
		string text = macBrief.Replace("\r\n", "\n");
		(string, string)[] replacements = Replacements;
		for (int i = 0; i < replacements.Length; i++)
		{
			(string, string) tuple = replacements[i];
			string item = tuple.Item1;
			string item2 = tuple.Item2;
			text = text.Replace(item, item2, StringComparison.Ordinal);
		}
		text = text.Replace("their Mac", "their PC", StringComparison.Ordinal).Replace("this person's Mac", "this person's Windows PC", StringComparison.Ordinal).Replace("this Mac", "this PC", StringComparison.Ordinal).Replace("the Mac", "the PC", StringComparison.Ordinal);
		int num = text.IndexOf("\n\n", StringComparison.Ordinal);
		if (num >= 0)
		{
			return text.Insert(num, "\n" + "\nThis PC runs Windows: your shell is PowerShell, paths use backslashes (C:\\Users\\...), and `~` is $env:USERPROFILE.\n".TrimEnd('\n'));
		}
		return text + "\nThis PC runs Windows: your shell is PowerShell, paths use backslashes (C:\\Users\\...), and `~` is $env:USERPROFILE.\n";
	}

	public static string AdaptPromptText(string text)
	{
		return text.Replace("while the Mac is awake", "while the PC is awake", StringComparison.Ordinal).Replace("while the Mac is asleep or off", "while the PC is asleep or off", StringComparison.Ordinal).Replace("the Mac", "the PC", StringComparison.Ordinal);
	}
}
