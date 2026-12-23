# Tauri-to-Notch Feature Reconciliation

**Goal:** Ensure features implemented in the Tauri prototype are available in the main IG Growth notch app, using native WinUI/runtime code.

**Architecture:** Keep `G:\ig-growth\recovery\HeyClicky-1.1.3` as the product source of truth. Tauri IPC/React components are reference behavior only. Reuse current WinUI services, overlays, agent task events, and notch/workbench UI; do not replace the notch shell or disturb the Tauri workspace.

**Scope:** Reconcile Codex/account/model/usage, browser connection and visible actions, routines, work files, desktop control/activity overlay, 2D/3D output, chat composer, and full report behavior.

## Native equivalents already present

- Codex app-server/account/model and usage ledger.
- BrowserSkill setup, daemon supervisor, task-scoped MCP, browser activity UI, Brave/Chrome extension setup.
- Persistent routines, schedule UI, and task continuation.
- Native work files panel with bounded create/read/edit/preview/script execution.
- Explicit desktop MCP/screen capture, drawings, and interactive 3D.
- Chat and full-response viewer.

## Remaining implementation work

1. [x] Wire the existing `DesktopControlActivity` classifier to active agent tool events and show a non-activating, click-through, screen-excluded gradient border on the current display while desktop control is active. Hide it when the corresponding tool completes or task stops.
2. [ ] Investigate and fix the installed notch app crash observed after opening a full report. Trace the button to the WinUI reply surface and verify against WER evidence before modifying code.
3. [x] Build, replace the desktop shortcut target with the latest native build, launch the notch app, and update `docs/OPEN_CLICKY_STATUS.md`. Preserve the existing Tauri source and all unrelated workspace edits.

## Verification

- Compile the Windows Release build.
- [x] Compile the Windows Release build (0 errors; existing compiler and PRI warnings remain).
- [ ] Confirm the app remains responsive while opening a full report. The report control was found by UI Automation, but the focus request was denied because ChatGPT was foreground; no click was sent and this remains unverified.
- [ ] Confirm desktop activity shows the edge glow during a desktop tool step and removes it on completion; browser-only activity must not show the PC glow. Runtime UI interaction is still unverified.
- [x] Installed and launched the rebuilt native notch app from `G:\Apps\OpenClicky\current`; the process responded and startup completed.
- [x] Deployed the pinned 0.4.3 Open Clicky extension into the app and Desktop extension folders (79 files each). Desktop refresh now stages a complete mirror and retains the prior folder as a timestamped backup, avoiding stale files.
