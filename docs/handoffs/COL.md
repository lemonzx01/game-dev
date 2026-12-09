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

**Update 2026-12-09.** LR (herds starving on grounds they had grazed bare), MKT, RG and PP are merged to main. PP was
closed without a fix (owner decision C), so K36 (wolves die out on long runs) stays as known behaviour and no planned task
fixes it; on main the prey mostly survive (at day 240 deer are gone on 4 and rabbits on 6 of 20 worlds). The owner sets
the new resume condition: resume on main with K36 as known behaviour, or wait for a pack-model or D task (PP report,
"Decision"). When resumed, rebase on main: its state schemas are LR 30, MKT 31 and RG 32, so COL takes 33, not the 31 its
design plans, and re-pins the golden.
