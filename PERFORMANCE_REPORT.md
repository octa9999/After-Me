# Performance Report

Updated 2026-11-24. No performance improvement is claimed without a measured baseline.

## Current evidence

- Local core-memory prompt construction uses deterministic token overlap and caps its own output at 1,800 characters for nonempty task requests.
- Onboarding proposal generation is deterministic, adds no model call, and stores user-authored answers separately until the user reviews and saves the profile.
- `OpenClickyContractChecks` passed the local memory relevance/bound contract.
- The Codex app-server smoke test previously passed initialization, login URL, account/usage, model listing, and one turn response. This is functional evidence, not a latency benchmark.
- No comparable baseline/post-change measurements for user-visible latency, Codex usage, token counts, model-call counts, or memory retrieval time have been collected.

## Measurement plan

Record task ID, request size, retrieved context size, model, provider-reported usage when available, model-call count, time-to-first-event, total duration, and outcome. Compare the same deterministic test prompts before and after retrieval changes. Do not infer token counts from characters or claim savings from a prompt cap alone.
