# Browser tabs and control

`bsk_session` action `start` creates an Agent Window in the connected browser profile. Use it by default so the user can see the task. `bsk_tabs` action `list` shows tabs in the user window, agent window, or both.

Use the Agent Window for a new task. Borrow a user tab only when the user explicitly asks you to work in that tab and confirms BrowserSkill's borrow prompt. Do not navigate the user's unrelated tabs or close tabs you did not create.

Before interacting with a shared tab, sync the session and pass the latest `context_id`; provide the matching `observation_id` when the tool requires it. Re-sync after navigation and before acting on new page state.

Stop the BrowserSkill session when work ends. If the user pauses or takes control, wait for handback and sync again before continuing.
