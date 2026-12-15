# COL — towns found daughter towns (Claude Code, 2026-12-10)

**Outcome: all seven acceptance criteria are met on the final code.** Colonies were founded on 20 of 20 worlds, and every
colony founded by day 200 was still lived in on day 240. Rabbits are near their limit: 6 worlds without rabbits, against
main's 5 and a limit of 7. Two adversarial reviews and an independent one by Antigravity were run; every confirmed
finding is fixed or kept with its reason, and Antigravity's recheck (2026-12-16) approved the result. The work is committed
on `feat/COL-colonies` only: not merged, not pushed.

## Problem
K21: the WorldReport opening has one town per faction, so R5 migration (a lean town's people moving to a better-fed town of
the same faction) and ruins never happened, and on long runs a town stopped growing once its grounds held no more house
sites (days 90–150). GAME_DESIGN §9: towns arise from real population and resources; they grow, decline, fall or become
ruins. Acceptance: `docs/handoffs/COL.md`, fixed on 2026-12-10 before the code. Design: `docs/design/COL-colonies.md`;
decision A020.

## Rule (`ColonyConfig`, `SimulationWorld.Colonies.cs`; off by default, on in the realism preset)
- Once a day, after migration, each lived-in town in id order may found a colony when: fewer than `MaxTowns` (8) towns are
  lived in (ruins do not count; counted again after each colony of the day); it is spring or summer; the town is not
  alarmed; it has at least `MinMembers` (30) members and `WoodCarried` (20) wood; its founding, last colony or last
  fruitless site search was at least `CooldownDays` (28) ago; and its **grounds are full**: the last household pass found
  no home for some adult, no house is going up and no house site is left.
