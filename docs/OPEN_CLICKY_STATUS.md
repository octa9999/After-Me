# Open Clicky implementation status

Updated: 2026-11-10

## Tauri-to-notch reconciliation

### Latest native build and deployment

- The product/source of truth remains the IG Growth notch app at `G:\ig-growth\recovery\HeyClicky-1.1.3`. The separate purple Tauri prototype was left intact; its behavior was reconciled into native WinUI services and notch UI.
- Existing native equivalents cover Codex account/model/usage, chat and reports, BrowserSkill connection, routines, work files, screen/desktop control, 2D annotations, and interactive 3D. Added the missing desktop-control edge glow, wired to active desktop tool events. The overlay is click-through and excluded from screen capture.
- Ported the generated Open Clicky Browser extension bundle from the Tauri resources into the WinUI package, retaining the BrowserSkill license. It is pinned to upstream `9084a36e138ee0c2c0d78fa9b4e64bff9d397c65`, extension version 0.4.3, and contains 79 files.
- Desktop extension refresh now deploys a complete staged mirror rather than copy-overwriting old files; the previous Desktop folder is retained as a timestamped backup. After launch, both the installed extension and Desktop extension folder contained 79 files.
- Release build succeeded with 0 errors (2,329 existing compiler/resource warnings). Installed the rebuilt WinUI binaries and extension at `G:\Apps\OpenClicky\current`, then launched it. The new process responded and startup completed. The Desktop shortcut still points to this notch app; the purple Tauri app is not its target.
- Full-report UI remains unverified. The UI Automation tool found the “Full report” control, but refused focus because ChatGPT was foreground; no click was sent. Earlier WER evidence had no minidump or managed stack, so the previous full-report crash is not marked fixed.
- Desktop glow live behavior (appear during a desktop tool step and disappear afterward), chat interaction, extension pairing, and full-report responsiveness still need direct UI verification. Build/install/startup evidence is not a substitute for those runtime checks.

The notch WinUI app is the installed product and remains the source of truth. Tauri's React components are not copied into it because they depend on Tauri IPC and a separate shell. Equivalent native paths already exist for Codex chat/account/model selection (`AppHost` and the agent service), BrowserSkill lifecycle (`BrowserSkillDaemonSupervisor`), work results and inline documents (`WorkNotchUpdates`, the agent artifact rail, and `NotchDocumentViewer`), recurring routines (`AgentsInkNoteHost` and the routine service), desktop UI/screen control (task-scoped FlaUI and desktop MCP), and 2D/3D output (native drawing/overlay windows and the 3D renderer). The persistent per-turn usage ledger is wired in the native `AppHost`.

Ported the remaining Tauri runtime behavior into the native product: the desktop-control tool lifecycle now drives a click-through, screenshot-excluded, pulsing edge glow on the display under the pointer, and the Tauri-built Open Clicky extension bundle (0.4.3, from the same pinned BrowserSkill commit) is staged in the WinUI resource tree. This carries over its cursor-and-step explanation and purple `Open Clicky task` tab grouping without introducing a second app window or Tauri runtime. The extension's generated bundle includes the upstream BrowserSkill license notice.

The Tauri-only standalone file workbench is now implemented as a native panel in the notch app. From an agent artifact, **Toggle work files** opens a workspace-scoped file list and editor with create, save, refresh, preview, and confirmed script execution. The workspace service bounds file count, depth, and text size; prevents path traversal and linked-file access; and never overwrites during creation. HTML preview is isolated with scripts, navigation, and network disabled. Script execution is limited to `.ps1`, `.py`, and `.js`, requires an in-app confirmation, caps runtime/output, and can be stopped. This is a native implementation of the Tauri workflow, not a direct copy of its React/Tauri UI.

This Windows project is based on the recovered HeyClicky 1.1.3 .NET source at `recovery/HeyClicky-1.1.3`. Its existing notch, chat, home, task, settings, 2D drawing, and interactive 3D scenes remain the UI foundation. This is a reconstruction from the recovered artifact, not a claim that HeyClicky's private source was reproduced exactly.

