# Browser Host Source Recovery Design

## Intent

Recover a buildable local source implementation of HeyClicky's native Chrome messaging host from the installed 1.1.3 artifacts. It must speak the installed extension protocol and the app's loopback `clicky_browser_host` MCP transport so that browser operations can be delivered and returned.

## Evidence boundary

Directly observed in the installed artifact/source: the host is launched with the extension origin and `--parent-window=0`; the extension sends `hello` with protocol version 1 and a persistent profile UUID, receives `ready` and `command`, and returns `result` or `stop`; the app publishes `port` and `token` in `%LOCALAPPDATA%/HeyClicky/BrowserBridge/connection.json` (or under `HEYCLICKY_DATA_DIR`); its local server exposes `browser_poll` and `browser_reply` over authenticated loopback HTTP/MCP. This turn observed two host processes connected to the app's loopback port.

Unknown: the installed native host is NativeAOT and has no CLI metadata or matching PDB in the installed/recovery folders. Its original implementation and exact retry/timing/framing limits cannot be recovered from the currently available evidence. The source below is therefore an evidence-bound reconstruction, not a decompilation or proof of exact equivalence.

## Design

Add a dependency-free .NET 9 console project. Keep Chrome's length-prefixed JSON framing separate from the authenticated loopback MCP client and the host session coordinator. The coordinator validates the extension hello, polls the app while listening for extension replies, forwards commands without reshaping them, and maps results/stops back to the corresponding MCP tools. The main recovered app build will stage the rebuilt helper and its runtime files in the folder expected by `ClickyBrowserBridge`.

## Constraints

- Use only the installed HeyClicky files and recovered source as product evidence; do not fetch vendor source or packages.
- Keep helper stdout exclusively for native-messaging frames; diagnostics go to stderr.
- Restrict transport to IPv4 loopback and the bearer token from the app-created connection file.
- Keep the installed app and installed helper binaries unchanged during testing.
- Preserve third-party licensing; the new helper source is a reconstruction and does not change licenses for bundled runtimes.

## Verification

Test frame decoding/encoding, malformed/oversized frames, MCP request authentication and response decoding, and a full host-session hello/command/result/stop exchange against an in-memory bridge. Build the helper and full recovered solution. A live Chrome interaction remains a separate runtime gate.