- **Settlers:** unsettled grown members (homeless, or grown and still in a parent's house) who can leave and are
  neither pregnant nor old, paired female and male in id order, at most `Couples` (3) pairs, with their young children (with the mother, or
  the father when she is not in the town). No pair, or nobody left behind: try again the next day.
- **Site:** 48 candidates on three square rings (2R, 2R+R/2, 3R), nearest ring first; walkable grass two radii from every
  town and ruin, with room for the farm plots and for the settlers' first house, water and a tree within a walk, and
  reached by the long-route path check the walk uses (at most `SiteChecksPerDay`, 3). No site counts for the cooldown.
- **The first house site** is one FindHouseSite will find once the colony exists (two tiles or more from the centre,
  within min(R, PerceptionRadius) walking, not on the colony's own plots) and that no other town can take before the
  settlers build: closer to the centre than 2R − min(R, PerceptionRadius) − 1. At the realism radius (10, PerceptionRadius
  8) every house site in the walk qualifies. Colonies need a town radius of 4 or more; below that no tile qualifies.
- **Nothing from nothing:** the colony's crops start at 0. The settlers take their share of the parent's food (at most
  `FoodPerSettler`, 10, a person) and coins, rounded down, so those who stay keep at least their share a head, and
  `WoodCarried` wood for a first house. Events `ColonySupplied` (266) for each good and `ColonyFounded` (265, durable
  milestone: people moving and coins). Names continue the root town's line: "Ashford II", "Ashford III".
- R5 rules that assumed people move town only when migration is on (a child joining a parent's house, a newcomer on the road
  not guarding, a tamed animal's feeder) apply with colonies on too.
- For every new town, god-founded ones included: farm plots never take a settlement's centre, no town is founded on a farm
  plot (rejected `Occupied`), and the name is stored as a save reads it back (UTF-8). All three came out of the reviews.
- State schema 33: `Settlement.ParentId`, `LastColonyTick`; `SettlementView.ParentId`; the options are in the state hash
  (golden hash re-pinned). Older saves are refused, as before.

## Changed while measuring
The acceptance criteria were fixed before the code. Two first drafts of the supplies rule founded too few colonies, so the
rule changed before the final measurement:
- **Draft** (food ≥ `FoodPerSettler` × members, `WoodCarried` 40): towns with full grounds held 0.2–6 food a member, never
  10. On seed 1 the gate blocked 186 of 250 town-days and every colony.
- **Birth reserve** (the parent gives each person moving `FoodPerSettler` and keeps the R3 birth reserve, 2 a member, for
  those who stay): 10 of the 20 worlds had run when it was stopped, and 7 of the 10 had a colony. In the other three the
  towns were held by wood (31–37 against 40; WoodTarget is 30) or by the reserve (about 1 food a member).
- **Final:** the settlers take their share of the stores, as coins already did, and `WoodCarried` is 20 (one house at the
  realism HouseCost). The first review's fixes came after 11 worlds of this rule had run, and all 20 worlds were then run
  again. The second review's fixes do not change the realism preset (the third review's do: see Results). The reserved house site always holds at radius 10,
  and the other fixes act only at radius 1 or in tests. The daily state hashes for seed 3 over 160 days of the build after the second review (77ae890)
  (7 towns, 5 colonies) are byte-identical to the measured build's, both straight through and when saving and loading
  every 97 ticks.

## Results (realism preset, seeds 1–20 × 240 days, this branch against main 66244f4, same WorldReport command)
Measured again on 2026-12-12 with the third review's fixes (Review, below). With colonies on, 16 of the 20 worlds are
day for day those of the first measurement (77ae890); seeds 5, 7, 9 and 12 differ late, where the old no longer go.
With colonies off all 20 are main's, as before.

| Criterion | Needed | Result |
|---|---|---|
| 1. Colonies happen | a colony on ≥ 15 of 20 worlds; a tested grounds-full rule | **20 of 20**: 119 colonies, 6 a world (5 on seed 19), the first on day 84–147 (median 116); the rule is tested in COLTests (Gates) |
| 2. Colonies live | ≥ half of those founded by day 200 lived in on day 240 | **106 of 106**; all 119 colonies lived in on day 240 |
| 3. Nothing from nothing | tests | COLTests Founding and Ledger: the parent's food, wood and coins fall by exactly what `ColonySupplied` and `ColonyFounded` report, crops start at 0, and the T015 ledger holds over the following days |
| 4. Animals gone | each ≤ main + 2 worlds | deer 3 (main 6), sheep 2 (main 2), rabbits 6 (main 5; 7 in the first measurement, the limit) |
| 4. Starvation share | ≤ main + 5 points | 5.8% of all deaths (main 5.1%), pooled |
| 4. Opening towns | both lived in on ≥ main's count | 20 worlds (main 20) |
| 4. Wolves (K36, reported) | — | gone on 20 of 20 worlds, as on main; on 3 worlds the last wolf was seen sooner (day 95, 119, 129 against 102, 140, 152) |
| 5. Default options | no colony; colonies off = main | the Defaults test; realism with colonies off: every daily WorldReport row identical to main's on 20 of 20 worlds, all 240 days (the digest compared: living animals and people by species, births, deaths by cause, each town's food, wood, coins, people, guards, houses and homeless, action starts by kind, events and trade; the four new columns stay 0), and the SUMMARY on its common fields; the binary state hash cannot match main's, since schema 33 adds fields, and the golden hash moved once, with schema 33 |
| 6. Save/load | identical hashes | SaveLoad test (saved while settlers walk); the seed-3 sweep saving and loading every 97 ticks over 160 days (5 colonies) matches the straight run hash for hash (run on 77ae890, not again after the third review) |
| 7. Bounded cost | work counted in a test; step time reported | BoundedWork asserts exact counts (flood box, cells flooded, candidates, path checks, site-check cells; when the path checks are spent the search ends, at 5 candidates and 872 cells); step time below |

Per world, paired (mean main, mean COL, mean difference with its standard error):

| | main | COL | difference |
|---|---|---|---|
| people, day 240 | 260.1 | 833.9 | +573.8 (25.4) |
| people born | 312.4 | 901.4 | +589.0 (27.3) |
| people died | 72.3 | 87.5 | +15.2 (11.3) |
| people starved | 6.5 | 6.3 | −0.2 (3.1) |
| all deaths | 826.2 | 850.6 | +24.4 (12.1) |
| all deaths by starvation | 41.9 | 49.4 | +7.5 (4.9) |
| deer, day 240 | 51.7 | 49.8 | −1.9 (9.7) |
| sheep, day 240 | 171.9 | 159.8 | −12.2 (8.5) |
| rabbits, day 240 | 13.3 | 15.6 | +2.2 (2.7) |
| last day with a wolf | 96.2 | 93.7 | −2.5 (1.5) |

On day 240 the 20 COL worlds have 159 towns lived in and no ruin. Over the run there were 4,940 R5 migrations (none with colonies
off, as on main, where each faction has one town) and 585 colonists (4,966 and 588 in the first measurement, where no event was
dropped on any day of the 60 runs; dropped events were not counted again for this one).

**Step time** (criterion 7: reported, not judged). Seeds 1–3 × 240 days, main and COL run one at a time on an otherwise
idle machine, on 2026-12-12 with the third review's fixes (no other simulation or test ran in any sample). That night
the machine ran main at 0.646 ms a step, against 0.380 in the first measurement, so only the ratios compare.
- Over the whole run COL costs 1.12 times main: 0.725 against 0.646 ms (per seed +13.5%, +14.4%, +9.1%). The first
  measurement, before a town kept its house site, was 2.45 times.
- Over days 161–240 COL costs 1.55 times main (1.527 against 0.983 ms) while holding 2.4 times the people (603 against
  253 on average). It was 3.6 times.
- Over days 1–80, before any colony, COL measured 0.119 against main's 0.152 ms: the same work, so that gap is noise.
- A person costs 2.42 µs a step against main's 3.68.
- The slowest day averaged 7.4 ms a step (main 3.8). The slowest 1% of a day's steps reached 92.9 ms on one day (main
  16.5). That was seed 1's days 170–172 (means 7.4, 6.5 and 5.0 ms), and it is the machine, not the world: the same
  world on the same build, run among four others, took 1.2–1.4 ms a step on those days with a p99 of at most 3.3 ms.
  Seed 1's +13.5% includes those three days; without their excess it is about +1%.

