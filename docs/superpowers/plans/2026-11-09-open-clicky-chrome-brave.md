# Open Clicky Chrome and Brave Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Make the BrowserSkill extension straightforward to install in Chrome or Brave, route tasks to the requested connected profile, and preserve the existing session and daily-routine behavior.

**Architecture:** Keep BrowserSkill as the only browser engine. Extend its runtime status model with stable browser instance IDs and profile labels, supply connected profiles and the saved default to task instructions, and use BrowserSkill's per-session browser selector for routing. Add Chrome/Brave setup controls and a stable Desktop copy of the existing extension package. Preserve existing Codex-thread and routine storage rather than adding duplicate persistence systems.

**Tech Stack:** C#/.NET 9 WinUI app, BrowserSkill 0.4.x extension/daemon, Codex app-server MCP, PowerShell packaging.

**Spec:** `docs/superpowers/specs/2026-11-09-open-clicky-chrome-brave-design.md`

## Global Constraints

- Use the existing IG Growth source at `G:\ig-growth\recovery\HeyClicky-1.1.3`.
- Preserve BrowserSkill local pairing and verification behavior; never mark an unverified browser as verified.
- Keep BrowserSkill as the single browser automation path; do not create a duplicate Chrome engine.
- Extension installation is a one-time user action through Chrome/Brave's Load unpacked flow.
- Daily routines run while the PC is awake and Open Clicky is running; do not add a hidden service or always-on screen capture.
- Do not overwrite unrelated workspace changes or delete user files in the Desktop extension folder.

## Review Focus

- Two connected browser profiles have identical Chromium browser names: route by stable instance ID and profile label, not browser name alone.
- A requested browser is offline: explain the unavailable profile and avoid silently using another signed-in account.
- The Desktop extension folder already contains user-added files: update packaged files without mirroring deletion.
- Open Clicky restarts while browser tasks are active: preserve conversation/history and do not claim interrupted browser actions resumed.
- Existing routines are paused, overdue, or scheduled while the PC sleeps: preserve scheduler behavior and show its awake/open requirement.

---

### Task 1: Browser profile identity and task routing

**Files:**
- Modify: `managed/HeyClicky.Agents/HeyClicky/Agents/BrowserSkillDaemonSupervisor.cs`
- Modify: `managed/HeyClicky.Agents/HeyClicky/Agents/AgentService.cs`
- Modify: `managed/HeyClicky.Agents/HeyClicky/Agents/Turns/TurnPromptBuilder.cs`
- Create: `managed/HeyClicky.Agents/HeyClicky/Agents/BrowserSkillPreferences.cs`
- Modify: `resources/BundledResources/skills/clicky-browser/SKILL.md`
- Test: existing browser runtime/agent verification project; add a focused check for instance-ID parsing and requested-profile instruction if the project has a suitable test harness.

**Interfaces:**
- Produces `BrowserSkillProfile(string InstanceId, string BrowserName, string BrowserVersion, string ExtensionVersion, string Label, bool Unresponsive)` and a profile list on `BrowserSkillRuntimeStatus`.
- Produces `BrowserSkillPreferences` with persisted per-instance aliases and a preferred instance ID; settings and task routing use these shared accessors.
- Supplies connected profiles plus optional preferred instance ID to the task prompt.
- Tasks name a browser by Chrome/Brave or profile label; BrowserSkill `bsk_session` starts with the matching `instance_id`.

- [ ] **Step 1: Add failing checks** for status JSON profile ID/label parsing and task instructions selecting explicit Chrome/Brave IDs.
- [ ] **Step 2: Run the focused checks** and confirm they fail for missing profile identity/routing behavior.
- [ ] **Step 3: Parse and preserve BrowserSkill profile IDs and labels** in runtime status; keep a human-readable status for settings.
- [ ] **Step 4: Inject browser-selection guidance into both task prompt variants.** Explicit requests win; one connected profile is the default; otherwise use the saved preferred profile or ask only when multiple candidates remain ambiguous. Keep the selected profile stable for follow-ups.
- [ ] **Step 5: Run the focused checks** and confirm the profile-selection cases pass.

### Task 2: Chrome/Brave setup and Desktop extension folder

