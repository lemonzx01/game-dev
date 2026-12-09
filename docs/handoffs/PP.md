# Handoff PP — predator–prey balance (Claude Code, 2026-12-09)

State: CLOSED (2026-12-09) by the owner's decision C; acceptance not met. Merged to main 2026-12-09 (e750dd3, the report,
this handoff and the WorldReport measures), not pushed; K36 is in KNOWN_ISSUES. History before the merge: Option A (wolves arrive from the map
edge) is taken out (revert e33afad). The branch now carries the report, this handoff and the WorldReport wild-wolf
measures; its code is otherwise LR's. Not merged, not pushed: merge after LR, with the owner's approval. At
integration: K36 into KNOWN_ISSUES (the row is in the report, section "Decision"; it is the K36 that LR's handoff asks
for, so it is the only K36 row, replacing any added with LR), a PP row in TASKS.md (closed, acceptance not met) and a
PROGRESS.md log entry. COL (`feat/COL-colonies`, paused) resumes only "after K36 is fixed" (`docs/handoffs/COL.md`,
`docs/design/COL-colonies.md`); with K36 kept as known behaviour, the owner sets COL's new resume condition (on LR and
PP with K36 as known behaviour, or after a pack-model or D task). Agent: Claude Code. Branch `feat/PP-predator-prey`, worktree `worktrees/PP-claude`.

**Owner decision (2026-12-09, second): C.** Asked to choose between C (recommended), A with a prey check, A as built, a
pack-model task and D, the owner answered "เอาที่นายแนะนำอะ". A is reverted (e33afad): Simulation, Game and
Simulation.Tests are identical to `feat/LR-longrun` 498eb2a again, the state schema is LR's 30 and the golden hash LR's
`BE7EB41E…`. Checks after the revert: Simulation.Tests 248/248; `Headless 42 100` prints the pinned line; the Game
solution builds with 0 warnings; the 7 Godot acceptance scenes pass; WorldReport builds (one old warning).

**Option A built (2026-12-09), then taken out (e33afad): acceptance NOT MET.** Report section "Option A". `BodyConfig.ArrivalSpecies` (the realism
preset sets the wolf when the species table has a breeding, wild wolf): at the first tick of each year with no wild
adult pair left, a female and a male arrive on one grass or forest edge tile of the main land, more than 18 tiles from
towns and 8 from other wolves, picked by a stateless hash of (seed, year). Event `EntityArrived` (208), critical, kept in
the history, shown in the event feed. State schema 32, golden `03C13369…`; Simulation.Tests 259/259 (11 PP groups, each
of 10 rule mutations caught); the 7 Godot acceptance scenes passed.
- 20 worlds × 240 days against LR: a wild pair at day 240 on 8 worlds (LR 0), but 7 of them had a pair arrive on day 224.
  Each pair breeds once and starves within weeks; sheep −35 per world (t −3.9), rabbits gone on 8 worlds (LR 6),
  starvation +11.8 (all wolves), predation +47.
- Where the prey is when the arrivals come: by day 56 most surviving deer and rabbits are town herds (77–100 % of living
  deer tamed on 8 traced worlds) and little wild prey is left outside town grounds. Traced arrivals: 8 of 17 mothers
  starve a day after their litter, 11 of 34 wolves die in fights. Without deer and rabbit taming as many arrivals starve
  (32 against 31 wolves per world), so taming is not the cause on its own.
- Screens (report, "Screens"): without deer and rabbit taming the founders boom higher, eat the wild deer and rabbits
  out on more worlds and still die out, and arrivals then eat much of the rest; a prey check (arrive only while 8 wild
  prey live outside towns) removes most of A's sheep cost and starved wolves but not its deer or rabbit cost; on a
  256 × 256 map with the same two towns the 29 founders reach 66–110 wild wolves (86 on average) and every wolf is dead
  between days 70 and 133, with or without arrivals. Deer and rabbit taming does not decide whether wolves last; it
  decides where the surviving prey lives and on how many worlds deer die out (4 with taming, 12 without).
