# Handoff COL — towns found daughter towns (Claude Code)

State: REVIEW (2026-12-10; the third review's fixes 2026-12-12; rechecked and approved by Antigravity 2026-12-16). Branch `feat/COL-colonies`, worktree `worktrees/COL-claude`, built on main 66244f4; committed on
the branch only: not merged, not pushed.

Goal: K21. Migration and ruins never happen in the opening, which has one town per faction, and towns stop growing once
their grounds hold no more house sites (days 90–150). Design: `docs/design/COL-colonies.md`. Report:
`docs/reports/COL-colonies.md`. Decision: A020.

History: paused 2026-12-08 because the 240-day baseline collapsed (K36). On 2026-12-09 LR, MKT, RG and PP were merged to
main; PP closed without a fix, so K36 (wolves die out on long runs) stays known behaviour and is not a COL criterion.
Resumed 2026-12-10 (the owner said to continue).

## Acceptance (fixed 2026-12-10, before the code)
Measured with `Tests/WorldReport`, realism preset, seeds 1–20 × 240 days, this branch against main 66244f4 (same command).
1. **Colonies happen when the grounds are full:** at least one colony on ≥ 15 of 20 worlds. A tested rule: a town founds a
   colony only while it has unsettled adults and no house site left (no unfinished house either).
2. **Colonies live:** at least half of the colonies founded by day 200 are still lived in on day 240.
3. **Nothing from nothing:** tests show the parent's food, wood and coins fall by exactly what the colony receives (the
   amounts are in the events), the colony's crops start at 0, and the T015 food and wood ledger holds with colonies on.
4. **Not worse than main:** worlds where deer, sheep or rabbits are gone on day 240 — each at most main + 2 (of 20); the
   starvation share of all deaths at most main + 5 points; both opening towns lived in on day 240 on at least as many
   worlds as main. Wolves (K36) are reported, not judged.
5. **Default options unchanged:** Default options never found a colony; the realism preset with colonies off gives
   day-by-day state digests identical to main; the golden hash moves only with state schema 33.
6. **Save/load:** a world saved while settlers walk to their new town continues with identical state hashes, and a
   full-preset sweep that reloads every 97 ticks over colony foundings matches the uninterrupted run.
7. **Bounded cost:** a town's daily colony pass does a bounded amount of work (cell visits and path checks counted in a
   test); step time is reported against main.

