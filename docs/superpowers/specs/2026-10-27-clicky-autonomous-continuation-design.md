# Clicky Autonomous Continuation Design

## Intent

Clicky should keep working on the user's existing request when a turn ends after narration or a recoverable tool failure. If the visible chat loses its in-memory selection, a clear follow-up should reconnect to the same unfinished job and workspace instead of creating a blank job folder.

## Goals

- Continue unfinished work in the same task, model conversation, and workspace.
- Recover the most recent unambiguous unfinished job when persisted UI selection is unavailable.
- Keep a true new task possible through explicit new-task language or an attached file.
- Preserve confirmations for consequential actions and user-only steps.
- Report only tool-backed results; a plan or progress sentence is not completion.

## Non-goals

- Unrestricted approval of external sends, posts, purchases, deletion, or account access.
- Replacing the existing browser, shell, desktop, or model runtimes.
- Guessing a prior task when several recent jobs are equally plausible.

## Design

The existing continuation detector remains responsible for resuming a running model thread after a completed turn that contains unfinished-action narration or a failed command. A new pure routing helper will identify whether a single recent unfinished job is eligible for recovery when the companion chat has no selected job/thread. Eligibility is limited to non-dismissed, non-archived jobs with a recoverable `working`, `stopped`, or `failed` outcome, no pending user-only step, and a last activity within 24 hours. An explicit new-task request or file attachment always starts a new job. If there is more than one eligible job, routing will not guess.

The local companion send path will resolve that candidate before choosing a route, persist its job ID, and pass its thread/job IDs to the existing continuation API. The follow-up uses the current user message and existing conversation/workspace; it does not restart setup or create another plan. Progress and failure details remain visible in the existing task activity UI.

## Constraints

- Keep the change within the existing .NET solution and current provider/tool architecture.
- No new dependencies or cloud service calls for routing.
- Reuse existing task and workspace persistence.
- Do not use a recovery decision to skip a required user confirmation.

## Acceptance

- Tests prove a sole recent unfinished job is selected after UI selection loss.
- Tests prove new-task requests, attachments, multiple candidates, stale candidates, completed jobs, and jobs awaiting user action are not silently resumed.
- Existing same-thread execution recovery and continuation tests pass.
- The Release app package builds and the local checks pass.