The desktop edge glow is compiled into the native app. Build completed on 2026-11-10 with zero errors (the recovered WinUI tree reports approximately 5,980 existing warnings). The full-report viewer's earlier WER crash is not marked fixed until it is reproduced or cleared in an installed-app interaction; the available WER report contains no minidump or managed stack.

## Implemented

- Open Clicky app/tray branding and the packaged Open Clicky browser extension branding.
- Rebranded executable metadata (`Open Clicky`) and removed the recovered vendor's analytics/crash-reporting credentials, local project path, and updater feed from the Open Clicky build.
- Codex CLI app-server integration using the existing ChatGPT login, with account state, model discovery/selection, and rate-limit usage/reset data surfaced in Settings. Per-app server configuration is used; global Codex configuration and OAuth tokens are not copied.
- Completed Codex turns now write input, cached-input, output, model, reasoning level, and timestamp to a local rolling ledger (`agent-turn-usage.json`, maximum 500 turns). The ledger stores usage metadata only, not prompts, responses, or credentials; duplicate completion events are ignored.
- Ctrl+Alt text-first chat shortcut, focus handling, default shortcut migration, and removal of the voice/listening composer surface. Former voice, microphone, and dictation settings routes resolve to the account page.
- Voice input is disabled at the runtime boundary: app startup uses a fail-closed microphone implementation, does not prewarm the realtime audio connection, ignores recovered push-to-talk/dictation shortcuts, migrates old spoken-response and local-dictation preferences off, removes the microphone permission row, and clicking the detached cursor opens text chat.
- Neither the text composer nor task follow-up composer retains the recovered microphone or spoken-reply/read-aloud controls; a regression contract covers both surfaces.
- First-run onboarding, app hover readiness, and background-agent readiness no longer depend on microphone permission; onboarding requests only screen capture and directs users to text chat.
- The disabled Faster-Whisper voice runtime is no longer included in the app project content or in the packaged release. The archive-level contract checks both `.nupkg` and portable ZIP entries to prevent voice-runtime payloads from returning.
- BrowserSkill CLI MCP configuration scoped to Open Clicky, plus a first-run Brave setup button that opens `brave://extensions` and explains the one-time Load unpacked step.
- Browser setup now includes Chrome and Brave extension pages, live profile labels, persisted aliases and a preferred browser, plus a Desktop copy of the unpacked extension with installation steps.
- BrowserSkill monitoring now recovers a disappeared daemon even when Open Clicky originally adopted a daemon started by another process; failed restarts are retried.
- BrowserSkill is launched with a 24-hour session idle timeout (upstream default is 5 minutes). On startup, Open Clicky replaces a pre-existing daemon so the longer timeout applies immediately; this prevents the Agent Window/session from expiring during long desktop or shell phases.
- Browser task instructions favor a single `bsk_plan` for safe, already-decided action sequences, page-condition waits instead of fixed sleeps, and no redundant sync after a synchronized tool result.
- BrowserSkill daemon is now owned by the Open Clicky app lifetime: it starts before Codex MCP use, reports daemon/browser status in Settings, and stops when the app exits.
- A loopback desktop MCP bridge for explicit screen capture and computer actions, with fresh observations after actions and confirmation instructions for sensitive actions.
- Bundled pinned FlaUI MCP Core for task-scoped Windows app control through UI Automation; conventional accessible controls are handled separately from screen pixels and browser pages.
- Existing recovered 2D annotation and local interactive 3D scene components retained. Routine help now directs users to typed chat; the extra developer-only Claude/DeepSeek model picker was removed.
- The app now uses a distinct `OpenClicky` single-instance identity, preventing collisions with the still-installed legacy HeyClicky build.
- The saved daily Oron Studio routine now uses the user's targeted-outreach brief and `<configured outreach address>` as its business contact address. It remains scheduled once per day; outbound email requires an authorized mail integration, and the routine directs Clicky to prepare a draft if none is connected.
- Contract checks for the app-specific instance identity, Codex defaults, text-first hotkey migration, and voice removal.
- Codex app-server process startup uses `ProcessStartInfo.ArgumentList` exclusively, preventing the .NET `Arguments`/`ArgumentList` conflict that blocked chat and account actions.
- Native Work files panel added to the artifact document view, with workspace-scoped list/edit/create/save/preview and confirmed script-run/stop actions.

