# Open Clicky Windows UI Automation Design

## Intent

Give Open Clicky's Codex tasks a working, app-owned Windows application control path when the chat-host computer-use runtime cannot initialize. Standard desktop controls should be discovered and operated through the Windows accessibility tree, similar to browser agents using element references.

## Design

- Bundle the MIT-licensed FlaUI MCP Core at inspected revision `f372899044d6b8ca9f466cb07b146bb6ff7be579` as a self-contained Windows sidecar.
- Add it only to each Open Clicky Codex app-server configuration. Never change global Codex settings or copy credentials.
- Prefer FlaUI UI Automation element refs for ordinary app controls, window discovery, text, and form input. Retain Open Clicky's existing desktop screenshot/mouse/keyboard MCP for visual-only controls, canvas work, annotations, and 3D interactions. Continue to use BrowserSkill for web page content and web actions.
- Keep task actions visible. Instruct Codex to observe after input and request confirmation before sending/posting, purchases, destructive deletion, or account/security changes.
- Preserve the upstream MIT license with the packaged runtime and record the inspected revision.

## Scope

In scope: sidecar build/package, task-scoped MCP registration, active prompt routing, a disposable app interaction smoke, and status documentation.

Out of scope: repairing Codex's separate `@oai/sky` kernel asset writer, replacing screenshot-based canvas control, controlling secure desktop/UAC, or claiming that every Windows application exposes a useful UI Automation tree.

## Success Criteria

1. A Codex app-server started by Open Clicky lists the FlaUI `windows_*` MCP tools without changing global Codex configuration.
2. A disposable WinForms test app can be launched, inspected, acted on by an accessible control reference, and verified by reading its changed label in the same task.
3. The packaged app contains the sidecar and MIT notice; ordinary UIA tasks and visual desktop tasks have distinct prompt routing.
4. Any remaining runtime/UI limitation is documented with its observed error.
