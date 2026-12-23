# Windows UI Automation Work Ledger

- Kept work in the existing recovery checkout because its parent repository contains unrelated user changes and creating a clean isolated checkout would omit earlier Open Clicky implementation work.
- Pinned and inspected `eugman/FlaUI-MCP-Core` at `f372899044d6b8ca9f466cb07b146bb6ff7be579`; source and license are retained under `verification/research/FlaUI-MCP-Core`.
- Built and bundled the self-contained x64 sidecar with its MIT notice.
- Contract check now requires the task-scoped server, strict initialization, and 15-second tool catalog startup grace.
- Live app-server test passed against a disposable WinForms UI: launch, tree snapshot, button action, fresh snapshot (`Click count: 1`), close, and post-close window check. The MCP test allowlist limited actions to the fixture process.
- Remaining direct UI QA: screen pointer/keyboard bridge, Ctrl+Alt composer focus, 2D annotation alignment, and visible 3D interactions. The separate Computer Use host fails before script execution with a kernel-assets path error.
