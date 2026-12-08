# Handoff PP — predator–prey balance (Claude Code, 2026-12-09)

State: IN_PROGRESS. Agent: Claude Code. Branch `feat/PP-predator-prey`, worktree `worktrees/PP-claude`.
**Stacked on LR** (`feat/LR-longrun` 498eb2a, unmerged): LR changed `RoamsForNeeds` and lets hungry sheep graze outside their
pen, both of which this task touches, and the A/B baseline is LR, not main. Merge LR first.

Problem (K36 at integration, see `docs/reports/LR-longrun.md` findings 3 and 7): on long runs (realism preset) wolves eat
every herbivore within reach and then starve; every one of 20 worlds loses its wolves by about day 60–140, and prey that
survive do so only after the wolves are gone. Prey breed in spring and summer only; wolves hunt all year.

Areas: Simulation (predation, breeding, species data), Tests/Simulation.Tests, Tests/WorldReport (if a measure is missing),
docs/reports/PP-*.md. Not TASKS/PROGRESS/KNOWN_ISSUES (integration).

Acceptance (draft, to be fixed after diagnosis): 20 seeds × 240 days vs LR: wolves alive at day 240 on most worlds; deer
and rabbits not extinct on more worlds than LR; sheep not worse; starvation not worse; step time unchanged; Default options
unchanged; save/load safe.
