Verdicts: K42 approved with follow-ups; COL fix (57d213c) approved; K38 fix (8e0ca5e) approved.

Independent review (INT10) of dangling trial merge commit `afff504809cbb182ea25e42334714f6c42aeb05c` (INT9 merge `985ed58` + K42 `0cf4319` + COL fix `57d213c` + K38 fix `8e0ca5e`), inspected and tested in detached worktree `worktrees/int10-antigravity` with this report and `docs/reviews/INT10Tests.cs.txt` committed on `review/INT10-antigravity` in `worktrees/review-INT10-antigravity`. The baseline suite passes **379/379** test groups on unmodified `afff504`, all three Part B cross-branch integration test groups (`INT10Tests.cs.txt`, covering INT9 cases 3, 4, and 5 with save/load hash equality) pass **3/3** on unmodified `afff504`, and **16 single-line mutations** (10 for Part A, 6 for Part B) were run and cleanly undone. No simulation code changes were left in any worktree.

---

## Findings by severity

### High
None.

### Medium
None.

### Low

#### 1. K42: `NoWorkUntil` is not cleared on `LoadTrade` or on a successful `RouteFromHome`, causing false triggers from pre-trip cooldowns and 59 ticks of ignored danger detours
- **File and line:** `Simulation/SimulationWorld.Paths.cs:74–75` (`LastWayHomeFailed`), `Simulation/SimulationWorld.Paths.cs:117–122, 199` (`ProcessPaths`), and `Simulation/SimulationWorld.Trade.cs:275–280` (`LoadTrade`); interacting with `Simulation/SimulationWorld.WayHome.cs:56–71` (`NoteDistantThreat`), `Simulation/SimulationWorld.Taming.cs:172, 184, 192` (`TameStep`), and `Simulation/SimulationWorld.Possession.cs:109` (`PlayerAct`).
- **Why it matters:** `LastWayHomeFailed` tests `e.OnTrip && e.Mind.NoWorkUntil > 0 && now - e.Mind.NoWorkUntil < TownCfg.WorkCooldownTicks`. Because `NoWorkUntil` is left untouched both when a trip begins and when `RouteFromHome` succeeds, two edge cases misfire:
  1. **Stale pre-trip `NoWorkUntil` (Part A.1a):** Before starting a trip, any failed `Work`/`Read` path (`Paths.cs:192`), any AI `Tame` step including a successful feed (`Taming.cs:172, 184, 192`), or a possessed `PlayerVerb.Feed` (`Possession.cs:109`) sets `NoWorkUntil = T + 60`. Once `now >= T + 60`, `OnCooldown` becomes `false` and the villager can immediately execute `LoadTrade`. If `ReturnHome` then begins within the next 59 ticks — either after an immediate outbound failure (`FailTradeOutbound` at `Paths.cs:185` / `OnPathBlocked` at `Paths.cs:216`) or after selling at a nearby town (`< ~25` tiles away at 2 ticks/tile, common between a parent town and its daughter colony) — `LastWayHomeFailed` is **`true` on the very first `ReturnHome` search**, even though no way home ever failed. `ProcessPaths` skips `WayRoundDanger` (`!fromHome` at `Paths.cs:122`) and reserves up to `PathNodeBudgetPerTick` (4,000) nodes. Reproduced with a live probe on open 48x24 grass (`RouteNodeBudget = 2000`): a villager fed a deer before loading at tick `113`, sold 10 tiles away at tick `134`, and walked straight onto a remembered danger cell at `(15, 12)` (`RoutesFromHome = 1`, `minDangerDist = 0`).
  2. **59-tick window after `RouteFromHome` succeeds (Part A.1d):** After a real `ReturnHome` failure at `T0` (`NoWorkUntil = T0 + 60`), `RouteFromHome` runs at `T0 + 60` and succeeds, leaving `NoWorkUntil == T0 + 60`. For the next 59 ticks (`T0 + 60 .. T0 + 119`), `LastWayHomeFailed` stays `true`. If the trader spots a distant threat along its path during those 59 ticks, `NoteDistantThreat` (`WayHome.cs:64–68`) checks `WayRoundDanger`, sees the route runs too close to the threat, and calls `RequestPath(e, ActionKind.Work)` specifically to detour around it — yet `ProcessPaths` sees `fromHome == true`, drops `detour`, and calls `RouteFromHome` again straight toward the threat. If the trader then triggers `Flee` and restarts `ReturnHome` before `T0 + 120`, `RouteFromHome` runs again without a detour, walking the trader back into the remembered threat until `T0 + 120`. Reproduced with a live probe on K42's `Lane()` map: after `RouteFromHome` succeeded at tick `103` (`RoutesFromHome = 1`), spawning a wolf 6 tiles ahead along `y = 2` triggered `NoteDistantThreat` -> second `RouteFromHome` (`finalRoutes = 2`), walking to distance `1` of the wolf (`flees = 22`).
