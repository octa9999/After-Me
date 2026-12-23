# After Me

After Me is the planned Windows desktop operating layer built from the REA-reconstructed HeyClicky application, evolved through Open Clicky. The current native .NET/WinUI implementation is in `managed/`. This repository is a source handoff, and the full product remains in progress.

## Start here

1. Read [AGENTS.md](AGENTS.md), [the master directive](AFTER_ME_MASTER_DIRECTIVE.md), and [implementation status](IMPLEMENTATION_STATUS.md).
2. Inspect [the recovered baseline](recovery/HeyClicky-1.1.3/README.md) and [architecture](ARCHITECTURE.md). Compare baseline files with the current managed implementation before porting.
3. Read [the porting guide](PORTING_GUIDE.md) for the intended OpenMausBot integration, rebranding sequence, and acceptance gates.
4. Check [test results](TEST_RESULTS.md), [known limitations](KNOWN_LIMITATIONS.md), and [security model](SECURITY_MODEL.md). Continue from verified behavior and record new evidence.

## Source and build

The app uses C# and WinUI on Windows x64, .NET 9, the Codex CLI app-server, BrowserSkill and FlaUI. Many internal names still use HeyClicky or OpenClicky for compatibility. The solution is `HeyClicky-Recovered.sln`.

This source snapshot excludes credentials, user data, installed runtimes, compiled binaries, large media and third-party reference assemblies. The recovered projects currently depend on local reference assemblies and runtime staging. A clean clone cannot build until those dependencies are restored or replaced with licensed packages. See [the recovery guide](recovery/HeyClicky-1.1.3/README.md) and [porting guide](PORTING_GUIDE.md). Do not publish private binaries to make a build pass.

Use a non-system drive with sufficient space for builds. Review `Set-AfterMeStorage.ps1` and `Run-AfterMe.ps1` for machine-specific paths before running them. Use `Build-Recovery.ps1` once the required local dependencies are available. The project status documents distinguish live checks from source contracts.