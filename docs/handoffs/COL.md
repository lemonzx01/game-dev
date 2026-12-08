# Handoff COL — towns found daughter towns (Claude Code, 2026-12-08)

State: PAUSED (design only, no code). Branch `feat/COL-colonies`, worktree `worktrees/COL-claude`.

**Depends on MKT** (`feat/MKT-markets`): branched from its tip because both change `SimulationWorld.Settlements.cs` and the
state schema. Merge MKT first.

Goal: K21 (migration and ruins never happen in the opening, one town per faction). Draft design:
`docs/design/COL-colonies.md` (trigger: grounds full; goods moved from the parent, nothing from nothing; bounded site search;
cooldown; cap on towns).

Why paused: 240-day probes show towns grow until their grounds are full (days 90–150) and that the wild collapses before
then (K36). Colonies would remove the only brake on population, and could not be A/B measured against a collapsing baseline.
Resume after K36 is fixed; rebase on that fix.
