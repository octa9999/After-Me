# Clicky Autonomous Execution — Design Notes

## Goal
A text or voice follow-up continues the existing job and workspace by default. Agents act on safe, reversible work, inspect failures, switch to safe alternatives, and keep going until they have a verified result or a concrete user-only blocker.

## Behavior
- A plan or setup narration is not completion; an automatic continuation resumes the same task and thread.
- Failed commands and unfinished setup statements trigger bounded recovery even when phrased as obligations (for example, “I should create…”).
- Follow-up messages continue the selected job; the user can intentionally branch with `new task:`.
- Browser, desktop, shell, and file actions must verify outcomes. Do not invent results or claim a tool ran when it did not.
- Actions that publish, send, purchase, delete, grant access, or otherwise have external consequences retain their required user confirmation.

## Scope
This pass fixes continuation gaps and makes the continuation/new-task behavior clearer in the composer. Real live website and desktop actions remain subject to connected tools and observable evidence.