## Verified

- Full recovered .NET solution Release build completed successfully with zero errors (the decompiled project emits many pre-existing compiler warnings).
- Open Clicky contract harness passed.
- Fresh x64 Release build on 2026-11-10 succeeded with 0 warnings and 0 errors. The full `OpenClickyContractChecks` harness passed, including workspace file safety/editing, approved script execution, output bounding, timeout, and rejection checks.
- Deployed the rebuilt `HeyClicky.exe`, `HeyClicky.dll`, and `HeyClicky.Core.dll` to `G:\Apps\OpenClicky\current`; each SHA-256 matches the verified Release output. Rollback copies are in `G:\Apps\OpenClicky\rollback-workbench-20261110`. The Desktop shortcut still targets the G: notch app.
- Relaunched the G: notch app; the process responds and reports `Open Clicky Agents`. Direct UI inspection remains unverified: the window is minimized and Computer Use reports it cannot read the minimized window state. The source-level workbench contract and build pass, but visible create/edit/preview/run interaction still needs a live UI session.
- Added regression coverage for the disabled microphone, no physical capture or realtime-audio prewarm in app startup, voice shortcut suppression, detached-cursor-to-chat behavior, retired voice settings routes, no microphone setting row, and clearing saved voice preferences; these checks passed.
- Codex live app-server turn smoke passed through the installed ChatGPT-authenticated Codex CLI using an ephemeral, read-only thread; the app server returned the expected response and shut down cleanly.
- Codex app-server probe against the installed ChatGPT-authenticated Codex CLI succeeded for initialization, account/read, rateLimits/read, and model/list. Model names and usage values are fetched live, not hard-coded.
- Latest live Codex app-server probe returned account and quota shapes, three available models, and a primary reset timestamp.
- One-shot Windows screen capture check passed on the attached 1920×1080 display using Desktop Duplication; captured image data was not saved.
- New three.js kernel check built a valid mesh (1,764 vertices and 1,764 indices), verified index/normal validity and recipe caching, and confirmed unsupported shapes fail closed.
- Focused contract, drawing-kernel, and one-shot screen-capture checks were rerun: all three passed. The BrowserSkill daemon test reported `bsk 0.4.2` and a clean disconnected-browser state.
- The final `Build-Recovery.ps1` Release validation passed with 2,280 pre-existing decompiler/compiler warnings and zero errors; it verified the self-contained app output, Agent S runtime, 29 WinUI activation-context files, and browser-host output.
- The signed-off Release output was packaged as a per-user Velopack installer and installed to `%LocalAppData%\OpenClicky`; the Desktop and Start Menu `Open Clicky` shortcuts now target the installed rebuilt app. The installed executable reports Product/FileDescription `Open Clicky` (1.1.3.0). Installer is unsigned; SHA-256: `EDC504BD276E0D07D81260FF25B0A13103E7AA4C828A967EF278385613FBB6EC`.
- The rebuilt executable reports Product and FileDescription as `Open Clicky` (version 1.1.3.0). This full decompiled build emitted 2,280 existing warnings and zero errors.
- BrowserSkill's inspected source builds its extension; the packaged manifest, action title, upstream license, and notices identify Open Clicky.
- Chrome/Brave BrowserSkill profile routing contract passed, including exact profile IDs, saved aliases/defaults, recovery after an adopted daemon disappears, and the 24-hour session timeout. Release build passed with 0 errors (5,964 existing warnings).
- For the reported browser window disappearing while an agent was still working, logs showed an extension disconnect without a Chrome crash record; BrowserSkill's 5-minute idle-session default was not overridden. Updated the daemon timeout and its startup migration. Rebuilt and deployed to `G:\Apps\OpenClicky\current`; the installed app launched and the daemon command line verified `--session-idle 24h --daemon-idle 24h`.
- Fast browser workflow contract passed after a verified failing check. The current Codex effort is already `low`; no unsupported lower effort is forced.
- Speed-guidance Release build passed with 0 errors (717 incremental warnings), was deployed to `G:\Apps\OpenClicky\current`, and the new process remained running.
- Latest release was copied into `G:\Apps\OpenClicky\current`, hash-checked against the build, and launched from the Desktop shortcut. The Desktop extension folder was refreshed and its manifest hash matches the packaged source.
- BrowserSkill daemon remains running after launch, but currently reports zero connected browsers and zero sessions. Live Chrome setup, simultaneous Chrome/Brave routing, and task continuation across profile switches are not verified in this session.
- C: currently reports 0 bytes free. This may add latency to Windows temporary files and prevent Open Clicky preferences from saving; freeing space needs a separate safe review of the user's files.
- Extension TypeScript check and production WXT build passed. Its full test run reported 3,808 passed and 453 skipped, with 3 timeout failures at the default 5-second limit; rerunning those cases and nearby popup/daemon tests with a 20-second timeout passed (106 passed, 1 skipped across 5 files).
- BrowserSkill Windows x64 CLI source build completed as `bsk 0.4.2`. MCP initialize and `tools/list` passed against the bundled Release output, which listed all seven BrowserSkill tools.
- App-owned BrowserSkill daemon startup and clean shutdown passed against `bsk 0.4.2` using an isolated temporary home.
- A real `bsk 0.4.2` foreground daemon ran under a supervised process and returned valid status on loopback. The disposable QA daemon was stopped afterward. The standalone daemon auto-start path fails under the current host Job Object, while Open Clicky's supervisor correctly uses BrowserSkill's foreground mode.
- Full Release build completed with 2,311 existing decompiler/compiler warnings and zero errors. The installed artifact reports Open Clicky 1.1.5.0.
- Velopack 1.2.158 package `artifacts/OpenClicky-1.1.5-voice-free` passed archive inspection: 0 `speech-runtime`/`faster-whisper` entries in the full package and portable ZIP. It was installed to `G:\Apps\OpenClicky`; Desktop and Start Menu shortcuts both target the installed 1.1.5 executable. The package includes the BrowserSkill CLI, Open Clicky extension, and Agent S runtime. Installer is unsigned; SHA-256: `46691213893193053468E85C0105E5466AE21D25376CC6B3C60C7EC2F63ABA0D`.
- Final installed-build contract (including voice-free archive, daemon startup/recovery), drawing-kernel, and explicit screen-capture checks all passed. Contract coverage started and stopped the installed BrowserSkill daemon successfully (`bsk 0.4.2`). Browser preview task scoping/routing check also passed.
- The BrowserSkill supervisor recovery contract also passed: after the test killed its own daemon, the supervisor restored service under a new PID. No extension/browser was attached during that isolated daemon-only recovery check.
- Open Clicky 1.1.8.0 was built, packaged, and installed at `G:\Apps\OpenClicky`. The package archives contain 10,111 (`.nupkg`) and 10,108 (portable ZIP) entries, with no `speech-runtime`/`faster-whisper` payload. The packaged extension manifest is `Open Clicky Browser` 0.4.3; the bundled `bsk.exe` is present. Installer SHA-256: `E3B27566499C66404BA535D9F371EA35BDF66196BF9CB55A385726C4864E4C25`.
- Following live QA, Open Clicky 1.1.11.0 was built and its four changed managed binaries were copied in place to `G:\Apps\OpenClicky\current`; each copied SHA-256 matched the Release output. The running app reports `Open Clicky Agents`, its tray reports `Open Clicky · Signed out`, and startup logging only advertises `Ctrl+Alt` text chat. The installer/portable package files above are still 1.1.8 and were not regenerated in this pass.
- The installed 1.1.11 app initially had an MCP approval integration fault: a Codex agent turn reached `bsk_session` but was cancelled before browser discovery. A real local-only Codex CLI test with `default_tools_approval_mode = "approve"` then completed the full BrowserSkill workflow. Open Clicky now sets that approval mode only on its app-scoped `open_clicky_browser` server; BrowserSkill's server instructions still require explicit confirmation before purchases, sending/posting, destructive deletion, or account/security changes.
- Open Clicky 1.1.12.0 was built and installed in place at `G:\Apps\OpenClicky\current`; the app, Agents, Core and Platform binaries match their Release outputs by SHA-256. On relaunch, the app reported `Open Clicky Agents`, the text-only `Ctrl+Alt` shortcut, the Open Clicky tray name, and a connected Brave extension.
- Live Brave extension QA passed through the daemon started by Open Clicky itself, and a separate real Codex CLI turn successfully drove the same Open Clicky Browser 0.4.3 extension through BrowserSkill MCP. BrowserSkill reported extension protocol 1.9, no version skew, and responsive status. Screenshot: `verification/brave-app-owned-daemon-qa.png`. The fixture server and task sessions were stopped cleanly; the isolated Open Clicky app remains running with its daemon and Brave extension connected.
- A regression check was added for stale overlay window branding; it failed before the title fix and passed after. Additional checks now guard tray branding/provider text and voice-free shortcut startup logs.
- The BrowserSkill approval regression check failed before the config fix and passed after it. The post-fix Codex test used the same per-server approval mode and finished with the exact observed local fixture result.
- Fresh 1.1.8 checks passed for voice-free composers and onboarding, app contracts, BrowserSkill daemon start/recovery (`bsk 0.4.2`), browser preview scoping, the 3D mesh kernel, and explicit 1920×1080 Desktop Duplication capture.

