# After Me agent handoff

Read AFTER_ME_MASTER_DIRECTIVE.md first. It defines the full product and acceptance tests. Read PORTING_GUIDE.md, IMPLEMENTATION_STATUS.md, TEST_RESULTS.md, KNOWN_LIMITATIONS.md, ARCHITECTURE.md and SECURITY_MODEL.md before changing behavior.

Use the native .NET/WinUI source in managed. The immutable reference snapshot is recovery/HeyClicky-1.1.3. Compare against it when repairing regressions. Keep the original notch, shortcuts, navigation, settings, chat and visual language. The old Tauri prototype is outside the chosen implementation.

Work in small recoverable commits. Inspect the current code and tests, implement real execution paths, run relevant checks, and update the status and evidence documents. Never claim live behavior from a source contract alone. Keep credentials and browser profiles outside Git. Use a non-system drive for caches and build output. Require authorization for external side effects and respect tool permissions.

OpenMausBot is an architectural reference. Use the pinned reference in PORTING_GUIDE.md to compare lifecycle, Codex app-server, scoped tools, approvals and recovery. Port behavior into the existing native services. Do not overwrite the UI or import unrelated runtimes.

A clean clone needs licensed Windows references and separately built runtimes. See PORTING_GUIDE.md for setup and unresolved work.