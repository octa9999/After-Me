# Browser Host Source Recovery Implementation Plan

> **For agentic workers:** Execute inline in this active recovery task; do not publish externally.

**Goal:** Build a source reconstruction of the installed Chrome native host that implements the observed extension-to-app loopback protocol.

**Architecture:** Separate native-message framing, authenticated loopback MCP calls, and host session coordination. Keep the host process self-contained as far as the local .NET SDK/runtime artifacts allow, then stage its output under the app's expected `ClickyBrowserHost` directory.

**Tech Stack:** C#/.NET 9, BCL only, existing console verification harness.

**Spec:** `docs/superpowers/specs/2026-10-25-browser-host-recovery-design.md`

## Global Constraints

- No new package downloads or external source.
- Do not modify installed HeyClicky files.
- Keep stdout as protocol-only and restrict the bridge client to `127.0.0.1`.
- Label behavior inferred from the protocol separately from directly observed behavior.

## Review Focus

- Invalid/oversized native message frame: reject without allocating unbounded memory.
- Missing or invalid connection file: report app offline over the extension protocol and retry without leaking the bearer token.
- App bridge reply while a command runs: keep polling alive so the app peer does not expire.
- Extension `stop` and `result`: route to the matching `browser_reply` fields.
- End of native host input: cancel outstanding calls and exit without writing diagnostics to stdout.

---

### Task 1: Framing and host session contract

**Files:** create `managed/ClickyBrowserHost/` and `verification/ClickyBrowserHostChecks/`.

- [x] Write checks for native-message framing, bounds, hello validation, command forwarding, result forwarding, and stop forwarding.
- [x] Run checks and confirm they fail because the helper implementation is absent.
- [x] Implement only the framing and session protocol required by those checks.
- [x] Run focused checks and the existing recovery checks.

### Task 2: Loopback bridge client and app integration

**Files:** add the MCP client; modify `managed/HeyClicky/HeyClicky.csproj`, `HeyClicky-Recovered.sln`, `Build-Recovery.ps1`, and recovery docs.

- [x] Test authenticated JSON-RPC calls with an injected HTTP handler that records the local bridge requests.
- [x] Implement initialize, `browser_poll`, `browser_reply`, and stop calls against the local connection file.
- [x] Stage helper outputs at `HeyClicky/ClickyBrowserHost/ClickyBrowserHost.exe` and build the full solution.
- [x] Record the native-source limits and all verification results.