### Earlier verification — 1.1.16 (2026-11-09)

- Fixed stale active instructions that routed browser work to a nonexistent `browser` tool, a Modal relay, Chrome, and `mac_step`. The bundled browser skill and active Codex turn prompt now point to `open_clicky_browser` and its `bsk_*` tools; desktop requests route to `open_clicky_desktop` when available.
- Codex-to-Brave round-trip smoke passed in one Codex task: Codex started a visible BrowserSkill session, navigated to a disposable localhost page in Brave, inspected it, typed and clicked, observed `Submitted: Open Clicky browser QA`, stopped the session, and returned that exact result to the same task. No logged-in account page was changed.
- Release build 1.1.16 succeeded with zero errors. The Open Clicky contract harness passed, including browser guidance and active prompt routing contracts.
- Installed and launched 1.1.16.0 at `G:\Apps\OpenClicky\current`; legacy HeyClicky was left running separately.
- Packaged 1.1.16 under `artifacts/OpenClicky-1.1.16-final`: full `.nupkg`, portable ZIP, Setup EXE, and release metadata. Setup SHA-256: `642301772CFE555BA9B400683B00B7FE2481CBE77478A83215EF8C3129468C9A`.
- Both release archives were inspected: BrowserSkill CLI, Open Clicky extension manifest, and updated browser skill are present; speech-runtime/faster-whisper payload count is zero.
- Real Reddit lead discovery was not exercised. The test used only a disposable local page; logged-in account pages were left untouched.

