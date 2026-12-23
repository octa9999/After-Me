# After Me User Guide

Updated 2026-11-24. These instructions target the REA-recovered native Windows app in `E:\After Me`.

## Launch the development build

Run `Run-AfterMe.ps1` from the workspace. It applies process-scoped app data and cache paths on E: and starts the native WinUI application. It does not change `CODEX_HOME` or Codex authentication.

## Core profile

After a completed onboarding interview, Agent Settings opens with a separate proposed profile ready for review. Check and edit each field before choosing Save profile; the proposal is not used in agent tasks until saved. Open Agent Settings and use Personal memory to review or edit the profile later.

In typed chat, begin a message with “Remember that…” or “Remember this:…” to save a durable preference, or phrase it as “From now on…”, “Going forward…”, or “For future tasks…”. Ordinary one-time requests are not retained. Credential-like content is rejected. Open Memory Center in Agent Settings to search and edit saved entries, confirm individual deletions, turn categories on or off, export JSON, or clear learned memories. Disabled categories stay visible for management but are excluded from task prompts. Learned memories are separate from the approved profile and connected-account data.

Task prompts use deterministic keyword matching to include relevant local profile and learned-memory fields. The onboarding and Memory Center screens compile, but this build’s “Open Clicky” window could not be restored by the UI automation runtime, so those flows have not been visually verified.

When you explicitly save a durable preference in an existing employee conversation, it is scoped to that employee. Employees also receive relevant user-wide memories; another employee's scoped memory is filtered out. Memory Center labels each entry as user-wide or by employee slug. A new task that is not tied to an employee thread saves the memory as user-wide.

## Routine execution reports

Open Settings → Routines and choose **Run history (N)** under a routine to expand its latest saved executions. Each report shows its run number, completion/failure state, whether a retry was scheduled, trigger, start and finish times, task id, and the full saved summary. The history keeps up to 50 dispatched runs and each summary is capped at 5,000 characters. The view compiles and its source contract passes, but has not yet been visually exercised in the app.

## Current limits

Onboarding proposals use simple question wording matches and can omit answers. Continuous learning is limited to explicit durable phrases; it does not infer preferences through repetition or resolve conflicts. Organization/project memory, employee workflows, Learn Mode, independent browser profiles, and the complete acceptance experience remain unfinished. See `IMPLEMENTATION_STATUS.md` before relying on unfinished features.