- **Minimal fix:** Clear `e.Mind.NoWorkUntil = 0;` in two places:
  1. In `LoadTrade` (`Simulation/SimulationWorld.Trade.cs:277`, after `e.OnTrip = true;`): `TradeLoad` already passed `!OnCooldown`, so `NoWorkUntil <= now` and clearing it cannot shorten any active cooldown (`OnCooldown` and `PlayerAct(Feed)` only test `> now`).
  2. In `ProcessPaths` (`Simulation/SimulationWorld.Paths.cs:199`, when `path is not null`): `if (fromHome) e.Mind.NoWorkUntil = 0;`. If `RouteFromHome` fails (`path is null`), line 192 still refreshes `NoWorkUntil = now + TownCfg.WorkCooldownTicks` so repeated rescues of a stranded trader still work as intended; if it succeeds, a subsequent `NoteDistantThreat` or post-`Flee` `ReturnHome` on open ground immediately regains `WayRoundDanger` (and if the trader is still trapped in a pocket where the plain search fails, it falls back to `RouteFromHome` after one cooldown).
- **Test:**
  - *Pre-trip cooldown:* Open grass map with two towns 10 tiles apart, a tameable deer beside Ashford, and remembered danger at `(15, 12)`. Let a villager complete one `TameFed`, enable the trade deal, wait for the return trip, and assert `RoutesFromHome == 0` and that the trader stays clear of `(15, 12)` (`minDangerDist > DangerCfg.RememberedDangerKeepClear`).
  - *Post-`RouteFromHome` replan:* On `Lane()`, after `RouteFromHome` succeeds (`RoutesFromHome == 1`) and the trader reaches `y = 2`, spawn a wolf 6 tiles ahead along `y = 2`; assert `NoteDistantThreat` replans with `WayRoundDanger` rather than incrementing `RoutesFromHome` again.

#### 2. K42: No test pins `!fromHome &&` on the danger detour guard (`Paths.cs:122`)
- **File and line:** `Tests/Simulation.Tests/K42Tests.cs` (covering `Simulation/SimulationWorld.Paths.cs:122`).
- **Why it matters:** Removing `!fromHome &&` from line 122 (`M7_K42_keep_detour_on_fromHome`) survived all 5 K42 test groups (`5/5 passed`). When `2 * longBudget < PathNodeBudgetPerTick` and the trader has recent danger memory, omitting `!fromHome &&` causes `ProcessPaths:124–126` to compute a non-zero `around` budget (`<= PathNodeBudgetPerTick - budget`) and inflate `need = budget + around` even though `RouteFromHome` never executes the detour search, unnecessarily delaying the request behind the budget gate at line 127.
- **Minimal fix:** Add a K42 test case (or sub-check in `TwiceTheNodes`) with `RouteNodeBudget = 120`, `PathNodeBudgetPerTick = 400`, a remembered danger near the lane, and an earlier small search in the same tick spending 120 nodes (leaving `remaining = 280 >= 240`, `< 240 + 160 = 400`): assert the `fromHome` search runs in that tick rather than waiting for an unused detour reserve.
- **Test:** Included in the minimal fix above; fails immediately under `M7`.