### Latest verification — 1.1.18 (2026-11-09)

- Fixed the shared Codex startup failure: the launcher previously initialized `Arguments` with `app-server` and then appended `ArgumentList` options, which throws `Only one of Arguments or ArgumentList may be used`. The launcher now adds the executable, `app-server`, and config options through `ArgumentList` only.
- Added a regression contract for the process argument construction and for the Settings sign-in event path. Both passed after the fix; the process construction check failed before the fix.
- Invoked the exact production Codex process wrapper in a live smoke: initialization, account read, usage/rate limits, ChatGPT login URL creation (`auth.openai.com`), model discovery, and an ephemeral chat turn all succeeded. The chat returned `OPEN_CLICKY_PROCESS_START_OK`.
- Release build completed with zero errors (2,281 existing decompiler/compiler warnings). Open Clicky 1.1.18 was packaged and installed at `G:\Apps\OpenClicky`; installed managed assemblies match the Release output. The installed app is running.
- Setup package SHA-256: `01A686DF4ACF14E0D548479A9B65193CBB89C6319A1833C81E4A24EA25A5CE5D`. Nupkg and portable archive checks confirmed the Windows automation runtime is included and retired voice-runtime payloads are absent.
- The sign-in button's code path is contract-verified and its underlying production login call returned the expected authorization URL. Direct mouse-click verification was unavailable because the app window was exposed to UI Automation as offscreen, so the visible click itself is not claimed as tested.

### Earlier verification — 1.1.17 (2026-11-09)