- Scratch tools for option A, outside the repository in the session scratchpad: `lh/runA.sh` and `lh/runBig.sh`
  (256 map) with the `wr-A` WorldReport build; `lh/species/notame.json` (no deer and rabbit taming); the prey-check
  build in `aprey/` (`PP_PREY_MIN`); `lh/screen.py`, `lh/mdtable.py`, `lh/course.py` and `lh/arrivals.py` for the
  tables; `mutate.py` for the 10 rule mutations; outputs in `lh/out/` under LR, A, LT, AT, AP, L256, A256, prey and
  traceA.

**First variants (behaviour options, caps, litter limit): acceptance NOT MET; none kept.** Report:
`docs/reports/PP-predator-prey.md`. The LR baseline and
seven variants (wolves kept out of town grounds, roaming and pup changes, a head cap of 10, a yearly litter limit, litters
of 3, no taming of adults, spread founder ages) ran 20 worlds × 240 days: no variant keeps a wild breeding pair to the end
on any world, and every variant leaves fewer deer, sheep and rabbits than LR. Main findings: on LR the towns' guards are
what holds the wolves down (wolves walk into grounds to drink and eat and are killed in or just outside them); a head cap
locks the age structure (the founders and first litters fill it, then all turn elder together); births run below deaths
(2.94 against 3.56 per 100 wolf-days on LR), and the wolf's life history (70-day life, about two breeding seasons, usually
one litter of 2 per season) leaves little room for a population this small.

On this branch: `Tests/WorldReport/Program.cs` reports wild wolves (`wildWolves`, `wildWolfPeak`, `wildAdultFemales`,
`wildAdultMales`, `wolvesTamed`) in SUMMARY; the report and this handoff. Option A (schema 32, golden `03C13369…`,
Simulation.Tests 259/259) and its arrival fields in SUMMARY were reverted (e33afad); `git show 85dd70c` has them. The
removed behaviour options are described in the report for a rebuild.

**Option B screened (2026-12-09): not met; nothing kept.** The owner chose B, changing the wolf's life history. About 20
wolf variants ran on seeds 1–6 × 240 days, with no code change:
- life 100–168 days, adult at 8–11, a 10–39 day wait between litters, litters of 1–2, appetite 20–50 %;
- carcasses lasting 2, 4 or 6 days;
- both on LR's behaviour and with the behaviour options rebuilt from the saved patch.

None keeps a wild breeding pair to day 240 on any world. The wolves die in one of three ways: inside the gameplay
limits they starve; eating less, the towns kill them; with the options, they boom and eat the rabbits out.

Scratch tools, outside the repository, in the session scratchpad: `lh/` holds the species variants, the job lists and
`lhsum.py`; `wr-opt/` and `sim-opt/` hold the options build. Tables are in the report, section "Option B".

**Owner decision (2026-12-09, first): option A.** Asked to choose between A, C and D with A recommended, the owner answered
"เอาที่นายแนะนำอะ". So when a map had no wild breeding pair left, a wolf pair would arrive from outside at the map edge.
This was the owner's agreement to the acceptance exception "no immigration at the map edge unless the owner agrees". It
was built as a realism option on this branch (85dd70c, reverted in e33afad); see "Option A built" above.

The options not chosen then (C was chosen in the second decision, above):
- C. Accept that wolves die out on long runs.
- D. Make the prey carry a few wolves.

**Stacked on LR** (`feat/LR-longrun` 498eb2a, unmerged): LR changed `RoamsForNeeds` and lets hungry sheep graze outside their
pen, both of which this task touches, and the A/B baseline is LR, not main. Merge LR first.

Problem (K36 at integration, see `docs/reports/LR-longrun.md` findings 3 and 7): on long runs (realism preset) wolves eat
every herbivore within reach and then starve; every one of 20 worlds loses its wolves by about day 70–140 (every wolf,
tamed ones included, between day 71 and day 141 on the LR baseline here), and prey that survive do so only after the
wolves are gone. Prey breed in spring and summer only; wolves hunt all year.

Areas, net of the revert: Tests/WorldReport, docs/reports/PP-predator-prey.md, docs/handoffs/PP.md (option A had also
touched Simulation, Game/Presentation/EventFeed.cs and Tests/Simulation.Tests). Not TASKS/PROGRESS/KNOWN_ISSUES
(integration).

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

Schema chain: MKT, LR and RG each take 30; at integration the schemas are renumbered in merge order and the golden
re-pinned. PP has no schema change of its own now (A, which used 32, is reverted), so merging it after LR needs no
re-pin.
