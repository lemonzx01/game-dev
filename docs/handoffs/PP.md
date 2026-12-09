# Handoff PP — predator–prey balance (Claude Code, 2026-12-09)

State: BLOCKED on an owner decision (2026-12-09). Agent: Claude Code. Branch `feat/PP-predator-prey`, worktree
`worktrees/PP-claude`.

**Result: acceptance NOT MET; no simulation change kept.** Report: `docs/reports/PP-predator-prey.md`. The LR baseline and
seven variants (wolves kept out of town grounds, roaming and pup changes, a head cap of 10, a yearly litter limit, litters
of 3, no taming of adults, spread founder ages) ran 20 worlds × 240 days: no variant keeps a wild breeding pair to the end
on any world, and every variant leaves fewer deer, sheep and rabbits than LR. Main findings: on LR the towns' guards are
what holds the wolves down (wolves walk into grounds to drink and eat and are killed in or just outside them); a head cap
locks the age structure (the founders and first litters fill it, then all turn elder together); births run below deaths
(2.94 against 3.56 per 100 wolf-days on LR), and the wolf's life history (70-day life, about two breeding seasons, usually
one litter of 2 per season) leaves little room for a population this small.

On this branch: `Tests/WorldReport/Program.cs` reports wild wolves (`wildWolves`, `wildWolfPeak`, `wildAdultFemales`,
`wildAdultMales`, `wolvesTamed` in SUMMARY); the report and this handoff. Simulation is LR's (schema 30, golden
`BE7EB41E…`, Simulation.Tests 248/248). The removed options are described in the report for a rebuild.

**Option B screened (2026-12-09): not met; nothing kept.** The owner chose B, changing the wolf's life history. About 20
wolf variants ran on seeds 1–6 × 240 days, with no code change:
- life 100–168 days, adult at 8–11, a 10–39 day wait between litters, litters of 1–2, appetite 20–50 %;
- carcasses lasting 2, 4 or 6 days;
- both on LR's behaviour and with the behaviour options rebuilt from the saved patch.

None keeps a wild breeding pair to day 240 on any world. The wolves die in one of three ways: inside the gameplay
limits they starve; eating less, the towns kill them; with the options, they boom and eat the rabbits out.

Scratch tools, outside the repository, in the session scratchpad: `lh/` holds the species variants, the job lists and
`lhsum.py`; `wr-opt/` and `sim-opt/` hold the options build. Tables are in the report, section "Option B".

**Owner decision needed:**
- A. Wolves arrive from the map edge when no wild pair is left. Needs the owner's OK; one task.
- C. Accept that wolves die out on long runs. PP closes as not met; K36 goes to KNOWN_ISSUES.
- D. Make the prey carry a few wolves: prey breed on more days, have larger litters, or have refuges. Untested, and it
  changes other species.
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

Schema chain: MKT 30 and LR 30 (whichever merges second goes to 31). As it stands PP changes no simulation code and needs
no schema number; any option added after the owner's decision takes the next number after both.