- Bundled the pinned MIT-licensed FlaUI MCP Core server as `WindowsAutomationRuntime/FlaUI.Mcp.exe`, registered only in Open Clicky's Codex app-server session. It exposes accessible Windows app controls; it does not replace the screenshot/pointer bridge used for canvas, drawing, and 3D interactions.
- Required the Windows MCP server to initialize and added a 15-second MCP catalog startup grace. Without this, Codex's app-server could start the sidecar yet omit its tools from the first task; the test failed before this fix and passed afterward.
- Real Codex app-server round-trip passed on the disposable FlaUI WinForms app: launched, enumerated the accessible tree, clicked “Click Me”, observed a fresh snapshot with `Click count: 1`, closed the app, and verified its window disappeared. The run used 12 Windows MCP calls and an app allowlist limited to the test app. Evidence: `verification/codex-windows-uia-roundtrip-smoke.log`.
- Full Release build succeeded with 0 errors. Contract checks passed, including the required MCP server and startup grace. Both Velopack archives contain FlaUI and its license with zero speech-runtime payloads.
- Installed and launched Open Clicky 1.1.17 at `G:\Apps\OpenClicky\current`. The installed FlaUI sidecar then passed an MCP initialize/tools-list probe and the same Codex app-server UI round-trip. Evidence: `verification/codex-windows-uia-roundtrip-installed-1.1.17-retry.log`.
- Packaged under `artifacts/OpenClicky-1.1.17`: full `.nupkg`, portable ZIP, and Setup EXE. Setup SHA-256: `1525540750045D1D92C7066BBD46FAEB5E4F8B2A689B07E7185EC62956AC04CE`.
- The host's separate `@oai/sky` kernel-assets failure remains. Open Clicky's FlaUI app-control path works independently; canvas/screen pointer actions, Ctrl+Alt UI typing, annotation alignment, and visible 3D interaction still require separate UI testing.

### Earlier verification — 1.1.15 (2026-11-09)

- Desktop MCP now returns screenshots and monitor metadata for every connected display. `display_index` targets a particular monitor, and its screenshot-local coordinates map through that display's bounds, including negative virtual-screen origins and mixed-DPI scaling.
- The multi-display/mixed-DPI contract passed with a simulated 3840×2160-at-200% primary and a negative-origin secondary display; it verified pointer-display defaulting, explicit display selection, local-to-physical coordinate mapping, and that MCP forwards two images plus metadata.
- Removed the `agent_s_task`/Agent S route from the active computer tool schema and runtime guidance. Multi-step desktop tasks now stay on Codex's task-scoped desktop MCP and require a fresh observation after each visible action.
- Release build 1.1.15 succeeded with zero errors. The full Open Clicky contract harness passed, including the new multi-display and no-legacy-model-route checks.
- Installed and launched Open Clicky 1.1.15.0 at `G:\Apps\OpenClicky\current`; executable and managed assembly hashes match the Release build. BrowserSkill's daemon reports Brave 157, Open Clicky Browser 0.4.3, protocol 1.9, responsive, and no version skew. A fresh BrowserSkill MCP probe initialized and listed all seven tools.
- Brave's earlier live end-to-end local fixture run remains the action-level browser evidence: it inspected the page, filled and submitted the harmless test form, observed the result, and stopped the session.
- Live Windows UI input remains unverified because the Computer Use runtime fails before app interaction with `failed to write kernel assets: The system cannot find the path specified`. This machine currently exposes one display, so multi-monitor mapping has contract coverage only. Ctrl+Alt focus/typing, click/keyboard injection, drawing alignment, and visible 3D interaction still require direct Windows UI QA.
- The clean 1.1.15 Velopack release contains the full `.nupkg`, portable ZIP, Setup EXE, and release metadata under `artifacts/OpenClicky-1.1.15-clean`. Both archives contain the BrowserSkill CLI and Open Clicky extension manifest, and zero speech-runtime/faster-whisper payloads; the contract harness also passed against the `.nupkg`. Setup SHA-256: `82CA77D3FCEBA00F7A2D594611ED34E2106A5E7932FCB23E02E9C36F1EA5A292`.

### Earlier verification — 1.1.14 (2026-11-09)

