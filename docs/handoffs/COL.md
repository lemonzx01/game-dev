# Handoff COL — towns found daughter towns (Claude Code, 2026-12-08)

State: CLAIMED / IN PROGRESS. Branch `feat/COL-colonies`, worktree `worktrees/COL-claude`.

**Depends on MKT** (`feat/MKT-markets`): branched from its tip because both change `SimulationWorld.Settlements.cs` and the
state schema. Merge MKT first.

Goal: K21 (migration and ruins never happen in the opening, one town per faction). A grown town sends settlers to found a
daughter town nearby, with food, wood and coins carried from the parent's store (no value from nothing), a bounded site
search, and no ping-pong with migration. Off by default; on in the realism preset. K22 (ruins are permanent) stays the
owner's design question.
