# Agent S Desktop Control Design

## Goal

Give HeyClicky a reliable multi-step Windows desktop-control option by using Agent S3 for planning while retaining HeyClicky's existing screenshot capture and native Windows input layer.

## Current behavior

- HeyClicky's `computer` MCP tool already supports screenshots, clicks, typing, keypresses, scrolling, app launch, drag, and screen annotations.
- A live Modal run confirmed screenshot reading and cursor movement. A longer task opened Notepad, then the planner stopped before the remaining requested steps.
- Agent S3 can connect to the user's OpenAI-compatible Modal chat-completions endpoint and produces a sequence of GUI actions across repeated screenshot/plan turns.
- The upstream CLI directly executes generated Python, including shell-command fallbacks. HeyClicky must not execute those code strings.

## Design

Add a `computer` action named `agent_s_task` for multi-step desktop work. The local Agent S3 sidecar receives the task and a screenshot, returns structured actions extracted from its generated plan, then waits for the next screenshot. HeyClicky's C# host validates each action again and performs it through `ClickyScreenActuator`; it returns the final screenshot and action summary to the current agent turn.

The sidecar uses the configured Modal URL, model, and API key from process environment variables. Credentials never appear in command-line arguments or persistent config. The local Python runtime is resolved from `HEYCLICKY_AGENT_S_PYTHON` or the app's `AgentSRuntime` folder. Agent S3's local code agent stays disabled.

The parser extracts only a small, explicit set of `pyautogui` action calls and literal arguments. It ignores generated imports, shell, filesystem, network, evaluation, and all other Python statements; no generated code is executed. The C# host independently validates action names, coordinates, text sizes, key chords, and step limits before native input.

## Completion criteria

- The tool schema offers `agent_s_task` with a task string.
- The sidecar can plan multiple steps against refreshed screenshots using the existing Modal model.
- No model-generated Python or shell code is executed.
- A bounded live Modal test can open Notepad, replace its buffer with a fixed test sentence, and verify the final screenshot.
- Existing single-step native desktop controls and the local app build remain intact.

## Out of scope

- Enabling Agent S3's arbitrary local code agent.
- Replacing HeyClicky's browser extension or native desktop actuator.
- Multi-monitor Agent S3 control; the sidecar targets the display used by the existing desktop capture flow.
- Publishing, sending, purchasing, deleting, or credential entry during the smoke test.
