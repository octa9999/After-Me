# Porting guide

## Product direction

After Me is a Windows desktop assistant with persistent personal memory, AI employees, browser and desktop control, reusable workflows and scheduled automations. The native WinUI application is the product foundation. Preserve its notch, chat, shortcuts, settings and navigation while changing visible branding to After Me.

## Source map

- `recovery/HeyClicky-1.1.3/` is the reconstructed HeyClicky baseline from commit 814aee444e62dc71d676166161481fe094ceb2e4. It contains recovered managed source, extension source, provenance and native host pseudocode. It is not the original developer repository.
- `managed/` is the current native implementation, including the Open Clicky changes and After Me services. Compare corresponding baseline files before changing recovered behavior.
- `resources/OpenClickyBrowserExtension/` contains the rebranded BrowserSkill extension. `managed/ClickyBrowserHost/` handles native messaging. The browser runtime and app require separately staged dependencies.
- `managed/HeyClicky.Agents/` contains Codex integration, employee routing, memory, routines and learned workflows. `managed/HeyClicky.Platform/` contains Windows input, capture and UI boundaries.
- `managed/FlaUiMcpProxy/` coordinates physical input with the FlaUI MCP runtime. The runtime is built separately from its pinned upstream.
- `verification/` contains source for selected checks. Read each harness before running it because some perform live actions.

## Reference implementations

OpenMausBot at https://github.com/milind-soni/OpenMausBot was inspected at b0188a1b4a7b754129532e4362fd756856f57561. Its server/drivers/codex.ts uses Codex app-server JSON-RPC, thread lifecycle, scoped MCP tools, approvals, recovery and context compaction. Compare the current C# equivalents and port missing behavior into the existing services. Its host automation support must be checked for Windows compatibility. Its license is Apache 2.0. Retain notices for any reused code.

BrowserSkill at https://github.com/Tencent/BrowserSkill was inspected at 575f42cfeed947e7c45016ccbb137d3f33c95664. Its CLI, daemon and extension work together. Preserve upstream MIT notices. FlaUI MCP Core at https://github.com/eugman/FlaUI-MCP-Core was pinned at f372899044d6b8ca9f466cb07b146bb6ff7be579. Its MIT notice is in resources/WindowsAutomationRuntime/THIRD_PARTY_NOTICES.txt.

## Port sequence

1. Restore a licensed Windows build environment and verify the recovered native app launches. Preserve the baseline and record regressions.
2. Complete visible After Me branding in the existing UI. Keep internal type names stable until a tested migration is ready.
3. Verify Codex login, model selection, quota, streamed chat, cancellation and recovery using the production app-server path.
4. Finish adaptive onboarding, approved core memory and scoped retrieval. Add organization, project, procedural and episodic scopes with explicit controls.
5. Extend Chief Agent routing to skills, workflows and typed dependent tasks. Persist employee permissions, workspace, task queue, history, resource limits and browser profile. Enforce scope at tool execution boundaries.
6. Verify isolated browser profiles and extension reconnection. Exercise Windows actions with fresh observations, cancellation and the shared input lease.
7. Complete durable scheduling, retries, missed runs and idempotency. Add reviewed Learn Mode workflows for desktop demonstrations as well as browser traces.
8. Run the synthetic agency and workflow-learning acceptance scenarios in AFTER_ME_MASTER_DIRECTIVE.md. Use a test CRM and synthetic leads. Obtain authorization before external sends or consequential changes.
9. Update IMPLEMENTATION_STATUS.md, TEST_RESULTS.md, KNOWN_LIMITATIONS.md and ARCHITECTURE.md with actual evidence. Checkpoint each phase.

## Build and dependency boundaries

Use Windows x64, .NET SDK 9 and the Windows App SDK dependencies specified by the projects. The recovered projects still reference local assemblies in `reference-binaries/` and app resources. These assemblies, installed runtimes, original media and browser profiles are not included in this public source snapshot. Restore licensed equivalents or supply locally authorized references before building. The existing build scripts also expect the pinned FlaUI source under `verification/research/FlaUI-MCP-Core` and the BrowserSkill runtime under `resources/BrowserSkillRuntime`. Review scripts for machine-specific paths before running them.

For local builds, configure storage on a drive with space, stage dependencies and run `Build-Recovery.ps1`. The build checks are incomplete until dependencies are restored. Use `dotnet run --project verification/RoutineSchedulerChecks -c Release` for scheduler and routing checks. The Codex smoke invokes the signed-in Codex account and consumes a small amount of usage. Review security boundaries before live automation.

## Open work

The full product is unfinished. Existing checks cover selected contracts and a native Release build on the recovery machine. Live UI acceptance, independent browser isolation, durable multi-agent handoffs, full permission enforcement, desktop demonstration capture, and the complete synthetic CRM scenario remain to be verified or implemented. See the status documents for current evidence.