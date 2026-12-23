# Browser connection troubleshooting

- If the `open_clicky_browser` MCP server is missing, do not claim that browser work started. Open Clicky's Browser settings provide extension setup and connection status.
- If `bsk_session` cannot start because Brave or the extension is disconnected, stop browser actions and tell the user the specific connection error.
- If a page is still loading, use `bsk_page` to wait for a concrete page condition, then sync and inspect it.
- If a ref is stale or a page navigated, sync again and choose a new ref. Never reuse refs from the previous document.
- If an action reports an unknown outcome or a pending native dialog, inspect/sync and follow the tool's recovery instructions. Do not repeat the action.
- If the user takes control or pauses the session, wait for handback and sync before continuing.
- If a login, CAPTCHA, security prompt, or permission request needs the user, use `bsk_assist` to ask for help and wait. Never bypass the step.
- Once BrowserSkill reports a tool error, continue only if a safe supported recovery is clear; otherwise report the blocker without claiming success.
