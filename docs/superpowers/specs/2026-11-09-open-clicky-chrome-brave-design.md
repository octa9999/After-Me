# Open Clicky Chrome and Brave Setup

## Intent

Make the BrowserSkill extension easy to install in Chrome and Brave, and let the user direct each task to the intended connected browser by saying “Chrome” or “Brave.” Keep existing Open Clicky conversations, background work, and scheduled routines available across normal app restarts.

## Current state

- Open Clicky starts and monitors one BrowserSkill daemon. The extension already reconnects to it automatically.
- BrowserSkill supports multiple Chromium extension instances and accepts an explicit instance ID when creating a browser session.
- Open Clicky’s setup card and task instructions currently assume Brave; the runtime drops BrowserSkill instance IDs and labels from its status model.
- The extension is packaged inside the installed app, making Chrome’s Load unpacked step inconvenient.
- Codex threads and routine definitions persist. Routine schedules run while the PC is awake and Open Clicky is running. A full app exit interrupts live execution; restart restores the conversation/routine record and future routine execution, not an in-flight browser action.

## Product behavior

1. Keep one Open Clicky Browser extension package and expose a stable `Desktop\Open Clicky Browser Extension` folder with clear Chrome and Brave installation instructions. Settings can open `chrome://extensions` or `brave://extensions` and show the folder path.
2. Show all connected BrowserSkill profiles with browser type, optional profile label, extension version, and connection status. Let the user label each profile as Chrome or Brave when Chromium reports a generic name. Preserve each BrowserSkill `instance_id` as the stable routing key.
3. For each task, honor an explicit Chrome or Brave request by selecting the matching connected profile. If only one profile is connected, use it automatically. If multiple profiles match ambiguously, use the saved preferred profile when present; otherwise ask the user which profile to use. Pin a task’s selected profile for its lifetime so follow-ups do not migrate mid-task.
4. Keep the existing Codex thread and routine persistence. Routines continue on schedule while Open Clicky remains running and Windows is awake; do not add a service or hidden always-on automation process.
5. Keep BrowserSkill local pairing and identity-verification controls intact. Do not make an unverified connection appear verified or silently disable security warnings.

## Design calls

- Browser choice is expressed in the task (“use Chrome” / “use Brave”) and supported by user-assigned profile aliases; an optional default profile setting handles prompts that name no browser.
- BrowserSkill’s own `bsk_session` browser selector receives the extension instance ID. UI labels are descriptive only and never used as the security identity.
- The Desktop extension folder is copied from the installed package without deleting user-added files; its installation guide explains the one-time Load unpacked step.
- “Persistent sessions” means durable Codex conversation/task history and saved routine definitions, with active work remaining alive in the app/tray. An app crash or explicit exit does not promise to resume an in-flight browser action.

## Non-goals

- No second browser automation engine or duplicate extension.
- No silent Chrome/Brave extension installation; Chromium requires the user to enable/load the unpacked extension.
- No bypass of BrowserSkill pairing, account security, or per-site confirmation.
- No background Windows service, always-on screen capture, or new scheduler implementation.

## Acceptance checks

- Desktop extension folder contains the packaged manifest and runtime files plus an installation guide.
- Settings offers Chrome and Brave extension pages and accurately lists connected profiles.
- Tasks can explicitly target Chrome or Brave when both are connected, and use a single connected profile without asking.
- In-flight tasks retain their selected browser; Codex threads and routines remain persisted as before.
- Existing routine scheduling behavior remains unchanged, including the awake/open requirement.