The colony pass itself is bounded (BoundedWork) and runs at most once every 28 days in a town. The third review found
where the first measurement's extra cost went (finding 1).

## Review
Two adversarial reviews ran on the change, then an independent one by Antigravity (below). In each of the first two, reviewers with separate lenses (code, test validity, docs) looked for
problems, and each finding was handed to a skeptic told to refute it.

**First review** (before the final runs). Confirmed, and fixed:
1. At radius 1 a new town's farm plot could land on another town's centre, and the save was then refused on load. God
   Found could already do this on main. Fixed at the source: plots never take a settlement's centre.
2. A town name with a lone surrogate was kept in memory as given but read back from a save as U+FFFD, so after a reload
   the colonies' names, and the state hash, differed. Fixed: a new town's name is stored as a save reads it back.
3. A colony could be founded where no house site exists, leaving its settlers homeless for good. Fixed: a site needs a
   house site as FindHouseSite will look for one once the colony exists, not on the colony's own plots.
4. The flood fill's buffer was sized by the radius, so a huge radius overflowed. Fixed: the box is cut to the map, and
   there is no search once no ring point can be on the map.
5. Test gaps, each shown by a mutation that passed every test: the Enabled switch, the MinMembers gate (masked by the
   someone-stays rule), ruins counted toward MaxTowns, a water search with no radius; BoundedWork accepted any candidate
   count and did not count the site checks' cell work. Tests added for each; `LastColonySiteCells` counts the plot square
   and every cell the site walks look at.
6. The design doc cited this report before it existed.

Not confirmed: MaxTowns counting an empty town that is not yet abandoned (by design: lived in means not a ruin, now said in
the design doc); WorldReport counting colonists' moves as migrations (a reporting choice; the SUMMARY and the events table
now show R5 migrations and colonists apart).

**Second review** (after the first review's fixes). 16 findings. The 6 most severe went to skeptics and all 6 held; the
other 10 were checked by hand and were real as well (test gaps and wording). Fixed:
1. **A colony's first house site could be taken before the settlers built.** A town founded later could put its house on
   that tile or beside it, or its plots at radius 3 or less, in the same daily pass or before the first house started. The
   colony then stayed homeless. Reproduced at radius 2 and 4; the realism radius cannot hit it. Fixed without a
   reservation: the site check accepts only a house site closer to the colony's centre than
   2R − min(R, PerceptionRadius) − 1. Another town's centre is 2R or more away, its houses stand within
   min(R, PerceptionRadius) of it and each keeps the tiles round it, and its plots (within 3) reach no further. At
   R > PerceptionRadius every house site in the walk qualifies. Colonies now need radius 4 or more. Tested with two
   parents whose first sites share their only house tile: neither founds a colony there. Given a tile of its own, each
   founds one and builds there first. Later houses compete for tiles as any town's do.
2. **The house walk's PerceptionRadius cap was untested**, and the realism preset uses it (radius 10, PerceptionRadius 8;
   every test world had radius 4). Walking the radius instead brought back the homeless colony. Tests: snowfields at radius
   10 (a house tile 8 out gives a colony and its house; 9 out gives none) and at radius 9 (8 out counts, which also pins
   the reach formula).
3. **The water walk was pinned only below 19 tiles.** Test: water nine tiles out does not count.
4. **"No plot on a centre" was tested only with a lived-in town.** Skipping only lived-in centres made the save
   unreadable. Test with a ruin's centre.
5. **BoundedWork could not see the work it claimed to count.** Leaving a part of the site work uncounted, a 16-tile water
   walk, a 7R+1 flood box or the uncut box all passed. The test now asserts exact counts:
   - a flood box of 528 cells (22 × 24, cut to the map) with 306 flooded;
   - 298 site-check cells for the chosen site, and 3,801 when no candidate is good;
   - none behind a wall;
   - radius 23 still searches and radius 24 does not (the early exit).
