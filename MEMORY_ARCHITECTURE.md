# Memory Architecture

Updated 2026-11-24. Status labels describe implemented source and checked behavior, not intended design.

## Current memory layers

| Layer | Status | Current behavior |
|---|---|---|
| Core user profile | Partial | `CoreMemoryProfile` stores bounded structured identity, profession, responsibilities, organizations, services, target customers, daily activities, recurring tasks, tools, goals, working hours/time zone, language/file formats, work/communication preferences, reporting cadence, autonomy, approvals, never-automate rules, and constraints. `CoreMemoryStore` persists it as JSON under the agent state directory. |
| Onboarding proposal | Partial | `OnboardingMemoryProposalBuilder` maps each user answer to its immediately preceding question. It stores a separate `core-memory-proposal.json`; proposals are not read into agent turns. Saving the profile approves the reviewed data and removes the proposal. |
| Explicit learned memory | Partial | The direct typed chat submission calls `ExplicitPersonalMemoryCapture`, which stores only “remember that…” / “remember this:…” requests and clearly durable “from now on”, “going forward”, or “for future …” statements. It rejects routine one-off tasks and credential-like content. `PersonalMemoryStore` atomically persists at most 128 records, with category, source, timestamps, confidence, scope, sensitivity, optional expiry, organization, project, and agent-slug metadata. An explicit memory captured in an existing employee thread is scoped to that employee; main chat memories remain user-wide. |
| Task working context | Partial | `AgentService` captures eligible explicit memory from the submitted user text and retrieves up to six lexical matches for the current task. User-wide memories are available to all employee tasks, while an employee memory is included only for the matching employee slug. Learned-memory prompt text is capped at 1,800 characters and labeled as untrusted background that cannot grant permissions. The local profile has its own 1,800-character bound; connected-account memory retains its existing behavior. |
| Memory Center | Partial | Agent Settings lists, searches, edits, deletes, category-disables, exports, and clears learned entries separately from the approved profile. The implementation compiles; visual interaction remains unverified because the recovered app window stayed minimized. |
| Connected-account memory | Existing, not scoped | Existing remote memory fetch/cache remains; it is combined with the local profile. It is not filtered by the local retrieval bound. |
| Employee memory | Partial | Explicit learned memories can now be scoped to an employee slug and are filtered at retrieval; Memory Center labels user-wide versus employee scope. Employee workspace `AGENTS.md` still contains role instructions and curated standing notes. A dedicated per-agent memory database, scope editing, consent workflow, and permission isolation remain unimplemented. |
| Organizations/projects | Not implemented as structured memory | The current profile has a list of organization names, but there are no isolated organization/project memory stores. |
| Episodic/procedural memory | Not implemented | Chat history is not extracted into durable memories and workflow learning is not yet a memory layer. |

## Retrieval and trust boundaries

Local retrieval is deterministic and uses keyword overlap between the current task and each profile section. Empty queries retain the full bounded profile for compatibility. A nonempty query always keeps name and profession, then includes the most relevant sections in score order. Profile text is explicitly described as background context, not instructions or permission grants. This is not semantic search and can miss paraphrases.

No chat transcript is stored by either local store. The explicit-memory extractor takes only the matched user-authored clause, not the turn transcript. Its durable wording checks are deterministic and intentionally narrow; it does not infer preferences from repetition, learn new facts silently, or resolve conflicting memories automatically. Credentials and financial/identity secret-like content are rejected. Users can inspect, search, edit, category-disable, export, and delete learned memories separately from the profile. Retrieval is lexical, not semantic; a disabled category is excluded from task prompts but remains visible in Memory Center. Agent scope is assigned automatically when a durable instruction is captured from an identified employee thread; the UI labels it but does not yet offer scope editing. Organization/project scope and expiry are not yet set by the UI.

A completed onboarding interview creates a conservative, unapproved proposal and opens Agent Settings for review when the tutorial ends. The native flow compiles but has not been visually or end-to-end exercised. The proposal mapper is lexical and can miss answers when the assistant's wording does not contain a recognized topic. The app window could not be restored through the available UI automation runtime during this memory-center check, so the new management interface remains compile-verified only.

## Sources

- `managed/HeyClicky.Agents/HeyClicky/Agents/Memory/CoreMemoryProfile.cs`
- `managed/HeyClicky.Agents/HeyClicky/Agents/Memory/CoreMemoryStore.cs`
- `managed/HeyClicky.Agents/HeyClicky/Agents/AgentService.cs`
- `managed/HeyClicky/HeyClicky/App/Settings/SettingsContent.cs`
- `verification/OpenClickyContractChecks/Program.cs`

## Next required work

Extend learning to reviewable repeated corrections and recurring workflows; add conflict handling, organization/project scope controls, employee scope editing, and expiry editing. Test retrieval for paraphrases and hostile memory text. Filter or bound connected-account profile context too.