- Fixed a dormant spoken-reply path: a task carrying the legacy `voice` launch source could instantiate Windows/Groq speech playback even though the user-facing voice UI and microphone were disabled. The new contract check failed before the fix and passes after it; text notifications still use the cursor bubble when enabled.
- Release build 1.1.14 completed with zero errors (2,281 legacy/decompiler warnings). The Open Clicky contract harness passed, including voice shortcut suppression, disabled microphone startup, no spoken-reply controls, Codex provider selection, BrowserSkill MCP configuration, and the new no-spoken-task-reply check.
- Installed Open Clicky 1.1.14.0 in place at `G:\Apps\OpenClicky\current`; its `HeyClicky.dll` SHA-256 matches the Release output (`BE0E625BCB4AD12935BF1F2F28C4DA5BCDBD5AD34517B30F2F40B9EEAD443879`). The app launched, and BrowserSkill 0.4.2 reconnected to Brave/Open Clicky Browser 0.4.3 (protocol 1.9, responsive, no version skew).
- Interactive Windows UI QA remains unverified. The bundled Computer Use `@oai/sky` runtime failed at initialization with `failed to write kernel assets: The system cannot find the path specified`, including after a kernel reset; no UI action ran. Ctrl+Alt focus/typing, attachment reopen, live desktop input, drawing alignment, and visible 3D interactions still need direct UI testing.
- The clean 1.1.14 installer and portable package passed archive checks in the prior run; 1.1.15 supersedes them.

### Earlier verification — 1.1.13 (2026-11-09)

- Open Clicky 1.1.13.0 was built, packaged, installed in place at `G:\Apps\OpenClicky\current`, and launched. The installed app process reported `Open Clicky Agents`; its app-owned BrowserSkill daemon reconnected to Brave's Open Clicky Browser extension (0.4.3, protocol 1.9, responsive, no version skew).
- The isolated app-server execution recovery contract failed before the Codex model-catalog fix because an obsolete `model_catalog_json` file omitted a required field. The app-specific Codex config no longer injects that stale catalog; the regression check failed before the change and passed after. The isolated five-turn recovery/continuation scenario and `OpenRouterLocalChecks` harness then passed.
- A fresh live Codex-to-Brave run used an explicitly listed ChatGPT model (`gpt-5.6-sol`) and the packaged BrowserSkill CLI. It discovered the connected Brave extension, opened a task session, navigated only to the local fixture, observed its title/content, filled the input, clicked the safe-check button, and read back `Submitted: Open Clicky browser QA`. The task session was stopped afterward. The explicit close-tab call itself was denied because it lacked a fresh strict observation; session stop succeeded and no external site was visited.
- A separate raw CLI smoke using the workstation's global default model (`gpt-6-luna`) failed with `model_not_found`; that model is not in the live ChatGPT model list. The app runtime refreshes `model/list` and pins a listed model before starting a new thread/turn, so the raw smoke did not use the app's selection flow. The same raw run emitted a Codex models-cache warning (`missing field base_instructions`), but the explicit supported-model run completed successfully despite it. The user's global Codex config was not changed.
- The Release build had zero errors (legacy decompiler warnings remain), all five changed managed assemblies matched the installed build by SHA-256, the 1.1.13 archives passed content checks, and the installed-package contract harness passed for the nupkg and bundled BrowserSkill CLI.
- Interactive Windows UI and hardware-control QA remain unverified: Computer Use fails before app actions with `failed to write kernel assets: The system cannot find the path specified`. Therefore shortcut focus/typing, reopening after attachment, real pointer/keyboard actions, 2D alignment, and visible 3D rotate/zoom/click/GPU fallback have not been proven.

### Earlier verification — 1.1.12 (2026-11-09)

