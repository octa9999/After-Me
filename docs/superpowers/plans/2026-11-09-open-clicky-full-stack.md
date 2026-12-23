# Open Clicky Full-Stack Implementation Plan

> **For agentic workers:** Execute task by task; keep the recovered WinUI notch and task surfaces as the UI baseline.

**Goal:** Adapt the recovered Windows app into Open Clicky with Codex account inference, text-first chat, Brave automation, native desktop control and visual outputs.

**Architecture:** Preserve the recovered .NET 9 WinUI application and replace provider/runtime boundaries behind its current services. Reuse Codex app-server JSON-RPC transport, add a dedicated ChatGPT login/account path without moving OAuth tokens into app storage, and scope browser MCP registration to Open Clicky tasks. Keep Windows UI and control surfaces visible, interruptible, and explicit about screen capture.

**Tech Stack:** .NET 9, WinUI 3, C#, Codex app-server JSON-RPC, BrowserSkill CLI/daemon/Chromium extension, existing Windows desktop and drawing libraries.

**Spec:** User plan in `C:\Users\Pc\.codex\attachments\d4861c7b-1f39-4cd4-a98c-85542be06b5c\Pasted text.txt`.

## Global Constraints

- Keep the existing top-center notch, Home/chat/settings, agent task surfaces, and recovered visual language.
- Use Codex CLI ChatGPT login and Codex-plan quota; do not use OpenRouter, Puter, NVIDIA/Nemotron, or a separate API-key fallback in the active path.
- Do not copy or persist ChatGPT OAuth tokens in Open Clicky.
- Ctrl+Alt opens and focuses text chat; remove microphone, listening, dictation, and spoken-reply controls from the app user flow.
- Install/test Brave first; test Chrome only if Brave fails compatibility checks.
- Capture the screen only after an explicit request, respect secure desktop, and do not add a hidden service or continuous capture.
- Preserve unrelated workspace changes and upstream licenses.

## Review Focus

- Codex login state and unsupported/missing quota data remain clear and never persist credentials.
- Reopening chat after attachment preserves text focus and draft attachments.
- Brave disconnect/restart and tab permission denial are visible and recoverable.
- Stop/pause works while a task is waiting on browser or desktop tools.
- Secure desktop and unavailable GPU use safe refusal/fallback paths.

## Implementation Tasks

### Task 1: Codex account/chat transport

Add a persistent app-server account service over the existing RPC/process primitives; support ChatGPT login, stream/cancel, model list, and rate-limit reads; add fake-server contract checks for each response and disconnect. Wire the service as the active provider and remove local OpenRouter-family selection from app startup and settings.

### Task 2: Text-first notch chat

Keep the recovered notch UI and remove the microphone/voice widgets and spoken-reply toggle from the composer. Make Ctrl+Alt request the notch chat view and composer focus. Add regressions for repeated open/hide/reopen, attachment, typing, and submit.

### Task 3: Brave BrowserSkill

Inspect and pin BrowserSkill upstream in a separate research directory; retain its license files; package Windows CLI/daemon and rebrand extension Open Clicky. Add guided first-run load/enable instructions, automatic local reconnection, task-scoped MCP handoff, visible status, pause/stop, and sensitive-action confirmation. Run compatibility checks in Brave first.

### Task 4: Desktop control and visual outputs

Verify the recovered Windows-native screen/input bridge; require explicit capture, fresh observation after actions, pause/stop, and secure-desktop refusal. Preserve organic 2D annotations; add bounded interactive Three.js-style 3D scene data/view and a fallback when hardware rendering is unavailable. Verify multi-monitor/DPI mapping and alignment.

### Task 5: Open Clicky packaging and status record

Rename app/window/tray/installer/extension labels while preserving the visual layout. Keep tasks running in the visible tray app. Build/package and update recovery parity/status with implemented, partial, and unverified evidence.

## Verification

- Fake Codex app-server contract suite for login, streaming, cancellation, models, quotas/reset, exit/restart, missing fields.
- UI Automation for Ctrl+Alt focus, removed voice affordances, and attachment/reopen typing.
- Extension/daemon reconnection and browser tool suite; installed app tested in Brave only first.
- Windows capture/input, secure desktop refusal, DPI mapping, 2D annotation alignment, 3D interaction/GPU fallback.
- Release solution build and package/startup/tray verification.

## Known evidence gaps at start

The recovered 1.1.3 source has an existing Codex agent harness but its active agent provider is OpenRouter/Modal/Z.AI; it still has voice and dictation UI. The browser bridge is recovered Clicky extension/host code, not BrowserSkill, and prior checks exercised Edge/Chrome fixtures rather than Brave. The first-run notch is responsive; signed-in production and broad pixel/behavior parity remain unverified.
