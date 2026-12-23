# Security Model

Updated 2026-11-24. This is an implementation status record, not a security certification.

## Current safeguards and boundaries

- Core profile values are prompt background only and explicitly do not grant permissions.
- Local core memory stores structured profile fields; it does not store transcripts.
- Codex MCP configuration isolation and BrowserSkill MCP approval contracts passed in `OpenClickyContractChecks`.
- Existing browser prompts require confirmation for sensitive browser actions and instruct agents to treat page content as data.
- Native mouse and keyboard actuator actions share a process-wide exclusive lease; a held AI mouse button retains the lease through release. A concurrency check verifies mutual exclusion and cancellation of queued operations. This does not coordinate the separate FlaUI MCP subprocess.
- The user-facing objective requires explicit approval for consequential external actions; the complete approval experience still needs end-to-end verification.

## Gaps

Verify permission scopes at each tool boundary; central emergency stop; durable audit log; prompt-injection handling across files, browser content, and email; credential isolation; employee-specific permissions; task resume/idempotency for external effects; and cancellation races. Security tests must exercise actual tool invocations, not only prompt text.

## Reporting rule

Do not claim unrestricted safe autonomy. Until a behavior is proven at the execution boundary, treat it as unverified and keep sensitive actions approval-gated.
