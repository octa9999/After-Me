# Automation Engine

Updated 2026-11-24.

## Implemented foundation

The native application has a persisted routine scheduler with pause/resume, interval changes, run-now dispatch, task status, and a bounded per-run history. Each dispatched task records its run number, trigger, start/finish times, full bounded summary (up to 5,000 characters), failure/interruption state, and retry scheduling. The newest 50 records persist with the routine; legacy state seeds history from its available last-run fields. Routine Settings can expand the history and show full stored summaries.

`RoutineSchedulerChecks` passed **11/11**, including dispatch/outcome persistence after reload, manual/scheduled trigger metadata, retry and partial-result status, history bounds, message-limit retries, and legacy migration. The routine UI source contract also passed. The actual WinUI history view has not yet been visually exercised in the app.

## Not yet verified for After Me acceptance

When the app restarts with overdue routines, it coalesces missed intervals into one catch-up run after the existing three-minute settle delay; it does not enqueue one run per missed interval. A pending retry is moved to that same time. This behavior now has a persistence/restart contract check. Idempotency for external effects, recovery without duplicate external actions, approval gating, and the synthetic lead-generation-to-CRM scenario remain unverified. A stale in-flight run is still retried after its conversation guard tells the agent to verify prior external actions first; the end-to-end guarantee is not established. Do not send external outreach as part of tests; use synthetic data and a test destination.

## Relevant implementation

- `managed/HeyClicky.Agents/HeyClicky/Agents/Routines/`
- `verification/RoutineSchedulerChecks/`
- `TEST_RESULTS.md`
