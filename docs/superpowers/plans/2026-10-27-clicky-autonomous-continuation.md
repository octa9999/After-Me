# Clicky Autonomous Continuation Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [x]`) syntax for tracking.

**Goal:** Recover one unambiguous unfinished Clicky job when the local companion loses its selected chat, and continue that job in its original thread and workspace.

**Architecture:** Add a pure candidate-selection rule to the existing local companion routing helper, then resolve candidates from the persisted Clicky job store before the app chooses whether to start or continue a task. Preserve the existing automatic same-thread recovery path and action approval boundaries.

**Tech Stack:** C#/.NET 9, existing WinUI app, `verification/OpenRouterLocalChecks`.

**Spec:** `docs/superpowers/specs/2026-10-27-clicky-autonomous-continuation-design.md`

## Global Constraints

- No new packages or provider calls for routing.
- A true new-task request or attachment must start a new job.
- Never infer approval for consequential external actions.
- Ambiguous or stale recovery candidates must not be silently selected.

## Review Focus

- A completed job must not be resumed merely because it is recent.
- A job awaiting user input must not be auto-resumed past its handoff.
- Multiple unfinished jobs must not be merged by guesswork.
- Explicit new task and attachment behavior must remain unchanged.
- A selected but stale/deleted job must still preserve a valid saved thread when available.

---

### Task 1: Recover a sole unfinished job

**Files:**
- Modify: `managed/HeyClicky.Core/HeyClicky/Core/Notch/LocalProviderChatRouting.cs`
- Modify: `managed/HeyClicky/HeyClicky/App/AppHost.cs`
- Test: `verification/OpenRouterLocalChecks/Program.cs`

**Interface:** Add a pure helper that accepts a prompt, candidate job records (identity, last activity, recoverable state, pending-user-step state), and a current time; return a job identity only for one eligible recent candidate and only when the message is not explicitly new-task work and has no attachment.

- [x] Add failing checks for sole recoverable job, explicit new task, attachments, multiple jobs, stale job, completed job, and waiting-for-user job.
- [x] Run the focused local-check executable and confirm those checks fail before implementation.
- [x] Implement candidate selection and wire AppHost to reuse the returned job and thread.
- [x] Run the focused local checks and confirm the new assertions pass.
- [x] Build the Release solution and run the full local-check executable.

**Expected:** The same job ID and workspace are retained only when one recent unfinished candidate is unambiguous; existing route tests remain green.

