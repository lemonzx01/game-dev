# Handoff PP — predator–prey balance (Claude Code, 2026-12-09)

State: IN_PROGRESS. Agent: Claude Code. Branch `feat/PP-predator-prey`, worktree `worktrees/PP-claude`.
**Stacked on LR** (`feat/LR-longrun` 498eb2a, unmerged): LR changed `RoamsForNeeds` and lets hungry sheep graze outside their
pen, both of which this task touches, and the A/B baseline is LR, not main. Merge LR first.

Problem (K36 at integration, see `docs/reports/LR-longrun.md` findings 3 and 7): on long runs (realism preset) wolves eat
every herbivore within reach and then starve; every one of 20 worlds loses its wolves by about day 60–140, and prey that
survive do so only after the wolves are gone. Prey breed in spring and summer only; wolves hunt all year.

Areas: Simulation (predation, breeding, species data), Tests/Simulation.Tests, Tests/WorldReport (if a measure is missing),
docs/reports/PP-*.md. Not TASKS/PROGRESS/KNOWN_ISSUES (integration).

Acceptance (fixed 2026-12-09, before design; realism preset, WorldReport opening, 20 seeds × 240 days, against LR):
- wild wolves alive at day 240 on at least 15 of 20 worlds (LR: 0 of 20); a closed 128 × 128 map with towns cut out holds
  only a handful to a few tens of wolves, so some extinctions are chance; misses are reported, not tuned away. Counted:
  wolves not tamed to a town (clarified 2026-12-09: tamed wolves live in towns and breed there, so counting them would let
  a variant that pushes wolves into towns pass), with at least one adult of each sex;
- peak wolf count bounded (reported per world; no boom to several times the opening's 6 followed by a crash);
- deer and rabbits extinct on no more worlds than LR (LR: deer 4, rabbits 6); sheep alive and starvation deaths not worse
  than LR (paired, within noise);
- no animals from nothing (no immigration at the map edge unless the owner agrees);
- Default options unchanged (golden hash moves only with the schema); save/load continues identically; step time not
  measurably worse (timed one run at a time).

Schema chain: MKT 30 and LR 30 (whichever merges second goes to 31); PP adds options on top of LR, so PP takes the next
number after both (31 if MKT is not merged first, else 32), regenerating the golden hash.