#### 3. COL `57d213c` test note: `PausedScan` does not distinguish `ClearScanState` from `ClearScanCursor`
- **File and line:** `Tests/Simulation.Tests/COLTests.cs:969–1007` (`PausedScan`), testing `Simulation/SimulationWorld.Economy.cs:148`.
- **Why it matters:** The production fix (`else ClearScanState(ref e.Mind);`) is completely correct and closes both INT9 variants (asleep sleeper and walking-to-bed settler, including stale `ScanBestId`, `scanResultCache` poisoning, and `PendingThreatId`/`PendingHealId` across `ScanPhase.Heal`). However, replacing `ClearScanState` with `ClearScanCursor` (`M8b`) passed all 18 COL groups (`18/18`), because `PausedScan` does not seed a mid-`ScanPhase.Heal` pending pick (`PendingThreatId` / `PendingHealId`) or a lower-ID rank-2 distant wolf in `ScanBestId` (its wolf is the highest entity ID in its bucket). Not a simulation fault; logged as a test-strength note only.
- **Minimal fix:** Optional follow-up: add a walking-to-bed caster or a second settler sharing the cell with a distant wolf so `ClearScanCursor`-only also fails `PausedScan`.

---

## Part A: Detailed review of `git diff 985ed58 afff504 -- Simulation Tests`

### 1. K42 (`0cf4319` — `Simulation/SimulationWorld.Paths.cs`, `Tests/Simulation.Tests/K42Tests.cs`)

- **a. Can `NoWorkUntil`, for someone on a trip, come from anything other than a failed way home?**
  - **While `e.OnTrip == true`: No.** All 6 writers of `NoWorkUntil` in `Simulation/` were audited:
    - `Paths.cs:192` (`ActionKind.Work` or `ActionKind.Read`): outbound `TradeTravel` path failures hit `Paths.cs:184–185` (`FailTradeOutbound`) and do *not* set `NoWorkUntil`; `ActionKind.Read` requires `PlanWork == WorkGoal.None` (`WantsToRead`), which is false while `e.OnTrip`. Only failed `ReturnHome` reaches line 192 while `e.OnTrip`.
    - `Taming.cs:172, 184, 192` (`TameStep`) and `Possession.cs:109` (`PlayerVerb.Feed`): both require `IsEligibleFeeder` (`Taming.cs:37–38`), which rejects `feeder.OnTrip`.
    - `OnPathBlocked` (`Paths.cs:206–221`), `SellTrade` (`Trade.cs:285–308`), hunger (`Eat` -> `NoFoodUntil`), thirst (`Drink` -> `NoWaterUntil`), and combat (`Defend` -> `UnreachableUntil`, `Flee` -> none) never write `NoWorkUntil`.
  - **Carried over from *before* `e.OnTrip` became `true`: Yes — see Low Finding 1.** A pre-trip `Work`/`Read` failure or `Tame`/`Feed` cooldown that expired `< 60` ticks before `ReturnHome` starts triggers `LastWayHomeFailed == true` on the very first `ReturnHome` search (`K42Probe a`). Clearing `NoWorkUntil = 0` in `LoadTrade` closes this cleanly.

- **b. Is the reversed path always valid?**
  - **Yes.** `Navigation.FindPath` (`Simulation/Systems/Navigation.cs`) expands strictly 4-connected cardinal steps (`Steps = N, W, E, S`), so there are no diagonal moves or corner-cutting asymmetries; passability depends solely on `TerrainMeta.IsPassable(terrain[cell])`, which is symmetric in both directions.
  - Because `NeedsShelter` (`WayHome.cs:98`) returns `false` while `e.OnTrip`, `LongRouteGoal` (`Paths.cs:65`) always returns the town centre `(home.X, home.Y)`, which is always passable (`Found`, `IsColonySite`, `ApplyTerrain`, `ReadSettlements`).
  - Boundary lengths in `RouteFromHome` (`Paths.cs:86–91`):
    - `path is null` -> returns `null` (handled as `PathFailed` + cooldown).
    - `path.Length == 0` (standing at `home`) -> returns empty `int[0]`, scheduled at `now + 1` (`Paths.cs:201`), and `StepWork` completes `EndTrip` on the next tick.
    - `path.Length == 1` (`e` is 1 cardinal step from `home`, `path = [Cell(e)]`) -> loop runs 0 times, `back = [Cell(home)]`: first step is adjacent to `e` and last step is `home`.
    - `path.Length == k >= 2` (`path = [c_1, ..., c_{k-1}, Cell(e)]`, with `c_1` adjacent to `home`) -> `back[i] = path[k - 2 - i]` for `i = 0 .. k - 2` (`back[0] = c_{k-1}` adjacent to `e`, each consecutive pair adjacent and passable, `back[k-2] = c_1` adjacent to `home`) and `back[k-1] = Cell(home)`.