- Regenerated the x64 Velopack release from a clean package stage with the current 1.1.12 executable and managed assemblies. The package no longer trails the installed build: `artifacts/OpenClicky-1.1.12` contains the full `.nupkg`, portable ZIP, Setup EXE, and release metadata. Setup SHA-256: `4C05B6C3E3879231AEFE41CEC5797243B4827FF7939C1F2E2FE6761D5B382F69`.
- Both release archives passed metadata/content checks: `win-x64`, version 1.1.12, bundled BrowserSkill CLI and Open Clicky extension manifest, and zero `speech-runtime`/`faster-whisper` files. The Open Clicky contract harness passed again with the `.nupkg` supplied, including the archive-level voice-free contract.
- The app-owned BrowserSkill daemon reconnected to Open Clicky Browser 0.4.3 in Brave. A real Codex CLI turn used the task-scoped BrowserSkill MCP server to inspect a disposable local page, type, click, verify its result, and close the task session; no signed-in account pages were changed.
- The legacy `OpenRouterLocalChecks` executable is not a valid Codex-harness test: its deferred-turn scenario uses a mock Responses API server, but the active harness is Codex app-server. It fails with zero Responses requests before exercising Codex continuation. It needs a Codex app-server fake before that suite can be counted as a current-provider pass.
- Interactive Windows UI QA is still blocked before any app action: both the Computer Use node runtime and the separate desktop UI session fail initialization with `failed to write kernel assets: The system cannot find the path specified`. Therefore Ctrl+Alt focus/typing, attachment reopen, actual pointer/keyboard actions, drawing alignment, and visible 3D rotation/zoom/click/fallback remain unverified.

## Partial or unverified

- BrowserSkill is officially documented for Chrome and Edge; Brave is Chromium-based but is not guaranteed upstream. Brave's extension connection, screenshots, local navigation, typing, clicking, and session cleanup passed live. BrowserSkill identifies this Brave 157 instance as `chrome`. Logged-in account pages were deliberately left untouched, so behavior on logged-in sites was not exercised. The UI guides the user through loading the bundled extension once.
- Desktop MCP code compiles with the solution, but real pointer/keyboard/screen behavior, mixed-DPI alignment, secure desktop handling, and action confirmation behavior need a real Windows runtime test.
- The 3D kernel geometry pipeline is verified, but the visible interactive viewport, rotation/zoom, clickable parts, and GPU fallback remain unverified without app UI access.
- Open Clicky's app process and BrowserSkill daemon are currently running from the G: install. Ctrl+Alt focus and typing, attachment/reopen, notch drawing, drawing-to-chat interaction, 2D annotation alignment, visible 3D manipulation/GPU fallback, and tray interaction still need UI automation.
- The Desktop shortcut opens the notch WinUI app directly (`G:\Apps\OpenClicky\current\HeyClicky.exe`); the separate purple Tauri app is not the Desktop target. The updated WinUI and Core assemblies were rebuilt, copied into the G: install with rollback copies, and relaunched successfully.
- The usage ledger contract check verified persistence of input/cached/output counts and model across reload, plus duplicate-event suppression. Tauri's native equivalents and the new workbench are now deployed to the G: notch app. The existing Tauri executable remains a separate development app and is not the Desktop shortcut target.
- The first upgrade attempt to `%LocalAppData%\OpenClicky` failed cleanly because C: had insufficient free space. Open Clicky is installed on G:; the previous 1.1.3 copy remains at the old C: location. Desktop and Start Menu shortcuts point to the G: install.
- The per-user installer is unsigned, so Windows may show an unknown-publisher/SmartScreen warning. The recovered project has no publisher signing configuration. Its Velopack updater has no real release feed, so automatic updates are not configured.
- The Windows Computer Use helper and the separate desktop UI session both fail before script execution with `failed to write kernel assets: The system cannot find the path specified`. This prevented direct keyboard/mouse/UI QA. The Codex-to-Brave task round trip has since passed on a local page.

## BrowserSkill source

Upstream: https://github.com/Tencent/BrowserSkill  
Inspected source revision: `9084a36e138ee0c2c0d78fa9b4e64bff9d397c65`  
Packaged CLI: `resources/BrowserSkillRuntime/bsk.exe` (`bsk 0.4.2`)  
Packaged extension: `resources/OpenClickyBrowserExtension` (`0.4.3`)  
Upstream license: `resources/OpenClickyBrowserExtension/BrowserSkill-LICENSE.txt`

Brave compatibility reference: [BrowserSkill README](https://github.com/Tencent/BrowserSkill/blob/main/README.md).
