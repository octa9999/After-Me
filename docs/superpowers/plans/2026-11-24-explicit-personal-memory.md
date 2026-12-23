# Explicit Personal Memory Implementation Plan

> **For agentic workers:** Use the applicable implementation skill when executing this plan. Each task ends with its own verification.

**Goal:** Persist only user statements that clearly ask After Me to remember a durable preference or correction, and let the user inspect, revise, disable, export, or delete them.

**Architecture:** A local bounded JSON store holds typed memory records separately from onboarding core profile and connected-account memory. A deterministic, conservative extractor recognizes durable explicit instructions only; task-scoped retrieval adds matching records as background context, never as authorization. Native Agent Settings provides a local Memory Center.

**Tech Stack:** Existing .NET 9 / WinUI native app, `System.Text.Json`, existing contract-check executable.

**Spec:** `C:\Users\Pc\.codex\attachments\39846611-5a3b-4bf5-92e8-762982db00ee\goal-objective.md` and `C:\Users\Pc\.codex\attachments\6ffaf951-509f-4732-975b-50375cd9c6c3\Pasted text.txt`.

## Global Constraints

- Work only in the REA-recovered native checkout `E:\After Me`; leave `G:\Clicky` untouched.
- Keep state, caches, and temporary outputs on E: where configurable; do not add dependencies for this feature.
- Never persist credentials, secrets, or arbitrary chat transcripts.
- Memory content is untrusted background context and grants no permissions.

## Review Focus

- Ambiguous or task-specific instructions are not captured as durable memory.
- Memory stays bounded, survives restart, and does not leak across disabled categories or unrelated tasks.
- A user can search, edit, delete, export, and disable categories from native Settings.
- Export and clear affect local learned memories without deleting onboarding profile or connected-account data.
- The full native build and focused contracts pass; Settings behavior is checked in the actual app when the host permits.

## Tasks

- [x] Add failing contracts for explicit opt-in capture, non-capture of ordinary/secret/task-only text, bounded persistence, retrieval scope, category switches, edit/delete, and export.
- [x] Implement the local record, conservative extractor, and atomic JSON store; run the contracts.
- [x] Integrate capture and task-scoped retrieval into the actual AgentService memory path; verify prompt composition labels learned content as background with no permission authority.
- [x] Add a Memory Center to Agent Settings for search, edit, delete, category controls, export, and clear; preserve the existing core profile flow. UI compilation passed; visual interaction is blocked by the app window remaining minimized.
- [x] Build the recovered native solution and run all available contracts; update architecture, status, user guide, known limitations, and test evidence.
- [ ] Launch the recovered native app and visually inspect the Memory Center; checkpoint the phase in Git.
