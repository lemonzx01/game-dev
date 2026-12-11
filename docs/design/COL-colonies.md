# COL — towns found daughter towns (design, Claude Code: drafted 2026-12-08, built 2026-12-10)

Fixes K21: the opening has one town per faction, so R5 migration (lean town → better-fed town of the same faction) and ruins
never happen. GAME_DESIGN §9: towns arise from real population and resources; they grow, decline, fall or become ruins.

## Facts measured before designing (MKT tip, realism preset, 100 worlds × 60 days)
- Members per town: 10 at start, median 22 on day 30, 34 on day 60 (p90 38, max 42). Every member is housed (homeless 0).
- Food on day 60 sits at the R7 harvest cap (median 343 ≈ 10 a member). Wood median 60.
- Nothing binds a town by day 60: housing keeps up, food is capped, not short. Growth is limited by births.
- Longer runs (MKT tip, seeds 1–4 × 240 days): towns grow fast after day 60 (about 40 → 105–130 by day 120) until the
  grounds are full: house counts stop at 22–55 between days 90 and 150 and population flattens with them (77–175). Land is
  the only brake. Stores then swing to 0 in winters. Meanwhile the wild collapses: wolves extinct in 4 of 4 worlds by about
  day 90, rabbits in 4 of 4 by about day 200, deer in 2 of 4. Seed 1 also had 96 human exposure deaths (0 on the others).

**Trigger chosen from this:** grounds full — the town has adults who want housing and no house site left. It would fire
around days 90–150.

**PAUSED (2026-12-08), RESUMED (2026-12-10).** Colonies would remove the only brake on population in a world that was
collapsing by then, and the result could not be measured fairly. LR (merged 2026-12-09) fixed the herd starvation behind
most of that collapse; PP was closed without a fix, so wolves still die out on long runs (K36, known behaviour). The owner
said to continue, so COL is measured against main with K36 as it is.

## Rule (ColonyConfig, off by default, on in the realism preset; revised 2026-12-10 when resumed)
Needs houses (R3) on: the trigger is about house sites. Once a day (TickEconomy, after migration), for each lived-in town in
id order:
1. **Ready:** fewer than `MaxTowns` lived-in towns on the map (not ruins: an empty town not yet abandoned still counts;
   counted again after each colony of the day); spring or summer
   (settlers need the warm half of the year to build before winter: a homeless person is not sheltered); not alarmed;
   members ≥ `MinMembers`; wood ≥ `WoodCarried`; its last colony attempt (or its own founding) at least `CooldownDays` ago;
   **grounds full** — unsettled adults at the last household pass, no unfinished house and no house site left.
2. **Settlers:** the unsettled grown members (homeless, or grown and still living with a parent) who can leave (alive, not
   played, not on a trade trip, carrying or building, not pregnant, not old), paired female and male in id order, at most `Couples`
   pairs; no pair, no colony (the town tries again the next day). Their young children go with them (R5's rule: with the
   mother, or with the father if the mother is not in the town). They move with MoveTo (event Migrated) and walk to the new
   centre as migrants do.
   **Someone stays:** if the settlers and their children would be every member, the town tries again the next day (this
   does not count for the cooldown).