6. **At radius 1 a god could found a town on another town's farm plot** (two radii out), and the save was then refused.
   This is older than COL and is the other half of the first review's fix 1. Fixed: Found refuses a centre on a farm
   plot (`Occupied`).
7. **Rules that a one-line change could break without a test failing.** Each is now tested:
   - a town with no pair does not count an attempt (its cooldown stays unset);
   - a dry pool is not water and a felled tree is not a tree;
   - radius 3 is refused.
8. **Wording.**
   - The early exit fires only when 2R reaches the map's longer side.
   - WorldReport's R5 count is exact only while no event is dropped.
   - Its column and field are now `MigratedR5` and `migratedR5`, so they no longer reuse the raw count's name.
   - Those who stay keep at least their share a head (more food when the FoodPerSettler cap applies).
   - The IsColonySite comment no longer claims more than holds.

**Third review: independent, by Antigravity** (2026-12-10; branch `review/COL-antigravity`, a37390d, of 77ae890): changes
requested, six findings (one High, two Medium, three Low). Each was given to a Claude Code agent to prove or refute with
probes in a copy of its own. All six were confirmed, the High one as a cost and not a wrong result. The agents for
findings 1, 2 and 6 were stopped before their final reports; their fixes, tests and logs were read and run again here.
1. **(High) A full town walked its grounds for a house site at every member's decision.** `FindHouseSite` compares every
   tile of the grounds with every house, and a town whose grounds are full asks it each time an idle adult plans work.
   The reviewer measured 90% of step time there with four to eight full towns. This is main's code; colonies make it
   show, because they multiply the towns and people. Fixed: a town keeps the answer until something it depends on
   changes (a tile's terrain, a new town's plots, a house started or moved). The kept answer is derived, not saved or
   hashed. Tests: one walk answers every decision of a full town; the kept site equals a fresh walk's on every tick over
   houses started, built and moved, terrain edits, a colony and reloads; a site is dropped when a house goes on it or
   another town's plot takes it. Seven mutations of the fix (never kept, and each of the points that drop the answer)
   each fail a COL group. The reviewer's other proposals (planning work once per start, house lists per town) are not
   taken here.
2. **(Medium) Old women could be picked as settlers ahead of younger ones**, by id order, and bear no children. Fixed:
   the old stay, women and men alike: an old woman cannot conceive, the old have at most a fifth of their
   lives left, and id order would send them first (an old man can still father children). Tests: two young couples go though three old people come first
   by id; a town whose unsettled people are all old founds nothing and counts no attempt; people who do not age go as
   before. In the measured worlds an old settler was first possible late: 16 of the 20 worlds are day for day the first
   measurement's, and seeds 5, 7, 9 and 12 differ from day 228, 175, 168 and 173.
3. **(Medium; confirmed Low) A save with impossible colony times loaded.** Fixed: on load a town's founding tick must be
   in 1..tick, its last colony try later than its founding, and a colony's parent older, with a try at or after the
   colony's founding and no ruin from before it. 18 refused saves in the test (8 before) and two valid controls. No
   real save is refused: the rule follows from how foundings are stamped.
4. **(Low) A site search went on checking sites after its path checks were spent.** Fixed: the search ends there.
   BoundedWork now pins 5 candidates and 872 site-check cells in that case (6 and 1,337 before).
5. **(Low) No test had a share with a remainder**, so rounding up passed. Tests added: 34 food and 100 coins with four
   of six moving give the colony 22 and 66; with a child, five of seven take 50 food (the cap) and 85 of 120 coins. Nine
   one-line mutations of the share, the cap, the species of a colony and a sleeper's move that passed before now fail.
6. **(Low) A founding at midnight: a settler on the way to bed sleeps at the parent, and settlers fear the parent's
   tamed wolves.** Both confirmed, neither changed. A settler walking to bed goes to bed where it was going, beside
   those who sleep on, and sets out on waking, rather than walk to the new town alone at night (the comment in `MoveTo`
   now says so); the reviewer's change would send it at once. A wolf tamed to the parent stays the parent's, and K34
   has people outside its town fear it. Both are now tested, with reloads, for colonies and for lean-year migration.
   Whether a tamer's own wolf should follow is the owner's question, and so is whether brave settlers may kill a
   peaceful wolf of the parent's on their way out, which the test shows they do.

After these fixes: 17 COL groups, full suite 285/285. The 133 earlier mutations were not run again. The game build
(0 warnings) and the 7 Godot scenes were run again and pass. The seed-3 reload sweep was run on 77ae890, not again.

