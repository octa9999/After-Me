using System.IO;

namespace HeyClicky.Agents.Jobs;

public static class ClickyJobBrief
{
	private const string WorkFolderBrief = "This is work HeyClicky handed you for the user. Your working directory is its folder: deliverables go in output/, work files in tmp/. ../WORK.md lists the user's other work, if earlier work could help.";

	public const string ExecutionContract = "JOB EXECUTION — DO THE REQUESTED WORK IN THIS TURN. Treat the user's request as the job, not as a request to prepare another task. Start with the smallest useful inspection, then use the available browser, shell, file, or app tools to make real progress and verify the result. A plan is only a guide: do not stop after announcing a plan, creating a WORK.md/AGENTS.md, or saying what you will try next. Do not create housekeeping files or ask the user to send another prompt just to begin; create project instructions only when they are necessary for requested code work or explicitly requested. Before saying a file or capability is missing, inspect the relevant folder and available tools; use ../WORK.md when relevant and check the actual job folder. If a command/tool fails, read its error, inspect the cause, and try a safe alternative; do not repeat the same failing call unchanged. Keep working until the requested result is verified, a genuine user-only step is reached (then use WAIT_FOR after preparing everything possible), or available tools/data establish a concrete blocker. State blockers with the exact evidence and useful completed work. When the user adds a correction or says continue, continue this job's existing goal, files, and conversation rather than restarting setup. Autonomously choose and execute safe, reversible steps within the user's request; never treat that as permission to bypass a required user confirmation for consequential external actions such as sending, publishing, purchasing, deleting, or granting access.";

	public static string WorkFolderContext => WorkFolderContextFor("the current job folder");

	public static string WorkFolderContextFor(string folderPath)
	{
		string fullFolderPath = Path.IsPathFullyQualified(folderPath) ? Path.GetFullPath(folderPath) : folderPath;
		string sharedIndexPath = Path.IsPathFullyQualified(fullFolderPath)
			? Path.Combine(Directory.GetParent(fullFolderPath)?.FullName ?? fullFolderPath, ClickyWorkFolderFiles.IndexFileName)
			: "the parent folder's WORK.md";
		string paths = $" The exact job working directory is `{fullFolderPath}`. The shared work index is `{sharedIndexPath}`, outside this job folder. A fresh job folder may not contain AGENTS.md; inspect the exact job folder and shared index before saying files or prior work are missing. Never claim a file was created until you verify it exists and read it back. If the user asks you to create an AGENTS.md or other file, write it to the requested location, then verify the saved path and contents with tools.";
		string waitFor = " When the next step is one only the user can do (sign, pay, log in, approve something), get everything ready first (open the page in their browser, fill in what you can), then end your turn telling them in one line what to do, and append <WAIT_FOR>{\"step\": \"Sign the lease in DocuSign\", \"page\": \"https://…\", \"done_when_url_contains\": \"/signing/complete\"}</WAIT_FOR>. Give done_when_url_contains only when you know the address they land on once it's done; HeyClicky then continues this work by itself when their browser gets there. Don't wait or poll for it yourself. (Use the browser tool for connected sites and the computer tool when the user asked you to operate the visible Windows desktop.)";
		return WorkFolderBrief + paths + waitFor + "\n\n" + ExecutionContract;
	}
}
