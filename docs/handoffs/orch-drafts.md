# Orchestrator drafts (rescued 2026-11-24)

Uncommitted work recovered from the retired agent-orchestrator worktrees before they were deleted. Drafts only: not reviewed, not wired into main. Based on T002 contracts (2174122).

| Draft | Origin branch | Files | Use |
|---|---|---|---|
| T007 Godot game project | orch/T007-claude-… | Game/** | Start point for T007; update for T003 contract (WorldSnapshot.Time, ReadMap) |
| Save schema draft | orch/SUB-T013-SCHEMA-codex-… | docs/SAVE_SCHEMA_DRAFT.md, docs/handoffs/SUB-T013-SCHEMA.md | Input for T013 |
| Mock scenarios | orch/SUB-T006-MOCK-claude-… | docs/MOCK_SCENARIOS.md | Input for T006/T014 scenarios |

## Status lines those agents wrote into PROGRESS.md / TASKS.md (not applied)
```diff
-T001 DONE. A007 revision 2 Accepted. T002 DONE (Release build + 7/7 runtime acceptance test groups passed on Windows Host). Ready for T003+ parallel development.
+T001 DONE. A007 revision 2 Accepted. T002 DONE (Release build + 7/7 runtime acceptance test groups passed on Windows Host). Ready for T003+ parallel development. T007 REVIEW: Godot project/bridge/renderer/camera code written against the real (still-empty) T002 `SimulationWorld`; build/editor-open NOT RUN (no tool-execution permission in that session); T003 integration still pending.
+**2026-11-24 | Claude Code | T007 REVIEW | orch/T007-claude-20261124-163024-36149b | code written, build/test NOT RUN**
-| T007 | Must | Antigravity | Godot project, map renderer, camera, simulation bridge | T001; N3; integrate T003 | actual snapshots displayed, camera/input independent of state, placeholders allowed; events via ReadEvents cursor (N3) | TODO |
+| T007 | Must | Antigravity | Godot project, map renderer, camera, simulation bridge | T001; N3; integrate T003 | actual snapshots displayed, camera/input independent of state, placeholders allowed; events via ReadEvents cursor (N3) | REVIEW |
+**2026-11-24 | Claude Code | SUB-T006-MOCK DONE | orch/SUB-T006-MOCK-claude-20261124-162057-880785 | docs only**
+## Parallel prep work (independent of Mandatory Dependencies)
```