- **c. Tick node budget (`PathNodeBudgetPerTick`), starvation, and requeueing:**
  - **Never exceeds `PathNodeBudgetPerTick`:** `longBudget = Math.Min(TradeCfg.RouteNodeBudget, MindCfg.PathNodeBudgetPerTick)` (`long`), `budget = fromHome ? Math.Min(2 * longBudget, MindCfg.PathNodeBudgetPerTick) : ...`, `detour = null` -> `around = 0`, `need = budget <= PathNodeBudgetPerTick`. `long` arithmetic prevents overflow. Confirmed by `M5_K42_no_tick_cap` (removing `Math.Min(..., PathNodeBudgetPerTick)` immediately caused infinite requeueing and failed `WithinTheTick`).
  - **Never requeues forever:** Once at the head of `pathQueue` on the next tick, `remaining == PathNodeBudgetPerTick >= need` and `routeSearchesLeft == RouteSearchesPerTick >= 1`, so it is guaranteed to dequeue and run on that tick.
  - **Starvation bound:** Because `ProcessPaths` breaks at line 127 when `remaining < need`, a `fromHome` request needing the full `PathNodeBudgetPerTick` (default 4,000) stalls queued requests behind it for the remainder of the current tick (if anything already spent >= 1 node), then runs first on the next tick. Note that `remaining -= expanded` (`Paths.cs:178`) deducts *actual* expansions, not `need`, so a quick rescue (e.g. 200 nodes) leaves 3,800 nodes for requests behind it in the same tick. Only an actually failing 4,000-node search consumes a full tick, and then goes on `WorkCooldownTicks` (60 ticks) cooldown. Even in an extreme 8-town world where all 16 max traders were permanently stranded, they could consume at most 16 out of 60 ticks.

- **d. Danger detour skipped for `fromHome`:**
  - **Two distinct cases:**
    1. **Un-cleared `NoWorkUntil` after `RouteFromHome` succeeds (Low Finding 1):** For 59 ticks after a successful `RouteFromHome`, `NoteDistantThreat` and post-`Flee` `ReturnHome` restarts still see `LastWayHomeFailed == true` and skip `WayRoundDanger`, repeatedly routing straight into the remembered danger even on open ground where a normal 2,000-node detour would succeed (`K42Probe d`). Fixed by clearing `NoWorkUntil = 0` when `RouteFromHome` succeeds.
    2. **Still trapped in a dead-end pocket (> 2,000 nodes from `e`):** Even after clearing `NoWorkUntil`, if the only route out of the pocket passes a remembered threat and the plain search from `e` always fails, the trader will wait one `WorkCooldownTicks` (60 ticks) after fleeing back into the pocket before `RouteFromHome` runs again without a detour. That rate-limited retry (once per 60 ticks, while live threats move and danger memory decays) is acceptable and preferable to starving permanently inside the pocket.

- **e. Save/load between the two searches, possession, and abandoned home town:**
  - **Save/load:** `LastWayHomeFailed` reads only persisted fields (`e.OnTrip` and `e.Mind.NoWorkUntil`, saved at `Save.cs:150` / loaded at `Save.cs:539`). `K42Tests.WayBack` verifies exact `StateHash` equality when reloading mid-cooldown between the failed search and `RouteFromHome`.
  - **Possession:** `Possess` preserves `OnTrip` and `NoWorkUntil`; `HandBack` resumes AI cleanly (`OnCooldown` still gates `Work` while `now < NoWorkUntil`). If the player holds the trader for `< 60` ticks past `NoWorkUntil` and walks it elsewhere before handing back, `LastWayHomeFailed` triggers one `RouteFromHome` (bounded and safe); if held `>= 60` ticks past `NoWorkUntil`, it expires naturally.
  - **Abandoned home town:** Cannot happen while the trader is alive. `Settlement.Members` includes traders on trips, `CanEmigrate` rejects `OnTrip`, and `AbandonIfEmpty` only runs when `Members == 0` (so at least this trader keeps `home.Members >= 1` until it dies, at which point `LeaveSettlement` decrements `TradersOut` and `Members`).

