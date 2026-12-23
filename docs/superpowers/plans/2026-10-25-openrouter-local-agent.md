# Local OpenRouter Agent Mode Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Let the recovered HeyClicky desktop agent run locally through a user-provided OpenRouter key without requiring the original worker login or lease service, while retaining app history, schedules, and browser MCP tools.

**Architecture:** Add an explicit opt-in local provider mode configured from process environment. The app-server keeps using its current Codex protocol, but receives an OpenRouter-compatible Responses API provider and the local key. In local mode, skip worker token, usage lease, and lease polling calls; keep the existing task state, runtime, MCP, and scheduler pathways. Keep the mode off by default and never store credentials in source or project config.

**Tech Stack:** C#/.NET 9, existing Codex app-server, OpenRouter Responses API, current browser MCP endpoint, console verification harnesses.

**Spec:** Active user goal in this conversation; login verification is explicitly excluded.

## Global Constraints

- The mode must be opt-in and default behavior must remain unchanged.
- Read the API key only from `OPENROUTER_API_KEY`; never log or persist it.
- The default model must be a free OpenRouter model that supports agentic tool calls and the Responses API, overridable by environment.
- Browser access must continue through the existing app MCP endpoint and permissions model.
- No real social actions are part of automated verification.

## Review Focus

- Missing or blank key must fail locally with an actionable message and must not call worker endpoints.
- Failed/429 model responses must surface as failed tasks and release scheduler/task state.
- Existing authenticated mode must keep using worker leases and the current Clicky proxy.
- Browser MCP URL/token must still reach the local Codex app-server under the OpenRouter provider.
- API key must not appear in logs, persisted config, task records, or crash output.

---

### Task 1: Provider configuration

**Files:**
- Modify: `managed/HeyClicky.Agents/HeyClicky/Agents/AgentRuntimeOptions.cs`
- Modify: `managed/HeyClicky.Agents/HeyClicky/Agents/Runtime/CodexHomeManager.cs`
- Test: `verification/OpenRouterLocalChecks/Program.cs`

**Interfaces:**
- Add `UseOpenRouter`, `OpenRouterApiKey`, `OpenRouterBaseUrl`, and `OpenRouterModel` options sourced from environment.
- Provider TOML must use `wire_api = "responses"`, `base_url = "https://openrouter.ai/api/v1"`, and `env_key = "OPENAI_API_KEY"` when enabled.

- [ ] Add failing checks for opt-in/default provider config and secret omission from TOML.
- [ ] Run the checks and confirm they fail for the missing configuration branch.
- [ ] Implement provider selection and model override.
- [ ] Run focused checks and the existing release build.

### Task 2: Local launch path

**Files:**
- Modify: `managed/HeyClicky.Agents/HeyClicky/Agents/AgentService.cs`
- Modify: `managed/HeyClicky.Agents/HeyClicky/Agents/Runtime/CodexSession.cs` only if API-key login needs provider-aware handling.
- Test: `verification/OpenRouterLocalChecks/Program.cs`

**Interfaces:**
- `EnsureRuntimeReadyAsync` must select the local API key without retrieving a Supabase token in OpenRouter mode.
- `RunTurnAsync` must omit `RecordAgentLaunchAsync`, lease polling, and completion calls in local mode; existing task tracking and browser MCP setup remain enabled.

- [ ] Add failing checks proving local mode launches without calling the worker API and authenticated mode still records a lease.
- [ ] Run focused checks and confirm expected failures.
- [ ] Implement the opt-in local branch while preserving default backend behavior.
- [ ] Run focused checks, full harness checks, and Release build.

### Task 3: Live mock-provider verification

**Files:**
- Modify: `verification/OpenRouterLocalChecks/Program.cs`
- Modify: `README.md`
- Modify: `RECOVERY_PARITY.md`

- [ ] Serve a local Responses API mock and validate Codex app-server initialization, tool call, MCP browser operation, response completion, key redaction, and 429 error propagation.
- [ ] Launch the recovered app in isolated data with the opt-in provider and confirm task status/history from the running UI or app service.
- [ ] Record exactly which features were exercised and any remaining platform/runtime parity gaps.