## Result
All seven criteria are met on the final code (measured again on 2026-12-12 with the third review's fixes); the numbers and how each was measured are in the report.
1. A colony on **20 of 20** worlds: 119 colonies, the first on day 84–147. The grounds-full rule is tested (COLTests, the
   "no colony while…" group).
2. **106 of 106** colonies founded by day 200 lived in on day 240; all 119 were.
3. COLTests Founding and Ledger: exact transfers as reported by `ColonySupplied` and `ColonyFounded`, crops at 0, the
   T015 ledger over the following days.
4. Deer gone on 3 worlds (main 6), sheep 2 (2), rabbits 6 (5; the limit is main + 2, and the first measurement had 7); starvation 5.8% of deaths
   (main 5.1%); both opening towns lived in on 20 worlds (main 20). Wolves gone on 20 of 20, as on main (K36).
5. The Defaults test. With colonies off, every daily WorldReport row was identical to main's on 20 of 20 worlds: animals
   and people by species, births, deaths by cause, each town's stocks, people and houses, action starts, events and
   trade. The SUMMARY also matched. The binary state hash cannot match main's, because schema 33 adds fields. The golden
   hash moved once, with schema 33.
6. The SaveLoad test; the seed-3 sweep saving and loading every 97 ticks over 160 days (5 colonies) is identical to the
   straight run (on 77ae890; not run again after the third review).
7. BoundedWork asserts exact work counts. Step time, measured on seeds 1–3 one run at a time:
   - no more than main before colonies (0.119 against 0.152 ms a step, the same work);
   - 1.12 times main over the whole run (0.725 against 0.646 ms; 2.45 times before the third review's fix);
   - 1.55 times main over days 161–240, with 2.4 times the people (3.6 times before);
   - the worst p99 of a day was 92.9 ms on one day (main 16.5): a pause of the machine, not the world (the same world's
     other run has no such days; see the report).

The 20 worlds were run again on 2026-12-12 with the third review's fixes. Before that they ran on the build after the
first review; the second review's fixes do not change the realism preset: 77ae890's seed-3 daily state hashes over 160 days are byte-identical to that build's, straight and reloading.

## Changes
- `Simulation/SimulationWorld.Colonies.cs` (new):
  - `ColonyConfig` and the daily pass (`TickColonies`);
  - the settlers and their share of the stores;
  - the site search: flood fill cut to the map, the first house site no other town can take (`ColonyHouseReach`), and
    work counters;
  - names; `PeopleMoveTowns`.
- `SimulationWorld.Settlements.cs`:
  - `Settlement.ParentId` and `LastColonyTick` (saved, checked on load); `SettlementView.ParentId`.
  - `Found` split into `FarFromTowns`, `FreePlotCells` and `CreateTown`, which gods and colonies share.
  - For god Found too: plots never take a settlement's centre, Found refuses a centre on a farm plot (`Occupied`), and
    names are stored as a save reads them back.
- `SimulationWorld.Economy.cs`: the colony pass at the end of the daily economy, after migration.
- `SimulationWorld.Housing.cs` (`IsHouseSite` for any centre), `SimulationWorld.Trade.cs`, `SimulationWorld.Save.cs`:
  - the R5 rules that assumed only migration moves people now key on `PeopleMoveTowns` (migration or colonies): children
    joining a parent's house, a newcomer on the road not guarding, a tamed animal's feeder in another town;
  - test hooks; state schema 33.
- `SimulationWorld.Paths.cs`: a terrain change drops the towns' kept house sites.
- `SimulationWorld.cs`: the colony options in the state hash.
- `SimulationOptions.cs`: `Colonies`; colonies need HouseCost > 0 and a town radius of 4 or more.
- `SimulationWorld.Sleep.cs`: the realism preset turns colonies on.
- `Core/Commands.cs`: `ColonyFounded` 265, `ColonySupplied` 266.
- `Game/Presentation/EventFeed.cs`: two feed lines.
- `Tests/Simulation.Tests/COLTests.cs` (new, 17 groups); `Program.cs` (registration, golden hash re-pinned for schema
  33).
- `Tests/WorldReport`: `--no-colonies`, `--hashes N` (save and load every N ticks, one state hash a day), colony counts,
  towns lived in, ruins, and R5 migrations (`MigratedR5`) and colonists apart in the SUMMARY and the events table.
- `docs/DECISIONS.md` A020; `docs/design/COL-colonies.md`; `docs/reports/COL-colonies.md`.

## Tests
- `dotnet run --project Tests/Simulation.Tests -c Release`: 285/285 groups, including the 17 COL groups (279 and 11
  before the third review).
- `Game/Game.sln`: 0 warnings, 0 errors.
- The 7 Godot acceptance scenes pass. Effects also prints a stack trace from loading an image (not COL code). The
  `.import` noise was reverted.
- Mutations: 133 one-line mutations of the COL rules, each applied alone to 77ae890; all 133 caught (not run again).
  The third review's fixes have their own: 7 of the kept house site, 14 of the load check, 9 of the share and the
  move, and the unfixed code and four variants of the settlers' age rule, each failing a COL group (run by the verifying agents in their copies).
- `Tests/WorldReport` runs:
  - COL, colonies off and main, 20 worlds × 240 days each; no event dropped on any day of the first
    measurement (not counted again in the second);
  - on 77ae890: the seed-3 sweep reloading every 97 ticks is identical to the straight run, and its daily hashes are
    those of the build measured first.
- Step time: in the Result above.

## Third review (independent, Antigravity, 2026-12-10; fixes 2026-12-12)
Branch `review/COL-antigravity` (a37390d) of 77ae890: changes requested, six findings (one High, two Medium, three
Low). All confirmed by Claude Code agents with probes; four fixed in code (a full town keeps its house site; the old do
not go as settlers; impossible colony times are refused on load; a site search ends when its path checks are spent),
one in tests (shares with a remainder), and one tested and left as it is (a founding at midnight). Each is in the
report's Review. Measured again: 20 worlds with colonies on (16 day for day as before, 4 differ late; every criterion
met, rabbits gone on 6 worlds against 7) and off (all 20 main's); step time 1.12 times main over the run and 1.55 times
over days 161–240 (2.45 and 3.6 before). Game build 0 warnings, Godot scenes 7/7. Changed files: `Colonies.cs`,
`Housing.cs`, `Paths.cs`, `Settlements.cs`, `Economy.cs` (a comment), `COLTests.cs`. Antigravity rechecked
them on 2026-12-16 (`review/COLb-antigravity`, 7bde3e7): approved, two Low findings on the documents, corrected.

**From the integration review** (Antigravity, 2026-12-16; `review/INT9-antigravity`, 616494f, of the five branches merged
together). (Medium) A settler asleep or on its way to bed at the founding kept a look round that was paused in the
middle. What it had passed over as its own town's, such as the parent's tamed wolf, was never looked at again in that
look round, and the result could be shared with others on the same tile. Fixed in `MoveTo`: the paused look round is
dropped, as `FinishAction` does for everyone else. Test: PausedScan (asleep and on the way to bed); it fails without
the fix. The suite passes 286/286. Not yet reviewed by another agent; the worlds were measured before it.

## Unresolved
- **From the third review, for the owner:** whether a tamer's own wolf should follow it to a colony (K34 keeps it the
  parent's and feared), and whether brave settlers may kill a peaceful wolf of the parent's on their way out; the reviewer's other cost proposals (plan work once per start, house lists per town) are not
  taken.
- **Rabbits are near their limit:** 6 worlds without rabbits (7 in the first measurement) against main's 5, with a
  limit of main + 2. Rabbits alive are not fewer (311 against 267).
- **Ruins still do not happen:** every colony lived, and no town fell in 240 days. Migration now happens (4,940 R5 moves
  on 20 worlds). What a failed colony should become (K22) is still the owner's question.
- **The 8-town cap is reached on 19 of 20 worlds** (day 168–231). After that, towns again stop growing once their
  grounds are full.
- **The world holds 3.2 times main's people on day 240.** Deaths of all kinds rise by 24 a world (SE 12); sapient
  starvation is unchanged.
- **K36:** wolves die out on every world, as on main.
- **Steps get heavier as the population grows:** late in a run a step costs 1.55 times main's with 2.4 times the
  people (3.6 times before the third review's fix).
- **Limits of the rule:**
  - colonies need a female and male pair who are not old;
  - only the first house site is kept for the settlers;
  - the town radius must be 4 or more.
- **TASKS, PROGRESS and KNOWN_ISSUES are not updated** on the task branch (AGENTS.md). Integration should:
  - mark COL done;
  - narrow K21: migration happens, ruins do not;
  - record the rabbit margin and the town cap.

## Next step
The owner reviews `feat/COL-colonies`
(report, design, A020) and decides whether to merge it into main. Merging and pushing
each need the owner's approval. After a merge, integration updates TASKS, PROGRESS and KNOWN_ISSUES as above and puts K22
to the owner.
