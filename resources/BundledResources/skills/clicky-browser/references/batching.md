# Browser action batching

Use `bsk_plan` only for actions already decided from the latest `bsk_session` sync. It accepts up to 20 known steps and returns a synchronized state. Stop the plan where a new observation is needed to choose what to do next.

- Pass the latest `context_id` and target refs from the current observation.
- After navigation, sync again because the previous refs are stale.
- Use a separate action for anything consequential and ask the user first.
- If a step fails or its effect is unknown, inspect the returned state before continuing; never repeat the uncertain step.
- After the final action, verify the requested result in the page and let the same Codex task summarize it.
