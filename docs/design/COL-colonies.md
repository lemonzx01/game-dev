# COL — towns found daughter towns (draft design, Claude Code 2026-12-08)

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
1. **Ready:** fewer than `MaxTowns` lived-in towns on the map; spring or summer (settlers need the warm half of the year to
   build before winter: a homeless person is not sheltered); not alarmed; members ≥ `MinMembers`; food ≥ `FoodPerSettler` ×
   members (so the store a head of those who stay does not fall); wood ≥ `WoodCarried`; its last colony attempt (or its own
   founding) at least `CooldownDays` ago; **grounds full** — unsettled adults at the last household pass, no unfinished
   house and no house site left.
2. **Settlers:** the unsettled grown members (homeless, or grown and still living with a parent) who can leave (alive, not
   played, not on a trade trip, carrying or building, not pregnant), paired female and male in id order, at most `Couples`
   pairs; no pair, no colony (the town tries again the next day). Their young children go with them (R5's rule: with the
   mother, or with the father if the mother is not in the town). They move with MoveTo (event Migrated) and walk to the new
   centre as migrants do.
3. **Site:** 48 candidates on three square rings around the parent (Chebyshev distance 2R, 2R+R/2, 3R; R = TownCfg.Radius),
   16 a ring clockwise from north, nearest ring first. One flood fill from the parent centre over the box of radius 3R+1
   marks what can be walked to. The first candidate that is walkable grass, at least 2R (Chebyshev) from every settlement
   (ruins included, as Found requires), has at least FarmPlots free plot tiles within 3 (Found's rule) and water and a tree
   within PerceptionRadius walking, and that a long-route path check from the parent centre reaches (the budget the walk
   uses; at most `SiteChecksPerDay` checks) is the site. No site: the attempt counts for the cooldown.
4. **Founding:** the colony is made with Found's plot code, but nothing comes from nothing: crops start at 0 (not
   CropMax/2), food = `FoodPerSettler` × people moving (grown and children), wood = `WoodCarried`, coins = the parent's
   coins × people moving / members (rounded down) — all moved from the parent. Name: the root town's name and the next
   number of its line in Roman numerals ("Ashford II", "Ashford III", a colony of a colony continues the root's count), cut
   to the 32 characters a god-founded name may have.
5. **No ping-pong:** a colony counts as founded at its founding tick, so it cannot send settlers for CooldownDays; migration
   (R5) may still move hungry colonists back to a better-fed town — that is a failed colony, and it becomes a ruin (K22 stays
   the owner's question).

## State and contracts
- Settlement: `ParentId` (0 for god-founded), `LastColonyTick` (last founding or failed site search, 0 = never);
  `SettlementView.ParentId` (defaulted). State schema 33 (31 when drafted; main is at 32 since the 2026-12-09 integration).
- `ColonyConfig` canonical-hashed; `SimulationOptions.Colonies`; validation (colonies need HouseCost > 0).
- Events (additive): `ColonyFounded` (265, durable milestone; Actor = parent, Target = colony, X/Y = centre, Reason =
  people moving, Amount = coins moved) and `ColonySupplied` (266; Actor = parent, Target = colony, Reason = ResourceKind,
  Amount = units moved). The colony also gets the usual `SettlementFounded`. DECISIONS A020.
- R5 behaviour that assumed people move only when migration is on (children joining a parent's house, a newcomer still on
  the road not guarding, a tamed animal's feeder in another town) also applies with colonies on.
- WorldReport: colonies founded, towns lived in and ruins at the end, migrations; per-town tables already cope with towns
  that appear.

## Tests (planned)
Ready/not-ready gates (grounds full, members, food, wood, cooldown, cap, alarm, season); site rules (too close, ruin blocks,
no water, no trees, unreachable, map edge); settlers paired by sex, children follow, pregnant and played stay; conservation
of food, wood and coins exactly; crops start at 0; a colony does not found its own colony before the cooldown; save/load
mid-walk continues identically; preset on/off; Default options unchanged (golden hash only moves with the schema); bounded
work per pass.
