# After Me Test Results

Updated 2026-11-24. All commands used the REA-recovered native workspace at `E:\After Me` and the local .NET 9.0.319 SDK. Build and package caches were redirected to E: by `Set-AfterMeStorage.ps1`.

## Routine history continuation

- `RoutineSchedulerChecks` using the recovered .NET 9.0.319 SDK: **11/11 passed**. New checks cover persisted run records after scheduler reload, trigger metadata, retry/partial/message-limit state, the 50-record and 5,000-character bounds, serialized-size bounds, and legacy last-run migration.
- `OpenClickyContractChecks` after adding the Settings history view: passed, including the run-history UI contract.
- Full recovered solution compile with `BaseOutputPath` redirected to `E:\After Me\.builds\routine-history\bin\`: **0 errors** (6,000 warnings from recovered/upstream sources). The native executable was emitted in that isolated output tree.
- The standard `Build-Recovery.ps1` packaging verification could not finish because the already running Open Clicky process (PID 19404) held the default output `HeyClicky.Agents.dll` open. The running app was left untouched. The isolated compile did not run the script's post-build packaging checks.
- After the overdue-retry correction, the full recovered solution was rebuilt again in the isolated E: output tree: **0 errors and 773 incremental-build warnings**. The latest scheduler, settings UI, and native app sources compile; the standard packaging verification is still separate and was not rerun against the live locked output.
- Temporary storage was redirected to `E:\After Me\.tmp` for the successful repeat checks. I removed the empty temporary directory created by the earlier test run. C: remains low on free space (about 219 MB after this build); new build and test temporary files were kept on E:.

## Missed-run recovery continuation

- `RoutineSchedulerChecks` now passes **12/12**. The added restart case confirms five days of missed two-minute slots produce one coalesced run after the three-minute settle delay, do not increment run count or invent history records, and move/persist a pending retry timestamp consistently.
- The new test was observed failing before the scheduler change because `PendingRetryAt` retained its stale timestamp; it passes after `SettleOverdue` updates it alongside `NextRunAt`.
- The actual app restart with a live external browser workflow has not been exercised. This contract proves scheduler state and catch-up policy only.

## Employee memory isolation continuation

- Before implementation, a fixture with two employee-scoped memories caused the user-wide retrieval contract to fail as expected: the store returned an Agent-scoped record.
- `OpenClickyContractChecks` after the scope filter and AppHost/AgentService routing changes: passed, including user-wide exclusion, matching-employee inclusion, cross-employee exclusion, user-wide memory inclusion in employee turns, and the source-level capture/retrieval/Memory Center wiring contract.
- The live WinUI memory-center flow and a signed-in direct employee conversation are not visually or end-to-end verified in this milestone.
- Full recovered solution compile after the employee-scope UI and launch-path changes, with output isolated to `E:\After Me\.builds\routine-history\bin\`: **0 errors, 3,088 recovered/upstream warnings**. The app source compiled; the standard package verifier was not rerun because the already running app still locks its default output DLL.
- C: now reports **0 bytes free**. I stopped further builds and did not delete unknown caches or user/system files. E: remains the configured location for this work.

## Passed

- Earlier baseline `Build-Recovery.ps1 -Configuration Release`: solution build passed with **0 warnings, 0 errors** before the latest edits.
- `OpenClickyContractChecks`: all checks passed, including Codex provider/config isolation, text-first hotkey contracts, browser routing contracts, and UI automation configuration contracts.
- `RoutineSchedulerChecks`: **9/9** passed, including persistence and automatic timer dispatch through local test endpoints.
- `ClickyBrowserHostChecks`: **13/13** passed, including framing, handshake, app bridge, preview, and stop forwarding.
- `CodexAppServerStartSmoke`: returned `passed: true`; verified app-server initialization, login URL, account/usage fields, model listing, and a turn response.
- `CodexMcpIsolationChecks`: passed global MCP config parsing/override/read-only checks.
- `CodexResumeFallbackChecks`: passed unsupported paginated-resume classification.
- `ScreenCaptureChecks`: captured the current 1920x1080 display using Desktop Duplication.
- `CoreMemoryStore` contract in `OpenClickyContractChecks`: saved a structured profile, reopened it through a new store instance, verified prompt context and connected-account merge, then cleared it successfully.
- Task-scoped local memory retrieval contract: a SaaS lead request includes the matching goal, excludes an unrelated Figma tool, and stays under the 1,800-character local profile bound.
- Onboarding profile proposal contract: maps answers for responsibilities, tools, goals, and working hours to their preceding questions; excludes the unrelated AI-agent answer; persists the proposal separately; keeps it out of active memory; saving an approved profile retires the proposal; clearing removes both.
- After reinstalling the fixed .NET 9.0.319 SDK to `E:\After Me\toolchain`, `OpenClickyContractChecks` built successfully (0 errors; 3,161 recovered-source warnings) and ran successfully. All printed contracts passed, including memory retrieval, Codex, account/model persistence, and browser/desktop routing checks.
- Latest `Build-Recovery.ps1 -Configuration Release -NoRestore -DisableAnalyzers`: solution build passed with **0 errors and 2,324 warnings**. It verified the WinUI activation-context files, Agent S runtime, FlaUI Windows MCP runtime, and browser-host files.
- The first full build attempt ran out of Windows commit while compiling WinUI. Retrying the native app compile with shared compilation enabled and analyzers disabled succeeded (0 errors, 2,303 warnings); the subsequent complete `Build-Recovery.ps1` build also succeeded.
- `Run-AfterMe.ps1`: launched the REA-recovered native executable with `HEYCLICKY_DATA_DIR=E:\After Me\UserData`. Windows reported a responsive `Open Clicky Agents` window. The Settings editor save/clear flow and onboarding handoff still need visual acceptance.
- Latest `OpenClickyContractChecks` after onboarding changes: incremental build succeeded with **0 warnings, 0 errors** and all printed checks passed, including onboarding answer mapping and draft approval boundaries. A preceding non-incremental recovered-source build emitted 752 warnings and 0 errors.
- Explicit personal-memory contracts passed: only explicit durable instructions are captured; ordinary requests, task-local instructions, and credential-like content are rejected; local persistence, task relevance, disabled-category exclusion from retrieval, edit/delete, and JSON export are verified.
- `OpenClickyContractChecks` after wiring learned memory into AgentService and prompt composition: **0 warnings, 0 errors**; all contracts passed.
- `Build-Recovery.ps1 -DotnetPath E:\After Me\toolchain\dotnet-9.0.319\dotnet.exe -Configuration Release -NoRestore -DisableAnalyzers`: native solution build passed with **0 warnings, 0 errors**. The script verified the native executable/output set, BrowserSkill host, Agent S runtime, FlaUI runtime, and 29 WinUI activation-context files. The first attempt hit a Windows commit `OutOfMemoryException`; after closing the app/compiler server started by this development run, the retry passed.
- `Run-AfterMe.ps1`: relaunched the freshly built native app and set data to `E:\After Me\UserData`. UI automation continued to report the “Open Clicky” window as minimized even after activation attempts, so visual verification of the new Memory Center and profile controls remains incomplete.
- Final full serial native rebuild after restricting capture to direct typed chat and adding Memory Center confirmation/feedback: **0 errors, 2,309 recovered-source warnings**, all package/runtime outputs verified. `OpenClickyContractChecks` rebuilt incrementally with **0 warnings, 0 errors** and passed, including explicit-memory capture/retrieval/management and all prior browser, desktop, Codex, and memory checks. The workspace script-runner fixture briefly failed when Windows virtual memory fell to roughly 127 MB with app/compiler processes open; after closing those development-owned processes, the same contract run passed.
- Final `Run-AfterMe.ps1` launch started the rebuilt native executable from `E:\After Me` with local state at `E:\After Me\UserData`; Windows process inspection reported it responsive and the app inventory listed the “Open Clicky” window. The UI automation runtime still would not expose the minimized window for a screenshot, so Memory Center visual acceptance remains open.

## Invocation note

The first `dotnet run --no-build` attempt could not launch some harnesses because their app-host `.exe` files had not been generated. The affected harnesses were then built individually with one MSBuild worker and run as DLLs. Those reruns passed. This was a harness invocation issue, not a source test failure.

# Learn Mode workflow persistence — 2026-11-24

- Added `LearnedWorkflowDefinition` and `LearnedWorkflowStore` to the recovered native `HeyClicky.Agents` project.
- First ran the new contract check and observed the expected RED compile failure: the native `HeyClicky.Agents.Workflows` namespace did not exist.
- Re-ran `dotnet run --project verification/OpenClickyContractChecks/OpenClickyContractChecks.csproj --no-restore --property:UseSharedCompilation=false` with `Set-AfterMeStorage.ps1` (TEMP, NuGet, and app data directed to E:). **Passed, exit code 0.** The contract covers draft persistence/reload, explicit approval, edit-to-draft reset, deletion, and rejection of sensitive input names.
- The contract runner emitted existing platform-compatibility warnings from the recovered projects; no test or runtime failure remained.
- This does not verify Learn Mode capture, UI editing, execution with a different input, scheduling, or full app integration.

## BrowserSkill demonstration capture — 2026-11-24

- Read-only CLI checks confirmed the bundled `bsk.exe` implements `record start` and `record stop`, writes `trace.json` plus `states/`, and accepts `--redact-values`.
- `BrowserWorkflowRecordingService` now builds safe argument lists and owns a selected-browser recording process, stop command, status, and app-data output directory.
- `OpenClickyContractChecks` passed the selected-profile, output-path, purpose/URL, and forced form-value-redaction argument contract. The test command ran with temporary storage redirected to E:; 1,036 existing recovered-source/platform warnings were emitted, with 0 errors.
- No live browser recording was started. UI/Chief Agent wiring, trace schema conversion, desktop demonstration capture, execution, and scheduling remain unverified or unimplemented.

## Native Learn Mode Settings wiring — 2026-11-24

- Added responsive browser-profile selection, purpose/start-URL fields, and explicit Start/Stop controls to the native Integrations Settings page. AppHost owns the recording service and stops an active session before the BrowserSkill daemon during shutdown.
- The source wiring contract initially failed as expected, then passed after the AppHost/Settings integration.
- Built `managed/HeyClicky/HeyClicky.csproj` in Release with `--no-restore`, analyzers disabled, temp paths redirected to E:, and `BaseOutputPath=E:\After Me\.builds\learnmode-ui\bin\` to avoid replacing the running app. Result: **0 errors, 2,362 recovered-source warnings**.
- `OpenClickyContractChecks` passed after the UI wiring, including the workflow persistence, sensitive-input, recording-command, and Settings wiring checks.
- The currently running default build was not replaced or relaunched. Live signed-in browser recording and visual Settings verification remain pending.

## BrowserSkill trace import — 2026-11-24

- Read the bundled BrowserSkill `record start` help and its trace field inventory. It reports semantic `trace.json` output with steps and observations and supports value redaction. No user browser was opened or recorded during this step.
- Added an importer with an 8 MiB trace limit and a 100-step limit. It projects recognized actions only, strips navigation paths/query/fragments, turns typed actions into empty variables, marks sensitive actions as manual pauses, and drops observations/raw values.
- Synthetic trace contract verifies these exclusions and confirms the imported workflow remains unapproved in persistent local storage.
- `OpenClickyContractChecks` passed, exit code 0, including trace sanitization and native Settings wiring. Recovered-source/platform warnings were emitted.
- An initial isolated WinUI compile found an ambiguous `Path` type; the source reference was qualified and the build succeeded in a unique E: output directory: **0 errors, 6,011 recovered-source warnings**. The previous running app/output was not replaced.
- Added a saved-draft picker and JSON review/edit/save controls plus explicit approval; edits return the workflow to Draft. Native Release rebuild after the UI addition succeeded: **0 errors, 2,346 recovered-source warnings**.
- Final `OpenClickyContractChecks` after editor/approval wiring passed with exit code 0, including the sanitization and source-wiring contracts. The native Settings/editor flow has not been opened visually, and the real BrowserSkill trace schema has not been exercised end-to-end.
- No real BrowserSkill trace conversion, draft editing/approval, workflow execution, scheduling, or visual QA has been verified.

## Approved learned workflow execution and daily scheduling — 2026-11-24

- Added bounded input validation and JSON prompt construction for approved workflow definitions; external webpage/file content is explicitly untrusted, and sensitive external actions require fresh confirmation.
- Native Settings now exposes per-workflow run inputs, launches approved workflows as tracked agent tasks, and schedules eligible daily workflows via the persistent routine scheduler. Scheduling requires an explicit acknowledgement that entered values will persist locally and rejects manual/approval-required workflows.
- Added regression contracts for prompt construction, input boundaries, schedule persistence, unattended approval rejection, and UI wiring. `OpenClickyContractChecks` passed; `RoutineSchedulerChecks` passed **13/13**.
- Isolated native Release WinUI build passed with **0 errors**. Existing recovered-source warnings were suppressed in this verification build configuration (`RunAnalyzers=false`). The running app/default build was not replaced or relaunched.
- No live recorded trace, visual Settings flow, alternative-input run, or real scheduled browser task has been exercised; these remain acceptance work.

## Deterministic Chief Agent employee routing — 2026-11-24

- Added behavioral cases for explicit employee addressing, selected-employee priority, one-off task preservation, named employee creation, duplicate-name reuse, and incomplete creation requests. The new check failed before the router existed, then passed after implementation.
- A follow-up regression test first failed when an explicit address conflicted with the selected employee and on `@name:` syntax; both routing cases now pass.
- Integrated the router into the native `AgentService.LaunchAsync` path. Explicitly named employee creation persists through the existing employee store, raises the existing roster event, and launches the requested mission in that employee context.
- `RoutineSchedulerChecks` passed **14/14**, including the router behavioral checks. `OpenClickyContractChecks` passed, including service wiring. The contract runner emitted existing Windows platform analyzer warnings.
- The final isolated Release WinUI build passed with **0 errors** and **3,118 recovered-source warnings**, using a unique E: build output directory; the running app/default build was not replaced.
- The broader Chief Agent planner and live UI-created/direct-employee conversation flows remain unverified; see `AGENT_RUNTIME.md` and `KNOWN_LIMITATIONS.md`.

## Native desktop input arbitration — 2026-11-24

- Added an async process-wide input lease and wired native cursor motion, click, drag, scroll, type, press, and hold operations through it. AI mouse-down keeps ownership until mouse-up.
- The new check failed before the arbiter existed, then passed after implementation. It verifies concurrent waiters serialize, cancellation is honored, canceled waiters do not strand the lock, and the actuator uses the lease across input actions.
- `ScreenCaptureChecks --input-arbiter-only` passed without capturing the screen. The check launches a second process to verify lock contention, cancellation, and that stranded-key cleanup waits for the same lease.
- `OpenClickyContractChecks` passed, including task-scoped MCP configuration and proxy packaging assertions.
- Isolated native Release WinUI build passed with **0 errors** and **2,389 recovered-source warnings**. The output contains both `FlaUI.Mcp.exe` and the self-contained `OpenClicky.FlaUI.Proxy.exe` in `WindowsAutomationRuntime`; outputs and temp files stayed on E:, and the running app was not replaced.
- The proxy is verified to build and package, but no live fake-upstream protocol integration or real desktop action has yet been executed through it.

## Scope limits

These checks do not establish the full After Me acceptance scenario. They do not verify an actual onboarding interview and restart, visual review of the onboarding proposal or Memory Center, persistent employees, multi-agent collaboration, per-agent browser profiles, live signed-in browser actions, or the complete Learn Mode workflow. Onboarding mapping and memory retrieval are lexical; connected-account memory remains unfiltered by the local retrieval bound. The scheduler harness includes a local Responses test endpoint; that test is not evidence that the production app uses OpenRouter for its active user chat path.