- **f. Who still stays lost (> 4,000 nodes from home):**
  - Bounded and safe. Each failed `RouteFromHome` emits `PathFailed`, sets `NoWorkUntil = now + WorkCooldownTicks` (60), and finishes the action. Retry work is capped at `<= PathNodeBudgetPerTick` once per 60 ticks per lost trader; `Navigation` reuses its pre-allocated buffers (no unbounded memory growth); when the trader eventually dies, `LeaveSettlement` (`Trade.cs:364`) decrements `s.TradersOut` and clears `e.OnTrip`/`e.TradePartner`, preventing any counter leak.

### 2. COL `57d213c` (`Simulation/SimulationWorld.Economy.cs:148`, `Tests/Simulation.Tests/COLTests.cs:969–1007`)
- **Fixes both INT9 variants:** Adding `else ClearScanState(ref e.Mind);` on the `e.Mind.Kind == ActionKind.Sleep` branch in `MoveTo` (`Economy.cs:148`) clears `ScanPhase`, `ScanBucket`, `ScanLastId`, `ScanBestId`, `ScanBestDistance`, `ScanBestRank`, `ScanBestFlag`, `PendingThreatId`, and `PendingHealId` for both asleep sleepers and walkers-to-bed without disturbing sleep, path, or commitment. Every `SaveScanCursor` path already called `ScheduleThink(e, now + 1)`, so on the next tick the settler restarts a fresh scan from `ScanPhase.None` under the new `SettlementId`, seeing the parent's tamed wolf immediately and never writing a stale pick into `scanResultCache`.
- **Test verification:** Removing `else ClearScanState(ref e.Mind);` (`M8`) fails `COLTests.PausedScan` (`17/18 passed`: `"the looks round begun as Ashford's are dropped"`). See Low Finding 3 regarding `M8b`.

### 3. K38 `8e0ca5e` (`Simulation/SimulationWorld.WayHome.cs:115`, `Tests/Simulation.Tests/K38Tests.cs:475–493`)
- **Fixes INT9 Finding 2 completely:** Replacing `IsSheltered(e)` with `HouseOf(e) is { } house && IsBuilt(house) && house.Cell == Cell(e.X, e.Y)` in `RestsOnIndoors` (`WayHome.cs:115`) ensures a hungry half-healed sleeper staying under K24 shelter in another town's or another villager's built house is never woken to lie down in `ActionKind.Rest` (where `IsSheltered` would immediately become `false` and expose it to cold).
- **Test verification on `afff504` (with K24 merged):** Reverting line 115 to `IsSheltered(e)` (`M9`) fails `K38Tests.OwnHouseOnly` (`39/40 passed`: `"own house False: 4 rests, Rest"`).

---

## Part B: Cross-branch integration tests (`docs/reviews/INT10Tests.cs.txt`)

One new test file was written covering INT9 cases 3, 4, and 5, registered in `Tests/Simulation.Tests/Program.cs` inside `worktrees/int10-antigravity` only, verified **3/3 passing** on unmodified `afff504`, mutation-tested (6 mutations below), copied to `docs/reviews/INT10Tests.cs.txt`, and removed from `worktrees/int10-antigravity`:

