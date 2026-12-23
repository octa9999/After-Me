# Storage Configuration

## Current host measurements (2026-11-24)

- C: approximately 0.22 GB free. No new build outputs, caches, profiles, or project files are intentionally written here.
- E: approximately 59.4 GB free after installing the fixed .NET 9.0.319 SDK and downloading its archive. The verified legacy backup and After Me development workspace are located here.
- G: the original REA recovery remains here; the active SDK used for this milestone is installed on E:.
- F: unchanged; no new After Me files are being placed here.

## Development paths

Source workspace: `E:\After Me`

Legacy source backup: `E:\OpenCliki Legacy`

Generated .NET output: `E:\After Me\managed\<project>\bin` and `obj`

NuGet packages, .NET CLI state, temporary files, Node/pnpm/Python/Rust caches, and Playwright browsers use `E:\After Me\` subdirectories configured by `Set-AfterMeStorage.ps1`. The fixed SDK is at `E:\After Me\toolchain\dotnet-9.0.319`; the download archive is retained in the E: temporary/cache directory for reuse.

Before building in PowerShell, dot-source the script:

```powershell
. .\Set-AfterMeStorage.ps1
```

The variables are process-scoped. They do not alter Windows-wide environment settings. `CODEX_HOME` is intentionally left unchanged so the existing Codex login and configuration stay intact.

## Backup scope

The `OpenCliki Legacy` folder is a source-and-configuration backup verified against the original with SHA-256 for all 16,463 copied files (1.85 GB). It excludes generated build output, disposable test/runtime data, old package snapshots, toolchains, and upstream research clones; those remain at their original paths. `BACKUP_MANIFEST.sha256` lists the verified copied files.

Third-party/runtime binaries and reference assemblies are retained locally for recovery but are excluded from source control until their redistribution rights and clean rebuild path are established.
