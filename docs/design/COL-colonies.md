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

**PAUSED (2026-12-08).** Colonies would remove the only brake on population in a world that is already collapsing by then,
and the result could not be measured fairly (never fires in 60 days; at 240 days the baseline itself fails). The long-run
collapse is investigated first (see KNOWN_ISSUES K36); COL resumes on top of that fix. (2026-12-09: PP was closed without a
fix, so K36 stays as known behaviour; the owner sets the new resume condition, see `docs/handoffs/COL.md`.)

## Rule (ColonyConfig, off by default, on in the realism preset)
Once a day (TickEconomy), for each lived-in town in id order:
1. **Ready:** members ≥ `MinMembers`; food ≥ `FoodPerSettler` × settlers + the parent's own keep (FoodKeepPerMember × the
   members left, at least FoodTarget); wood ≥ `WoodCarried` + HouseCost (it can still build); not alarmed; its last colony
   (or its own founding) at least `CooldownDays` ago; live towns on the map fewer than `MaxTowns`.
2. **Site:** a deterministic, bounded search around the parent: distances 2R, 2R+R/2, 3R (R = TownCfg.Radius) × 16 compass
   directions, nearest first then clockwise from north; at most `SiteChecksPerDay` path checks a town a day. A site must be:
   grass in bounds with a margin; at least 2R (Chebyshev) from every settlement, ruins included (same rule as Found); at
   least FarmPlots free grass plot tiles within 3; water and trees within PerceptionRadius walking (FirstWalkable); and a path
   from the parent centre within RouteNodeBudget (CanReach-like).
3. **Settlers:** `Settlers` grown members chosen in id order among those who can emigrate (CanEmigrate, not pregnant), at least
   one of each sex (otherwise no colony); their young children go with them (Emigrate's rule). They move with MoveTo
   (event Migrated) and walk to the new centre as migrants do.
4. **Founding:** the colony is created with the shared site/plot code from Found, but nothing comes from nothing: crops start
   at 0 (not CropMax/2), coins = the parent's coins × settlers / members (rounded down), food = FoodPerSettler × settlers,
   wood = WoodCarried — all moved from the parent's store (one event, ColonyFounded, with the amounts; a durable milestone).
   Name: generated deterministically from the faction and a counter (e.g. "New Ashford", "Ashford II").
5. **No ping-pong:** a colony counts as founded at its founding tick, so it cannot send settlers for CooldownDays; migration
   (R5) may still move hungry colonists back to a better-fed town — that is a failed colony, and it becomes a ruin (K22 stays
   the owner's question).

## State and contracts
- Settlement: `ParentId` (0 for god-founded), `LastColonyTick`. Map: colony name counter. State schema 33 (31 when drafted; main is at 32 since the 2026-12-09 integration).
- ColonyConfig canonical-hashed; `SimulationOptions.Colonies`; validation.
- Event `ColonyFounded` (new id, additive, durable milestone) — DECISIONS entry like A012.
- WorldReport: towns founded, towns alive/ruined at the end, migrations; per-town columns must cope with towns that appear.

## Tests (planned)
Ready/not-ready gates (members, food, wood, cooldown, cap, alarm); site rules (too close, ruin blocks, no water, no trees,
unreachable, map edge); settlers both sexes, children follow, pregnant stays; conservation of food, wood and coins exactly;
crops start at 0; a colony does not found its own colony before the cooldown; save/load mid-walk continues identically;
preset on/off; Default options unchanged (golden hash only moves with the schema).
