# Clicky Autonomous Execution Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:executing-plans. Steps use checkbox syntax.

**Goal:** Keep Clicky working on the user's current goal across tool failures and follow-up messages, with visible chat routing.

**Architecture:** Extend the existing bounded deferred-action recovery classifier and keep its same-task follow-up path. Clarify the composer's continuation and explicit new-task behavior without changing the route contract.

**Tech Stack:** C# / WinUI, existing OpenRouterLocalChecks harness.

**Spec:** `docs/superpowers/specs/2026-10-27-clicky-autonomous-execution.md`

## Global Constraints
- Same-task recovery is bounded and must use the existing Clicky/job conversation.
- Do not bypass required confirmation for consequential external actions.
- Verify real tool and file outcomes before reporting completion.
- Keep user-facing agent communication in English.

## Review Focus
- Setup narration phrased as an obligation must continue; pin with the recovery classifier regression check.
- A user follow-up must remain on the selected job; pin with LocalProviderChatRouting checks.
- An explicit new task must remain possible; pin with route checks and composer copy.
- Explicit wait-for-user handoffs must not be auto-run; pin with existing recovery checks.

---

### Task 1: Recover unfinished actions

**Files:** `managed/HeyClicky.Agents/HeyClicky/Agents/Jobs/ClickyJobCompletionRecovery.cs`; `verification/OpenRouterLocalChecks/Program.cs`

- [x] Add a regression for unfinished first-person obligation phrasing and verify it fails.
- [x] Extend the deferred-action classifier to include should/need/must and recovery verbs.
- [x] Run OpenRouterLocalChecks and verify bounded same-task recovery.

### Task 2: Make chat routing understandable

**Files:** `managed/HeyClicky/HeyClicky/App/Notch/Peek/NotchChatComposer.cs`

- [x] State that follow-ups continue the current task and `new task:` starts another.
- [x] Build the recovered app; visual inspection was blocked because the desktop automation kernel failed during initialization. The WinUI source builds and the running Release process is responsive.

### Task 3: Verify integration

**Files:** Existing release build and verification harnesses.

- [x] Run the release build and focused routing, scheduler, browser-host, and preview checks.
- [x] Inspect the running recovered app logs: all services up, Chrome connected, and Modal keep-warm ping succeeded. No actual live agent task was submitted through the desktop UI.


## Verification notes (2026-10-27)

- `OpenRouterLocalChecks`: all continuation/routing and existing local-provider checks passed. Added regressions for the exact `new task:` prefix and for statements that explicitly defer sending until approval; both were first observed failing before the corresponding fixes.
- `RoutineSchedulerChecks`: 9/9 passed after redirecting generated test fixtures from the full C: drive to `verification/test-temp` on G:.
- `ClickyBrowserHostChecks`: 12/12 passed.
- `BrowserPreviewUiChecks`: passed.
- `Run-Recovered.ps1 -Configuration Release -NoRestore`: latest build succeeded with 0 warnings and 0 errors; launcher returns exit code 0 and correctly preserves the already-running recovered instance.
- Recovered app PID 32964 is running from `verification/recovered-live-package`. Its isolated runtime log confirms all services started, Chrome connected, and authenticated Modal keep-warm inference ping succeeded.
- The desktop screenshot/UI interaction could not be exercised because the Windows computer-use kernel failed to initialize. Tests prove the bounded classifier, task routing, scheduler, host bridge, and preview-state contracts; they do not prove an arbitrary live agent task succeeds end-to-end.
- C: had 0 GB free during the first scheduler test attempt. No user files were deleted; test fixture output was redirected to G: for the successful rerun. C: had about 0.71 GB free after the rebuild.
