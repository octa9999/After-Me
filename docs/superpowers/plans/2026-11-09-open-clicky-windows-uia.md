# Open Clicky Windows UI Automation Implementation Plan

> **For agentic workers:** Use this plan task by task; verify the real MCP round trip on the disposable test app before claiming desktop UIA works.

**Goal:** Give Open Clicky's Codex app-server a packaged Windows UI Automation MCP path independent of the chat-host computer-use runtime.

**Architecture:** Bundle a self-contained build of the pinned FlaUI MCP Core sidecar. Add it as a task-scoped Codex MCP server, route accessible desktop controls to it, and retain Open Clicky's existing screenshot/input bridge for visual-only work.

**Tech Stack:** .NET 8/9, FlaUI Core/UIA3, Codex app-server stdio MCP, existing WinUI/.NET 9 desktop app.

**Spec:** `docs/superpowers/specs/2026-11-09-open-clicky-windows-uia-design.md`

## Global Constraints

- Do not modify global Codex config or authentication.
- Keep BrowserSkill as the website automation route.
- Keep screen capture explicit and task-scoped; no hidden service or always-on capture.
- Retain the upstream MIT license and pin the source revision.
- Preserve existing app UI and direct screenshot/mouse/keyboard actions for canvas, drawing, and 3D.

## Review Focus

- Sidecar missing after install: Codex must omit the unavailable MCP cleanly and log why.
- Stale or ambiguous accessibility references: require a fresh snapshot before acting.
- UIA provider hangs: calls must be bounded by the wrapper's cancellation/timeout behavior.
- Sensitive action routing: prompt must still require final confirmation.
- Custom canvas controls: prompt must route them to screenshot-based desktop control.

---

### Task 1: Build and bundle the Windows MCP sidecar

**Files:**
- Create: `verification/Build-FlaUIWindowsMcp.ps1`
- Modify: `managed/HeyClicky/HeyClicky.csproj`
- Modify: `Build-Recovery.ps1`
- Modify: `Run-Recovered.ps1`
- Source: `verification/research/FlaUI-MCP-Core` at the pinned revision

- [ ] Publish the upstream MCP server self-contained for `win-x64` into `resources/WindowsAutomationRuntime` and add the upstream MIT notice.
- [ ] Include the published files in app output and recovered install staging.
- [ ] Check build output contains `WindowsAutomationRuntime/FlaUI.Mcp.exe`.

### Task 2: Register and route task-scoped Windows UIA tools

**Files:**
- Create: `managed/HeyClicky.Agents/HeyClicky/Agents/Runtime/WindowsAutomationMcpConfiguration.cs`
- Modify: `managed/HeyClicky.Agents/HeyClicky/Agents/AgentService.cs`
- Modify: `managed/HeyClicky.Agents/HeyClicky/Agents/Turns/TurnPromptBuilder.cs`
- Modify: `managed/HeyClicky.Agents/HeyClicky/Agents/Runtime/WindowsInstructionAdapter.cs`
- Modify: `resources/BundledResources/clicky-model-instructions.md`
- Test: `verification/OpenClickyContractChecks/Program.cs`

- [ ] Add a failing contract for per-app MCP configuration and distinct UIA versus visual/browser routing.
- [ ] Run the contract and confirm the expected red failure.
- [ ] Add the sidecar MCP config only when the bundled executable exists; do not persist it to user config.
- [ ] Route normal app controls to `open_clicky_windows` and visual/canvas actions to `open_clicky_desktop`.
- [ ] Run the contract and verify it passes.

### Task 3: Verify the real Codex-to-Windows action loop

**Files:**
- Create: `verification/codex-windows-uia-roundtrip-smoke.cjs`
- Create: `verification/codex-windows-uia-roundtrip-smoke.log`
- Modify: `managed/HeyClicky/Properties/AssemblyInfo.cs`
- Modify: `docs/OPEN_CLICKY_STATUS.md`

- [ ] Launch only the disposable upstream WinForms test app through the MCP server.
- [ ] In one Codex task, inspect the accessible tree, invoke its harmless button, verify the updated label, then close the disposable app.
- [ ] Build and package the new app version; verify the sidecar and license are present.
- [ ] Report the result and retain the exact `@oai/sky` initialization error as a separate host limitation if it remains.