**Files:**
- Modify: `managed/HeyClicky/HeyClicky/App/Browser/OpenClickyBrowserSetup.cs`
- Modify: `managed/HeyClicky/HeyClicky/App/Settings/SettingsContent.cs`
- Modify: `managed/HeyClicky/HeyClicky/App/AppHost.cs` (startup copy of extension package if the app lifecycle is the safest place)
- Modify: `managed/HeyClicky/HeyClicky.csproj` only if package resources need explicit copy metadata.
- Create/update: Desktop `Open Clicky Browser Extension` folder and `INSTALL.txt` from the packaged extension without deleting user-added files.
- Test: focused setup path and status checks in the existing settings/browser verification harness.

**Interfaces:**
- `OpenClickyBrowserSetup` exposes Chrome/Brave extension-page launchers and a safe, repeatable Desktop package updater.
- Settings displays the connected profile list, browser-specific setup buttons, package path, per-profile Chrome/Brave alias, and default profile selector.

- [ ] **Step 1: Add failing checks** for Chrome/Brave extension URLs, Desktop package path, and existing-file preservation.
- [ ] **Step 2: Run the focused checks** and confirm they fail for missing Chrome setup/Desktop distribution.
- [ ] **Step 3: Add Chrome detection and extension-page launch support** alongside Brave support.
- [ ] **Step 4: Copy the packaged extension to Desktop** on startup/setup, overwriting packaged filenames but never deleting unknown files; provide an install guide.
- [ ] **Step 5: Update the settings card** with Chrome and Brave setup buttons, live connected profiles, and a persistent default-profile selector.
- [ ] **Step 6: Run focused UI/setup checks** and verify both extension URLs plus safe package refresh.

### Task 3: Persistence and routine continuity

**Files:**
- Modify only if needed: `managed/HeyClicky.Agents/HeyClicky/Agents/Routines/RoutineScheduler.cs`, `managed/HeyClicky.Agents/HeyClicky/Agents/AgentService.cs`, and the existing routines/settings view.
- Test: existing `verification/HeyClicky-RoutineSchedulerChecks` and thread-resume checks.

**Interfaces:**
- Reuse existing routine persistence and Codex thread resume contracts. Do not create a second scheduler or migrate current user data.
- Keep a selected browser instance attached to its active task/follow-up; after a full app exit, resume the conversation with a fresh browser session on the same profile where possible.

- [ ] **Step 1: Add or identify checks** proving routine schedule load/save and browser-profile retention through task follow-up.
- [ ] **Step 2: Run those checks** to establish current behavior.
- [ ] **Step 3: Add only missing profile/thread persistence**; leave the existing scheduler implementation intact when it already satisfies the acceptance checks.
- [ ] **Step 4: Run routine and resume checks**; document that live actions cannot resume after an application crash or explicit exit.

### Task 4: Build, package, and runtime verification

**Files:**
- Build: `managed/HeyClicky/HeyClicky.csproj`
- Deploy: `G:\Apps\OpenClicky\current`
- Verify: Desktop shortcut and BrowserSkill daemon status.

- [ ] **Step 1: Run all relevant focused verification projects** from Tasks 1–3.
- [ ] **Step 2: Build the Windows app** in Release x64 and confirm 0 errors.
- [ ] **Step 3: Update the installed app without deleting user data** and launch it from the Desktop shortcut.
- [ ] **Step 4: Verify BrowserSkill shows the connected Chrome/Brave instances and routine definitions remain present after restart.**
- [ ] **Step 5: Verify the Desktop extension folder is loadable and its manifest/runtime files match the packaged app.**

## Acceptance criteria

- Chrome and Brave both have setup actions in Open Clicky settings.
- The extension is available in a stable Desktop folder for Load unpacked.
- When both browsers are connected, a task saying “use Chrome” or “use Brave” selects the corresponding stable profile ID; when only one is connected, it selects it automatically.
- Follow-up turns stay on the chosen browser unless the user explicitly changes it.
- Existing Codex threads and daily routines remain durable and visible; routines run with the app open and PC awake.
- Pairing warnings remain honest and optional local pairing is never bypassed.