3. **Site:** 48 candidates on three square rings around the parent (Chebyshev distance 2R, 2R+R/2, 3R; R = TownCfg.Radius),
   16 a ring clockwise from north, nearest ring first. One flood fill from the parent centre over the box of radius 3R+1,
   cut to the map, marks what can be walked to (no search at all once 2R reaches the map's longer side, where no ring point
   can be on the map). The first candidate that is walkable grass, at least 2R (Chebyshev) from every settlement (ruins
   included, as Found requires), has at least FarmPlots free plot tiles within 3 (Found's rule), a house site for the
   settlers, water (a tile beside a stocked water node, as drinkers look for it) and a tree within PerceptionRadius
   walking, and that a long-route path check from the parent centre reaches (the budget the walk uses; at most
   `SiteChecksPerDay` checks) is the site. No site: the attempt counts for the cooldown.
   The house site is one FindHouseSite will find (two tiles or more from the centre, within min(R, PerceptionRadius)
   walking, not on the colony's own plots) and that no other town can take before the settlers build: closer to the
   centre than 2R − min(R, PerceptionRadius) − 1 (Chebyshev). Every other centre is 2R or more away, its houses stand
   within min(R, PerceptionRadius) of it and each keeps the tiles round it, and its plots (within 3) reach no further.
   At the realism radius (10, PerceptionRadius 8) every house site in the walk is that close. Only the first house is
   reserved: the colony's later houses compete for tiles as any town's do. Colonies need R ≥ 4: with PerceptionRadius at
   least R, the rule leaves no tile two or more from the centre at R 2 or 3. No town's centre, plot or house is on a site
   itself (centres are 2R away, plots within 3 of theirs, houses within R).
4. **Founding:** the colony is made with Found's plot code, but nothing comes from nothing: crops start at 0 (not
   CropMax/2), and the settlers (grown and children) take their share of the stores — food = min(`FoodPerSettler` × people
   moving, the parent's food × people moving / members), coins = the parent's coins × people moving / members (both rounded
   down, so those who stay keep at least their share a head, and more food when the cap applies) — and `WoodCarried` wood
   for a first house (the Ready gate makes sure the parent has it). All of it moves from the parent. Name: the root town's
   name and the next number of its line in Roman numerals ("Ashford II", "Ashford III"; a colony of a colony continues the
   root's count), cut to the 32 characters a god-founded name may have. Every town's name is kept as a save reads it back
   (UTF-8: a lone surrogate becomes U+FFFD), so a reloaded world names its colonies the same.
5. **No ping-pong:** a colony counts as founded at its founding tick, so it cannot send settlers for CooldownDays; migration
   (R5) may still move hungry colonists back to a better-fed town — that is a failed colony, and it becomes a ruin (K22 stays
   the owner's question).

**Revised while measuring (2026-12-10).** The draft asked for food ≥ `FoodPerSettler` × members and `WoodCarried` 40. The
first runs showed full towns hold 0.2–6 food a member (never 10) and 31–37 wood (WoodTarget is 30), so those gates blocked
nearly every colony; asking instead that the parent keep the birth reserve after the provisions still blocked the towns
holding about 1 food a member. Taking a share, as coins already did, needs no food gate, and 20 wood is one house at the
realism HouseCost. The numbers are in `docs/reports/COL-colonies.md`. The review that followed added the house site check,
the radius rule, plots off every centre, names kept as saved and the flood box cut to the map; the second review added
the reserved first house site (and R ≥ 4 with it) and refused god Found on a farm plot.

## State and contracts
- Settlement: `ParentId` (0 for god-founded), `LastColonyTick` (last founding or failed site search, 0 = never);
  `SettlementView.ParentId` (defaulted). State schema 33 (31 when drafted; main is at 32 since the 2026-12-09 integration).
- `ColonyConfig` canonical-hashed; `SimulationOptions.Colonies`; validation (colonies need HouseCost > 0 and Radius ≥ 4).
- Farm plots never take a settlement's centre (ruins included). Before, a town god-founded two tiles from another at radius
  1 could farm the other's centre, and the save was then refused; the review found it and it is fixed for god Found too.
  Nor does god Found put a centre on a farm plot (rejected `Occupied`): at radius 1 a plot three tiles out is two radii
  away, where FarFromTowns allows a town (second review).
- Events (additive): `ColonyFounded` (265, durable milestone; Actor = parent, Target = colony, X/Y = centre, Reason =
  people moving, Amount = coins moved) and `ColonySupplied` (266; Actor = parent, Target = colony, Reason = ResourceKind,
  Amount = units moved). The colony also gets the usual `SettlementFounded`. DECISIONS A020.
- R5 behaviour that assumed people move only when migration is on (children joining a parent's house, a newcomer still on
  the road not guarding, a tamed animal's feeder in another town) also applies with colonies on.
- WorldReport: colonies founded, towns lived in and ruins at the end, R5 migrations (`MigratedR5`: Migrated events less
  colonists, exact while no event is dropped) and colonists apart (a colonist also emits Migrated); `--no-colonies` (the
  realism preset with colonies off) and `--hashes N` (daily state hashes, saving and loading every N ticks) for the
  measurements; per-town tables already cope with towns that appear.

## Tests
`Tests/Simulation.Tests/COLTests.cs` (17 groups): every gate above with its boundary, who goes and who stays, each site
check and ring, the reserved first house site (two parents sharing one tile; snowfields at radius 9 and 10), plots off
centres and no town on a plot, names, conservation over days, the R5 gates, save/load mid-walk, refused saves, option
bounds and hashing, bounded work counted exactly. Each rule was shown to catch a deliberate mutation
(`docs/reports/COL-colonies.md`).
