# Agent S Desktop Control Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Add a bounded Agent S3 multi-step desktop action to HeyClicky using the configured Modal model.

**Architecture:** Agent S3 plans from refreshed desktop screenshots in a local Python sidecar. Its Python output is parsed into a small JSON action protocol; HeyClicky validates and executes those actions with its existing Windows actuator, returning a final screenshot to the calling agent.

**Tech Stack:** C#/.NET 9 Windows app, existing `ClickyScreenActuator`, Python 3.12 `gui-agents` (Apache-2.0), Modal OpenAI-compatible chat completions, standard-library `unittest`.

**Spec:** `docs/superpowers/specs/2026-10-26-agent-s-desktop-control-design.md`

## Global Constraints

- Keep Modal credentials in process environment variables; never place them in command-line arguments or generated configuration.
- Never execute Agent S-generated Python; extract only allowlisted GUI actions and ignore all other statements.
- Use the existing native Windows actuator for clicks, typing, scrolling, and app launch.
- Bound each Agent S task to 8 action rounds and 3 minutes.
- Preserve existing single-action computer-tool behavior.

## Review Focus

- Shell or filesystem code embedded in generated plans must be ignored and never executed; cover with Python unit tests.
- Out-of-screen coordinates and malformed action arguments must be rejected; cover in Python and C# validation checks.
- Modal cold starts and endpoint errors must return a clear tool error without leaving a child process; cover with bounded process handling.
- A multi-step plan must get a fresh screenshot after each native action; cover with live smoke test.
- Missing Agent S runtime must produce a clear unavailable result while native computer actions still work; cover with C# checks.

---

### Task 1: Safe Agent S action protocol

**Files:**
- Create: `resources/BundledResources/AgentS/agent_s_runner.py`
- Create: `verification/AgentSBridgeChecks/test_agent_s_runner.py`
- Copy: upstream `gui_agents/s3` package and Apache-2.0 license into `resources/BundledResources/AgentS/`

**Interfaces:**
- `parse_actions(code: str, width: int, height: int) -> list[dict]`
- Sidecar stdin/stdout use one JSON object per line: input `{task, width, height, screenshot}`; output `{status, actions, error?}`.

- [ ] Write tests for a valid click/type action, blocked shell/eval code, oversized text, and out-of-screen coordinates.
- [ ] Run `python -m unittest verification.AgentSBridgeChecks.test_agent_s_runner`; confirm missing `parse_actions` fails.
- [ ] Implement the parser and one-turn Agent S3 JSON-lines worker; keep code agent disabled.
- [ ] Re-run the Python unit tests.

### Task 2: Native Windows action bridge

**Files:**
- Create: `managed/HeyClicky/HeyClicky/App/Wiring/AgentSDesktopRunner.cs`
- Modify: `managed/HeyClicky/HeyClicky/App/AppHost.cs`
- Modify: `managed/HeyClicky/HeyClicky/App/HeyClicky.csproj`

**Interfaces:**
- `Task<JsonObject> RunAsync(RealStack real, string task, CancellationToken cancellationToken = default)`
- Resolve Python from `HEYCLICKY_AGENT_S_PYTHON`, then `<app base>/AgentSRuntime/Scripts/python.exe`.

- [ ] Add tests/checks for missing Python, invalid action names, and coordinate bounds.
- [ ] Run the focused checks and confirm they fail before the bridge exists.
- [ ] Implement bounded subprocess, Modal environment handoff, screenshot/action loop, and native dispatch through `ClickyScreenActuator`.
- [ ] Build the Windows app.

### Task 3: Agent tool wiring and Windows instructions

**Files:**
- Modify: `managed/HeyClicky.Core/HeyClicky/Core/Browser/ClickyBrowserBridge.cs`
- Modify: `managed/HeyClicky.Agents/HeyClicky/Agents/Runtime/WindowsInstructionAdapter.cs`
- Modify: `verification/OpenRouterLocalChecks/Program.cs`

- [ ] Add `agent_s_task` to the computer action enum and a bounded task argument.
- [ ] Add test assertions for the advertised action and Windows instruction routing.
- [ ] Route `agent_s_task` to the new runner while preserving the current screenshot/click/etc. implementation.
- [ ] Build the verification project and run the non-live checks.

### Task 4: Local packaging and live verification

**Files:**
- Modify: `Build-Recovery.ps1`
- Create: `verification/Install-AgentSRuntime.ps1`
- Modify: `evidence/live-audit-2026-10-26.md`

- [ ] Add a runtime setup script for Python 3.12 and the minimal Agent S dependencies.
- [ ] Ensure recovery packaging places the Agent S module where the C# runner expects it.
- [ ] Run the live Modal test on Notepad using only the fixed unsaved test text; verify fresh screenshots and final visible text.
- [ ] Re-run the app build and relevant local checks; record action limits and results.