1. **Case 3 (`FreezingColonyAndWakesForStore` — COL + K24 + K38):** Parent town (`DaysPerSeason = 2`, Spring `+12 °C`, Summer `-8 °C`, `Food = 0`, 2 built houses) founds a colony at Summer midnight (`tick 4800`) with fed and hungry (`350k`, on cooldown) grown children asleep in `h1` and a hungry grown child mid-walk to `h2`. Verifies K24 shelter, K38 `NothingToEat` bedding for the walker, freezing temperature (`< 0 °C`), zero post-bedding cold damage through 480 night ticks, and `StateHash` equality against a reload taken at founding. Then places a very hungry (`500k`) homeless colonist asleep on the empty colony's centre with `> 40` ticks of food-search cooldown left, refills the store to 20 food, reloads right at the refill, and verifies `WakesForStore` wakes it to eat from the store before cooldown expiry with identical live/loaded `StateHash`.
2. **Case 4 (`ColonyGoodsOnTheRoad` — COL + K40):**
   - **(a)** Newly founded colony (`Wood = 20`, shortfall `10`) with three surplus wood sellers receives exact `8 + 2 = 10` wood (3rd seller sends 0), with wood & coin conservation and `StateHash` equality across both a founding reload and a mid-trip reload.
   - **(b)** Buyer colony (`Wood = 26`, shortfall `4`) abandoned while a 4-wood load is en route: reload taken after abandonment matches live `StateHash`, other seller sends nothing, trader sells 0 and returns all 4 wood home.
   - **(c)** Colony as wood seller covering TownB's 4-wood shortfall while TownC also has surplus: TownC respects Colony 4's wood on the road, stays idle after Colony 4's non-trader member dies, and once Colony 4's last member (the active trader) dies and abandons the colony, TownC uncovers TownB and delivers exact 4 wood with live == reload `StateHash`.
3. **Case 5 (`WinterMigrationRehousedAsleep` — COL + K24 + K38):** Colony founded from Ashford runs lean in freezing winter (`-8 °C`). A hungry (`350k`) adult asleep in the colony's built house migrates back to Ashford at Winter midnight (`HouseId -> 0`, K24-sheltered) and 50 ticks later `TickHouseholds` assigns Ashford's free built house while he still sleeps in the colony's house. Verifies `IsSheltered == true` before and after re-housing, freezing temperature (`< 0 °C`), zero cold exposure damage through 300 winter-night ticks, and `StateHash` equality against reloads taken both right after migration and right after re-housing.

---

## Mutations and observed results

All 16 mutations were applied one at a time in `worktrees/int10-antigravity` with one `dotnet` process at a time and immediately reverted via `git checkout -- <file>`.

### Part A mutations (10)

| ID | Target (`file:line`) | Mutation | Command | Result |
|---|---|---|---|---|
| `M1` | `SimulationWorld.Paths.cs:117` | `bool fromHome = false;` | `... -- K42` | **FAIL 2/5** (`WayBack`, `TwiceTheNodes`, `WithinTheTick` failed) |
| `M2` | `SimulationWorld.Paths.cs:75` | Drop `e.OnTrip &&` in `LastWayHomeFailed` | `... -- K42` | **FAIL 4/5** (`OnlyOnATrip`: `2 searches from home`) |
| `M3` | `SimulationWorld.Paths.cs:75` | Drop `< TownCfg.WorkCooldownTicks` window (`NoWorkUntil > 0` only) | `... -- K42` | **FAIL 4/5** (`WayBack`: `home from the lane, 2 searches from home in all`) |
| `M4` | `SimulationWorld.Paths.cs:118` | Remove `2 *` doubling on `fromHome` budget | `... -- K42` | **FAIL 3/5** (`TwiceTheNodes`, `WithinTheTick` failed) |
| `M5` | `SimulationWorld.Paths.cs:118` | Drop `Math.Min(..., PathNodeBudgetPerTick)` cap (`2 * longBudget`) | `... -- K42` | **FAIL 4/5** (`WithinTheTick`: `the way home was searched from home, more than once`) |
| `M6` | `SimulationWorld.Paths.cs:89` | Off-by-one reversal `path[path.Length - 1 - i]` | `... -- K42` | **FAIL 4/5** (`WayBack`: `one tile a step: (4, 14) to (4, 12)`) |
| `M7` | `SimulationWorld.Paths.cs:122` | Drop `!fromHome &&` from `detour` | `... -- K42` | **SURVIVED 5/5** (Low Finding 2) |
| `M8` | `SimulationWorld.Economy.cs:148` | Remove `else ClearScanState(ref e.Mind);` | `... -- COL` | **FAIL 17/18** (`PausedScan`: `the looks round begun as Ashford's are dropped`) |
| `M8b` | `SimulationWorld.Economy.cs:148` | Replace `ClearScanState` with `ClearScanCursor` | `... -- COL` | **SURVIVED 18/18** (Low Finding 3) |
| `M9` | `SimulationWorld.WayHome.cs:115` | Revert own-house check back to `IsSheltered(e)` | `... -- K38` | **FAIL 39/40** (`OwnHouseOnly`: `own house False: 4 rests, Rest`) |