**Recheck by Antigravity** (2026-12-16; branch `review/COLb-antigravity`, 7bde3e7, of 56f0ea5): approved, no code or
test finding; 15 mutations of the fixes each fail a COL group. Two Low findings on these documents, both corrected:
figures and run notes left from before the second measurement, and a wrong reason for keeping old men at home.

**From the integration review** (Antigravity, 2026-12-16; `review/INT9-antigravity`, 616494f, of the five branches merged
together). (Medium) A settler asleep or on its way to bed at the founding kept a look round that was paused in the
middle. What it had passed over as its own town's, such as the parent's tamed wolf, was never looked at again in that
look round, and the result could be shared with others on the same tile. Fixed in `MoveTo`: the paused look round is
dropped, as `FinishAction` does for everyone else. Test: PausedScan (asleep and on the way to bed); it fails without
the fix. The suite passes 286/286. The worlds above were measured before this fix.

## Tests
- `Tests/Simulation.Tests/COLTests.cs`, 17 groups (11 before the third review):
  - each gate at its boundary;
  - who goes and who stays;
  - each site check and ring, and the reserved first house site;
  - plots off centres and no town on a plot;
  - names, also after a reload;
  - conservation over the days after a founding;
  - the R5 gates;
  - save/load while settlers walk, and refused saves;
  - option bounds and hashing;
  - bounded work, counted exactly;
  - a founding and a lean-year migration at midnight, and the parent's tamed wolf (third review, 6);
  - the kept house site (third review, 1).

  Full suite 285/285 test groups; `Game/Game.sln` builds with 0 warnings; the 7 Godot acceptance scenes pass.
- **Mutations:** (the 133 below were run on 77ae890 and not again; the third review's own are in its entries) 133 one-line mutations of the COL rules, and of the shared checks they rely
  on (stocked water and trees, plots, Found), all caught. Each was applied alone to the final code, built, and run against
  its COL group, then against every COL group.
  - The second review added 25 of them: the reserved house site and its formula, the house walk's cap, every walk radius
    one tile off, the flood box's margin and cut, the early exit's boundary, Found on a plot, no pair, a dry pool and a
    felled tree, a ruin's centre, and the radius rule both ways.
  - One older mutation (dropping the room-for-plots check) needed a new test once the reserved house site masked it at
    radius 4.
- Not mutated, because no test can tell the difference:
  - `!s.Abandoned` in a town's own ready check: a ruin has no members, so `MinMembers` already stops it.
  - The early exit when the settler lists are full: an optimisation.
  - The alarm boundary (`<=` to `<`): an expired alarm is reset to 0 before the economy runs.
  - Resetting `LastColonyFloodBox` when a search starts: the radius is fixed for a world, so a world either always
    searches or never does.

## Limits and open questions
- **Rabbits are near the limit:** 6 worlds without rabbits on day 240 (7 in the first measurement), against main's 5
  and a limit of 7. Rabbits alive are not fewer (311 against 267 over the 20 worlds; +2.2 a world, SE 2.7).
- **The world now grows:** 3.2 times main's people on day 240 (16,677 against 5,202). Sapient starvation is unchanged
  (127 against 131 deaths). All deaths rise by 24 a world (SE 12), and starvation deaths of all species by 7.5 a world
  (SE 5).
- **Deaths from the cold almost double:** 616 exposure deaths against main's 330 over the 20 worlds (612 against 329
  humans and demons, the same in both measurements). That is more than the people grow: 0.451 against 0.387 deaths per
  1,000 days lived by humans and demons (1,357,324 against 850,450 such days, summed over the first measurement's daily
  rows). On main they come almost all from winter
  famine die-offs (K38); the fix for those is on its own branch (`fix/K38-famine`), not here.
- **Wolves still die out on every world (K36)**, a little earlier on 3.
- **Steps grow heavier with the people:** late in a run a COL world steps 1.55 times slower than main with 2.4 times
  the people (3.6 times before a town kept its house site).
- **Ruins still do not happen:** no ruin in 240 days on 20 worlds, because every colony lived. Migration now happens.
  What a failed colony should become (K22) stays the owner's question.
- **The 8-town cap is reached on 19 of 20 worlds**, between day 168 and 231. After that, towns again stop growing once
  their grounds are full, as before COL, only later.
- **Other limits of the rule:**
  - Colonies need a female and male pair who are not old; a town of one sex, or whose unsettled are all old, never
    founds one.
  - Only the first house site is kept for the settlers.
  - The town radius must be 4 or more.
  - Measured on one opening (WorldReport's two towns of two factions) and its map generator.
