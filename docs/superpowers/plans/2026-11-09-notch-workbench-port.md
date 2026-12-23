# Notch Workbench Port Implementation Plan

> **For agentic workers:** Use the existing Open Clicky implementation plan and approved user scope. Implement test-first and preserve the dirty workspace.

**Goal:** Bring Tauri's workspace file workbench behavior into the installed notch-style WinUI app.

**Architecture:** Add a bounded workspace file service in `HeyClicky.Core`, then expose it through the existing notch document view reached from agent artifacts. The native view will list files beside an artifact, preview supported formats, edit/save text documents, create new text documents without overwriting, and run supported scripts only after a clear in-app confirmation.

**Tech Stack:** C# 13, .NET 9, WinUI 3, existing Open Clicky contract-check harness.

**Spec:** `docs/superpowers/plans/2026-11-09-open-clicky-full-stack-rebuild.md`, user-approved scope in the conversation; specifically the Work section deliverables requirement.

## Constraints

- Implement in `G:\ig-growth\recovery\HeyClicky-1.1.3`; do not make the purple Tauri app the installed product.
- Preserve all existing workspace edits and user data.
- Restrict file operations to the directory containing the currently opened agent artifact; reject traversal and symlinks escaping that root.
- Bound file sizes, file counts, and recursion depth.
- Never overwrite an existing file when creating a starter document.
- Require an explicit in-app confirmation before script execution; bound runtime and captured output.
- Do not elevate privileges, add a background service, or run scripts automatically.

## Tasks

### 1. Workspace file service

- Add pure path-bounded list/read/save/create operations in `managed/HeyClicky.Core`.
- Add contract checks for path traversal, large/binary files, safe save, no-overwrite creation, and real temp-directory round-trip.
- Verify the checks fail before adding the service, then pass afterward.

### 2. Native notch workbench

- Add a file-browser/edit surface to the existing artifact document view with a Work files toggle.
- Support Markdown, text, CSV, JSON, and HTML editing/preview; keep binary formats on the existing viewers.
- Add create, save, reveal, and expand actions with keyboard/accessibility labels.
- Test the view contract and manually inspect the real notch app.

### 3. Confirmed script execution

- Add an in-app confirmation and bounded runner for `.ps1`, `.py`, and `.js` in the selected workspace only.
- Add tests for denied confirmation, unsupported extension, timeout, output cap, and harmless fixture execution.
- Run a harmless script in a temporary workspace and inspect its exact captured result.

### 4. Build, install, and QA

- Build the x64 Release app, run the full relevant contract/scheduler checks, package/copy the updated native assemblies with rollback backups, and launch the notch app.
- Verify the Desktop shortcut still targets `G:\Apps\OpenClicky\current\HeyClicky.exe`.
- Exercise a temp workspace through the visible notch view, including create/edit/save/preview and confirmed script execution; record any platform/UI limitations honestly.