### Part B mutations (6, against `INT10Tests`)

| ID | Target (`file:line`) | Mutation | Command | Result |
|---|---|---|---|---|
| `MB1` | `SimulationWorld.Weather.cs:40` | Replace K24 sleep-shelter fallback with `return false;` | `... -- INT10` | **FAIL 1/3** (Case 3: `hungry sleeper K24-sheltered in h1`; Case 5: `asleep in colony's built house with HouseId=0 and K24 shelter`) |
| `MB2` | `SimulationWorld.Mind.cs:667` | Remove `WakesForStore(e)` bypass from `ActionKind.Eat` cooldown | `... -- INT10` | **FAIL 2/3** (Case 3: `WakesForStore woke colonist to eat from refilled store before cooldown ended (ateAt=-1, cooldown=6940, food=20)`) |
| `MB3` | `SimulationWorld.Trade.cs:265` | Remove `partnerStock += Inbound(partner, kind)` in `LoadTrade` | `... -- INT10` | **FAIL 2/3** (Case 4: `4a exact 8+2=10 wood to colony (loads=8,8, sold=16, wood=36)`) |
| `MB4` | `SimulationWorld.Trade.cs:171` | Remove `if (Covered(p, kind)) continue;` in `FindTradeDeal` | `... -- INT10` | **FAIL 2/3** (Case 4: `4a exact 8+2=10 wood to colony (loads=8,2, sold=8, wood=28)`) |
| `MB5` | `SimulationWorld.Trade.cs:291` | Remove `partner.Abandoned ? 0 :` in `SellTrade` | `... -- INT10` | **FAIL 2/3** (Case 4: `4b unsold load returned home (wood 116 -> 116)`) |
| `MB6` | `SimulationWorld.Weather.cs:40` | Restrict K24 sleep shelter to `HouseOf(e) is null` only | `... -- INT10` | **FAIL 2/3** (Case 5 only: `still asleep in colony's built house and K24-sheltered after re-housing`) |

---

## What was run and what was not run

- **Ran** (detached worktree `worktrees/int10-antigravity` at `afff504809cbb182ea25e42334714f6c42aeb05c`, strictly one `dotnet` process at a time; all temporary test/probe files and mutations removed and verified clean with `git status -s` empty):
  - `dotnet run --project Tests/Simulation.Tests -c Release` (unmodified `afff504`) → **379/379 test groups passed** (exit code 0, 25.8s).
  - Part A mutation checks (`M1`–`M9`, `M8b`, 10 runs against `-- K42`, `-- COL`, `-- K38`).
  - Temporary K42 probes (`K42Probe a` and `K42Probe d`) verifying Low Finding 1 on unmodified `afff504` (removed afterward).
  - `dotnet run --project Tests/Simulation.Tests -c Release -- INT10` (unmodified `afff504` with `INT10Tests.cs`) → **3/3 test groups passed** (exit code 0).
  - Part B mutation checks (`MB1`–`MB6`, 6 runs against `-- INT10`) + final unmodified `INT10` confirmation (**3/3 passed**, exit code 0).
  - Verified `git branch --contains afff504809cbb182ea25e42334714f6c42aeb05c` is empty (remains a dangling commit).
- **Not run:**
  - `Tests/WorldReport` 20-world runs (excluded by task instructions).
  - `Game/Game.sln` build and Godot acceptance scenes (no files under `Game/` changed in `985ed58..afff504`).
  - Execution of the proposed fix for Low Finding 1 (no simulation code changes permitted; verified by code trace against all `NoWorkUntil` readers and writers).
