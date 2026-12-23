# Agent Runtime

Updated 2026-11-24. This describes source-level behavior; unverified items are marked.

## Existing native runtime

- `AgentService` starts Codex app-server tasks and maintains task/thread state.
- `ClickyStore` persists employee identities, role text, one-line mission, thread binding, archive state, and prompt/workspace metadata in `clickys.json`.
- Each employee workspace has an `AGENTS.md` plus `output` and `tmp` directories.
- Tasks can reference employees and persist work through Codex threads; app-server smoke and contract checks have passed.
- Routine scheduling and task cancellation have existing implementations and separate checks.

## Chief Agent routing slice

- Every native `AgentService.LaunchAsync` request without a job id is checked by `ChiefAgentRouter` before BrowserSkill task context is added.
- An explicitly named existing employee is selected only when addressed at the start of the message (`ask/tell/message/chat with`, `@name:`); that explicit address overrides a different employee selected in the UI. Without a named address, the current UI selection is retained. Ordinary topic similarity does not assign employees.
- A fully specified request in the form `Create an employee/agent named <name> to <mission>` persists a Clicky employee profile and starts that mission in its employee workspace/thread. Repeating a name reuses the existing employee instead of creating a duplicate.
- This is deterministic first-stage routing, not a general AI planner. It does not yet choose existing skills/workflows by intent, produce multi-agent dependency graphs, configure employee permissions/browser profiles, or expose a visual route explanation.

## After Me gaps

Employee definitions do not yet provide the complete required permissions, assigned skill inventory, bounded resources, or isolated browser environment. Explicit learned memory can be scoped to a matching employee slug during retrieval, while user-wide context remains shared; this is not yet a separate per-agent database or independent permission boundary. Multi-agent dependency graphs and durable structured handoffs are not proven by the current employee store. Direct communication and recovery after restart require end-to-end acceptance coverage.

## Verification

See `TEST_RESULTS.md`. Current contracts verify selected service behavior only; they do not prove the full primary acceptance test.
