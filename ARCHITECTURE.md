# After Me Architecture

## Current foundation

After Me development is based on the REA-recovered native Windows application in this workspace. The solution is a .NET 9 / WinUI 3 application, not the separate Tauri prototype. This is reconstructed source from the installed Open Clicky build, so identifiers, project boundaries, and build configuration may differ from the original source.

The solution separates the recovered app into these principal projects:

- `managed/HeyClicky`: WinUI application, notch/chat UI, settings, startup wiring, and user-facing workflows.
- `managed/HeyClicky.Agents`: Codex app-server process/RPC, agent turns, task state, browser routing, and routine scheduling.
- `managed/HeyClicky.Core`: settings, authentication, workbench, browser bridge, and shared application services.
- `managed/HeyClicky.Contracts`: shared service contracts and task/event data.
- `managed/HeyClicky.Platform`: Windows UI Automation, permissions, screen capture, and platform APIs.
- `managed/ClickyBrowserHost`: reconstructed native messaging host for the recovered browser extension.
- `managed/HeyClicky.Drawing` and `managed/HeyClicky.Drawing3D`: local 2D and 3D drawing components.

## Runtime boundaries observed in source

- The desktop app owns the WinUI experience and composes core, platform, and agent services.
- Codex runs as a child process using the app-server JSON-RPC protocol. The app has process isolation/config helpers and a packaged Codex runtime path.
- Browser tasks route through BrowserSkill profiles/daemon/extension integration. The recovered host bridges extension messages to the app's local service.
- Windows UI Automation is packaged as a separate FlaUI MCP runtime. Screen capture is provided by the Windows platform project.
- Scheduled routines are persisted and dispatched by the agent service. Each routine retains a bounded history of the latest 50 dispatched executions, including the trigger, timestamps, full bounded result summary, interruption/failure state, and retry scheduling. Legacy last-run fields migrate to one history record. Overdue intervals coalesce to one catch-up after the three-minute settle period, and a pending retry follows the adjusted time. The Settings view can expand each routine's report; visual runtime verification remains pending.
- `AgentService.LaunchAsync` applies the deterministic `ChiefAgentRouter` before routing new non-job tasks. Exact leading employee addressing can route a task to an existing persistent profile; an explicit named employee creation request persists a profile and starts the stated mission in that profile. Unaddressed tasks remain one-off jobs. The router intentionally does not infer employee assignment from topic similarity.
- Native screen-actuator actions and FlaUI MCP tool calls share the named Windows semaphore `Local\\AfterMe.DesktopInput.v1`. The app configures Codex to launch `OpenClicky.FlaUI.Proxy.exe`, which forwards stdio to `FlaUI.Mcp.exe` and holds that OS-level lease from each `tools/call` request through its JSON-RPC response. The native actuator retains ownership across a held mouse-down until mouse-up, and stranded-key recovery also acquires the shared lease. This prevents separate native/FlaUI processes from concurrently sending physical input; it does not coordinate unrelated automation software outside Open Clicky.
- Learned workflow drafts are persisted by `HeyClicky.Agents.Workflows.LearnedWorkflowStore` in a bounded JSON store. Definitions carry semantic step targets and input-variable names, with explicit `Draft`/`Approved` review state; saving edits resets a workflow to draft. The store deliberately has no field for captured input values. `LearnedWorkflowTraceImporter` projects recognized BrowserSkill actions into drafts, strips navigation paths/query/fragments, replaces typed data with empty input variables, converts sensitive actions into manual pauses, and ignores observations/raw values. Settings lists drafts, supports JSON review/edit/save and approval, launches approved runs as ordinary agent tasks, and binds eligible daily runs into the persistent routine scheduler. Run inputs stay separate from workflow definitions, while scheduled input values are deliberately embedded in the locally persisted routine prompt after the user acknowledges this. Workflows with approval requirements or manual pauses cannot be scheduled unattended. No real trace execution or visual QA has verified this flow.
- Browser demonstrations can be started and stopped from Integrations Settings through `HeyClicky.Agents.Workflows.BrowserWorkflowRecordingService`, which invokes the bundled BrowserSkill CLI with a selected connected profile, `--redact-values`, and an output folder under configured app data. Settings can import a completed trace into the draft store. The Chief Agent is not wired to this service, and compatibility with an actual BrowserSkill recording remains unverified.
- Agent prompt construction can include a remotely supplied user-memory profile; `UserMemoryCache` stores that profile locally for failed-fetch fallback.
- `CoreMemoryStore` holds the user-approved structured profile at `<agent-state>/core-memory.json`. Agent turns merge it with connected-account memory as background context; this store does not persist transcripts.
- `PersonalMemoryStore` holds explicit durable preferences at `<agent-state>/personal-memories.json`; it retains only the extracted clause, not chat transcripts. Main chat memories are user-wide; memories captured from an identified employee thread carry that employee slug and are included only in matching employee turns. The deterministic extractor rejects routine one-off requests and credential-like content. Memory Center labels the scope and provides local review and controls.
- Before an agent turn, the approved profile and learned memories are filtered by lexical overlap with the current request. The profile and learned-memory prompt sections each have a hard 1,800-character bound; the learned section is explicitly labeled as background context that grants no permissions. This is deterministic keyword retrieval, not semantic search. Connected-account memory retains its existing behavior and is not subject to those local bounds.
- `Run-AfterMe.ps1` starts the recovered native build with process-scoped build/cache paths and `HEYCLICKY_DATA_DIR` on E:. It leaves `CODEX_HOME` and Codex authentication unchanged.

## Target architecture still required

The source currently has useful building blocks, but the After Me product architecture is not complete. First-run onboarding and Memory Center need live acceptance verification; repeated-correction learning, organization/project/episodic memory, semantic retrieval, persistent employee permissions and scoped employee memory, dependent multi-agent workflow state, independent browser profiles per employee, and end-to-end recovery after restart still need implementation. These are tracked in `IMPLEMENTATION_STATUS.md`.

## Storage and recoverability

The verified legacy backup is at `E:\OpenCliki Legacy`; active development is at `E:\After Me`. `Set-AfterMeStorage.ps1` configures process-scoped build, dependency, and app-data paths on E: without changing Codex authentication settings. The local Git branch is `after-me`.

## Licensing and source limits

The recovered source README describes this as a source recovery, not the original source tree. Third-party binaries and upstream components retain their own licenses. Do not publish reference binaries or the recovered app source to a public repository without resolving redistribution rights.
