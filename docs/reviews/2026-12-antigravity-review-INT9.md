Verdict: ready with follow-ups (0 High, 1 Medium, 1 Low).

Independent integration review (INT9) of trial merge commit `985ed5868464478033ce8c2af11442874b499f81` (`main` `66244f4` + K24 `325c47c` + K38 `d1be897` + K19 `0e55995` + K40 `fe8f150` + COL `fa2732a`), inspected and probed in detached worktree `worktrees/int9-antigravity` with this review committed on `review/INT9-antigravity` in `worktrees/review-INT9-antigravity`. The merge itself is textually clean across all 16 modified `Simulation/` files and `Tests/Simulation.Tests/Program.cs` (372/372 test groups pass). Two semantic cross-branch faults were found and reproduced by live probes on `985ed58`: a Medium paused-scan / shared-cache poisoning bug when COL's midnight `MoveTo` moves a sleeper beside the parent's tamed wolf (COL + K19), and a Low shelter-predicate mismatch where K38's `RestsOnIndoors` reads K24's widened `IsSheltered` (K24 + K38, plus COL/R5). Both have minimal one-line fixes.

## High

None.

## Medium

### 1. `MoveTo` leaves a sleeper's paused multi-tick scan alive across a town change, missing the parent's tamed wolf and poisoning `scanResultCache`
- **File and line:** `Simulation/SimulationWorld.Economy.cs:145` (`MoveTo`, called from `Simulation/SimulationWorld.Colonies.cs:107` and `Simulation/SimulationWorld.Economy.cs:117,121`), interacting with `Simulation/SimulationWorld.Mind.cs:258–353` (`RunMeteredBestScan`, `RunCachedBestScan`, `StillRanks`) and `Simulation/SimulationWorld.Combat.cs:81–83` (`ThreatTo`).
- **Which branches it needs:** **COL + K19** (COL makes midnight `MoveTo` right beside the parent's tamed wolf happen in the realism preset and explicitly keeps `ActionKind.Sleep` sleepers and walkers-to-bed at the parent; K19 adds `ThreatRank` / `StillRanks` — where a rank-2 distant wolf already recorded as `ScanBestId` still satisfies `StillRanks` and hides the now-rank-0 parent's wolf — and established the `ClearScanState` rule in `SetResting` at `Mind.cs:74` whenever a paused threat scan's eligibility changes). *(Note: `MoveTo` skipping `ClearScanState` also existed on `main` for R5 migration, which never ran in the single-town-per-faction opening.)*
- **Why it matters:** When `e.Mind.Kind == ActionKind.Sleep` (asleep or walking to bed), `MoveTo` skips `FinishAction(e, now)` so the sleeper keeps its bed/walk, then changes `e.SettlementId = to.Id` (`Economy.cs:151`) without clearing `e.Mind`'s paused scan cursor or pending picks. If `e` began `Think` on the midnight tick before `TickEconomy` and paused in `ScanPhase.NearestThreat` after scanning buckets containing the parent's tamed wolf `W` (distance 1–2, skipped while `e.SettlementId == parent.Id == W.TamedTo`), `e` resumes past `W` on the next ticks, never visits `W`, and finishes with `null` or a distant rank-2 wolf `D` (whose `StillRanks` check passes). Worse, when `share == true` (default `AwareDistance <= VillagerFleeDistance`, or awake walking to bed), `RunCachedBestScan:351` caches that stale pick under `(NearestThreat, e.Species, colony.Id, e.X, e.Y)`, so every other colonist on the same cell who thinks on the tick `e`'s scan finishes also takes the poisoned pick and misses `W`. A walking-to-bed caster paused in `ScanPhase.Heal` (with `PendingThreatId == 0`) similarly skips `NearestThreat` on resume and continues a partial `Heal` scan under the new `SettlementId`. (Medium rather than High because the default `QuerySliceBudget = 256` makes multi-tick threat scans rare in uncrowded scenes, though they are explicitly supported and tested by FIX-R2 and K19.)
- **Minimal fix:** Clear the paused scan state on the `Sleep` branch in `Simulation/SimulationWorld.Economy.cs:145`:
  ```csharp
  if (e.Mind.Kind != ActionKind.Sleep) FinishAction(e, now);
  else ClearScanState(ref e.Mind);
  ```
  Every `SaveScanCursor` path (`Mind.cs:274,290,309`; `Life.cs:102,115,127` via `Mind.cs:539`) already called `ScheduleThink(e, now + 1)`, so on the next tick `e` runs a fresh scan from `ScanPhase.None` with `to.Id` without disturbing its sleep, path, or commitment.
- **Reproducing probe (run on `985ed58`) and regression test:**
  ```csharp
  // Setup: Ashford at (8,12), radius 4, full grounds (snow west of x=13, grass east with water/tree at (22,8)/(22,9)),
  // ColonyConfig(Enabled: true, MinMembers: 5, Couples: 1, CooldownDays: 1), BodyConfig.Realistic with { GuardsKeepWatch = false },
  // MindConfig.Default with { FatiguePerTick = 0, QuerySliceBudget = 1, ThinkIntervalTicks = 10, DangerThinkIntervalTicks = 10 }, Day = 200.
  // Timid settlers S1 (#1, F) and S2 (#2, M) asleep at (8,12) (bucket (1,1)); 3 stayers (#3-#5) at (11,12);
  // parent's tamed wolf W (#6, SetTamedForTest(6, 1)) at (7,11) (bucket (0,1), Manhattan dist 2 <= AwareDistance 2);
  // wild distant wolf D (#7) at (13,12) (dist 5, rank 2).
  // At tick 399 (midnight - 1): ThinkInForTest(s1, 1); ThinkInForTest(s2, 30); Step() -> tick 400 (midnight):
  //   S1 visits W in bucket (0,1), skips W (same town 1), pauses (ScanPaused=True, Best=0);
  //   TickColonies founds Ashford II (#2) and MoveTo moves S1 and S2 to town 2 with S1.ScanPaused still True!
  // Schedule S2 to think on tick 406 (the tick S1's paused scan finishes across the remaining 6 entities in bucket (1,1)):
  // Observed on 985ed58:
  //   Control (S1 held back, S2 scans fresh from tick 401): S2 flees W at tick 408.
  //   Live (S1 finishes on tick 406, S2 thinks on tick 406):
  //     t=406 S1: act=Sleep asleep=True scan=False/0 | S2: act=Sleep asleep=True scan=False/0 visits=8
  //     t=408 S1: act=Sleep asleep=True | S2: act=Sleep asleep=True
  //   S1 missed W at dist 2 AND poisoned scanResultCache so S2 on (8,12) took the cached miss without scanning!
  // Variant P1b (S1 walking to bed: ActionKind.Sleep, Resting=false; D placed in bucket (0,1) at (3,12), dist 5, rank 2):
  //   At tick 400 after MoveTo: S1.Town=2 S1.Act=Sleep S1.Asleep=False ScanPaused=True BestId=7 BestRank=2 BestDist=5.
  //   At tick 405 S1 finishes keeping rank-2 D (K19 StillRanks == true!), overlooks D, and misses close rank-0 W at dist 2.
  ```
  Test assertion after fix: after tick 400 `MoveTo`, `!world.ThreatScanForTest(s1).Paused` (in both asleep and walking-to-bed variants), and both `S1` and `S2` wake and flee `W`.

## Low

### 2. K38's `RestsOnIndoors` uses K24's widened `IsSheltered`, waking a sheltered sleeper in another's built house into an unsheltered 1-tick `Rest` under high `InjuredRestScore`
- **File and line:** `Simulation/SimulationWorld.WayHome.cs:112–115` (`RestsOnIndoors`), `Simulation/SimulationWorld.Weather.cs:35–41` (`IsSheltered`), and `Simulation/SimulationWorld.Mind.cs:612, 731–753` (`TryStart(ActionKind.Rest)`).
- **Which branches it needs:** **K24 + K38** (and **COL** / R5 for the midnight town-move case where `HouseId == 0` while asleep in the old town's built house; also triggered by `TickHouseholds` night re-housing on K24 + K38 alone).
- **Why it matters:** K38 wrote `RestsOnIndoors` assuming `IsSheltered(e)` for a town member meant "standing on their own built house", where `ActionKind.Rest` is sheltered. K24 widened `IsSheltered(e)` to also return `true` when `IsAsleep(e)` on someone else's built house — where `ActionKind.Rest` is **not** sheltered. Default/realism scores mask this (`SleepScore 280 + InertiaBonus 150 = 430 > InjuredRestScore 220`), but `BodyConfig.Validate()` permits any `InjuredRestScore >= 1`. Whenever `InjuredRestScore >= SleepScore + InertiaBonus`, a half-healed (`InjuredRestHealth <= Health < RecoveredHealth`), hungry (`>= EatStartNeed`, `< 430k`), cooldown-blocked sleeper moved at midnight into an empty-store town (or re-housed in a starving town) gets `RestsOnIndoors == true` via K24's sleep shelter, switches from `Sleep` to `Rest`, immediately loses K24 shelter in `EndSleep` (`IsSheltered` flips `true -> false`), gets a 1-tick rest because `InjuredRestTicks` now sees `RestsOnIndoors == false`, takes cold exposure damage, and marches outdoors in the freezing night to its new house or empty colony.
- **Minimal fix:** Extract `private bool InOwnBuiltHouse(EntityState e) => HouseOf(e) is { } h && IsBuilt(h) && h.Cell == Cell(e.X, e.Y);` in `Simulation/SimulationWorld.Weather.cs:35–41` (reused by `IsSheltered`), and use `InOwnBuiltHouse(e)` in `RestsOnIndoors` (`Simulation/SimulationWorld.WayHome.cs:114`). `RestsOnIndoors` applies only to town members (`NothingToEat` requires `SettlementOf(e)`) entering `ActionKind.Rest` (never asleep), so own built house is the exact shelter condition for resting.
- **Reproducing probe (run on `985ed58`) and regression test:**
  ```csharp
  // Setup: 56x28 open grass, -8C dry weather, two human towns 30 tiles apart: OldTown (10,12) with built house at (10,14),
  // Colony (40,12) with Food=0 and no houses. Person #1 belongs to Colony (HouseId=0), asleep in OldTown's built house at (10,14),
  // Health=600_000, Hunger=350_000, NoFoodUntil=2350. Think scheduled at tick 2099 (1 tick before exposure check at 2100).
  // Observed on 985ed58:
  //   InjuredRestScore=220 (default): before=True | t2099: act=Sleep asleep=True shel=True | t2100: act=Sleep hp=600000 | t2300: pos=(10,14) act=Sleep hp=600000
  //   InjuredRestScore=450 (valid):   before=True | t2099: act=Rest  asleep=False shel=False | t2100: act=Idle  hp=568000 | t2300: pos=(40,12) act=Sleep hp=504000
  ```
  Test assertion after fix: with `InjuredRestScore = 450`, the sleeper stays `ActionKind.Sleep`, `IsSheltered == true`, at `(10, 14)` with `Health == 600_000` through tick 2300.

## Answers to the five questions

1. **Merge correctness (`git diff 66244f4 985ed58`):**
   - All 9 single-branch `Simulation/` files (`Combat.cs` K19, `Weather.cs` K24, `Possession.cs` K40, and COL's `Colonies.cs`, `Economy.cs`, `Housing.cs`, `SimulationOptions.cs`, `SimulationWorld.cs`, `Core/Commands.cs`) are byte-identical to their source branches.
   - All 7 multi-branch `Simulation/` files (`Sleep.cs` K38+COL, `Mind.cs` K38+K19, `WayHome.cs` K38+K19, `Settlements.cs` K38+COL, `Trade.cs` K40+COL, `Paths.cs` K38+COL, `Save.cs` K40+COL) merged cleanly with zero textual conflicts; programmatic hunk comparison confirmed 100% of every branch's lines are preserved in the right order, with nothing lost or doubled.
   - `Tests/Simulation.Tests/Program.cs` was the sole textual conflict and cleanly registers all five test groups (`K24`, `K38`, `K19`, `K40`, `COL`; 372 groups total).

2. **COL with K24 and K38 (midnight moves, winter, hungry, asleep, empty-store/houseless colonies):**
   - **Verified working by probes (`P3a–P3e`):**
     - Grown children asleep in their parents' built house at midnight when COL founds an empty-store (`Food == 0`), houseless colony on a freezing night (`-16 °C`) — both fed and hungry (`350k`, `NoFoodUntil` running via K38) — stay asleep and K24-sheltered through dawn with zero exposure damage and identical save/load hashes (`P3a`).
     - A hungry settler *walking to bed* (`ActionKind.Sleep, Resting = false`) to `H_old` at midnight when the colony starts empty finishes walking to `H_old`, beds down via K38 `NothingToEat` in `SleepOrReplan`, and stays K24-sheltered with zero post-bedding exposure damage (`P3d`).
     - A very hungry sleeper (`500k >= 430k`) in `H_old` when `colony.Food == 0` stays sheltered until its food cooldown expires, wakes to search once, then walks to `(colony.X, colony.Y)` (its new `HomeSpot`) to sleep outdoors (`P3e`). This is consistent with any woken colonist (and in the realism preset COL only founds in spring/summer where grass nights are `+7 °C > 0 °C`, whereas winter R5 migration requires `to.Food >= 2 * (to.Members + 1) > 0`, so waking at `>= 430k` walks to food).
     - A hungry homeless colonist already at an empty-store, houseless colony in winter sleeps on the colony's centre tile via K38 without futile `ReturnHome` loops and wakes immediately via `WakesForStore` when the store is refilled before cooldown expiry (`P3b`); by day when badly hurt, `NeedsShelter` and `RestsOnIndoors` are `false` (no house), so it rests in place until past `InjuredRestHealth`, then gathers food.
     - Winter R5 migration (made active in the opening by COL) from a starving colony back to the parent while asleep in the colony's built house, followed 50 ticks later by `TickHouseholds` assigning a free built house in the parent, keeps K24 shelter in the colony's built house through dawn with zero exposure damage (`P3c`).
   - **Fault:** Finding 2 (Low) above (`RestsOnIndoors` reading K24's widened `IsSheltered`).

3. **COL with K40 (multi-town goods on the road: new colony buyer/seller, abandonment, trader town change):**
   - **Verified working by probes (`P4a–P4e`); no faults found:**
     - **New colony as buyer (`P4a`):** `SendSettlers` calls `CreateTown` (`marketRevision++`), transfers stock/coins, and calls `MoveTo` for each settler (`marketRevision++` at least twice), so `inboundRevision`, `buyersCacheRevision`, and every town's `CachedDealRevision` are cold on the next tick. With 3 surplus wood sellers and a newly founded colony short of 10 wood (`20 < 30`), exactly two loads (`8` and `2`, total `10`) are booked and delivered, the 3rd seller sends nothing, and live == loaded tick-by-tick.
     - **Buyer colony abandoned mid-trip (`P4b`):** `AbandonIfEmpty` bumps `marketRevision++` and `RefreshBuyers` skips ruins, so no other seller books a load; the en-route trader arrives, `SellTrade` sells 0, clears `TradePartner = 0` + `GoodsOnRoadChanged()`, and returns all 4 wood home; save/load while en route to the abandoned colony succeeds and stays hash-identical.
     - **Colony as seller, abandoned on last trader's death (`P4c`):** Colony's active trader covers the buyer (second seller sends nothing while it is on the road). When the trader dies as the colony's last living member, `DropCarry` + `LeaveSettlement` (`marketRevision++`) + `AbandonIfEmpty` (`marketRevision++`) abandon the colony and immediately uncover the buyer, and the second seller delivers the exact 4 wood; save/load stays hash-identical.
     - **Trader's town changes (`P4d–P4e`):** `CanEmigrate` (`Economy.cs:127`) requires `!e.OnTrip && e.TradePartner == 0 && e.CarryAmount == 0`, so an active trader cannot be moved by COL or R5 (`P4d`). A member on `WorkGoal.TradeLoad` (`Job.Trader`, `CarryAmount == 0`) can move, and `MoveTo` calls `FinishAction`, clears `Job` and `WorkGoal`, updates `Members`, and bumps `marketRevision++`, keeping `Inbound` and save/load clean (`P4e`).

4. **Save and load (schema 33) and derived caches:**
   - **Persistence:** Schema 33 adds `options.Colonies` (JSON + canonical hash), `Settlement.ParentId`, and `Settlement.LastColonyTick` (`WriteSettlements`/`ReadSettlements`). Every field added or read by K24 (no new state), K38 (`NoFoodUntil`, `NoWaterUntil`, `WorkGoal`, `Vitals`, `Houses`, `pathQueue`, `Plots`), K19 (`ScanBestMetric` rank+distance, `ScanExtraCount` rerun flag, validated by `ReadMindScanFrom`), and K40 (`TradePartner`, `OnTrip`, `CarryKind`, `CarryAmount`, `PossessedBy`, `BlockedBuyers`, `NoTimber`) survives schema-33 reload cleanly. Neither COL's `ReadSettlements` time-order checks nor `ValidateSettlementEntities` reject valid states from the other branches (verified across `P3a`, `P4a–P4e` including a trader en route to an abandoned colony, and a 300-tick realism-preset save/load sweep `P5`).
   - **Derived caches:**
     - `houseSiteRevision` / `s.CachedSiteRevision` (COL): no other branch mutates terrain, plots, or houses without bumping `houseSiteRevision`; starts cold on load.
     - `marketRevision` / `buyersCacheRevision` / `inboundRevision` / `s.CachedDealRevision` (MKT + K40): every cross-branch mutation affecting `BuyLevel`, `KeepLevel`, `CanSell`, `Covered`, `Inbound`, or `Abandoned` bumps `marketRevision` (or `InvalidateSettlementEconomy`); starts cold on load.
     - `scanResultCache` + paused `MindState` scan cursor (FIX-R2 + K19): **Finding 1 (Medium)** — `MoveTo` bumps `perceptionVersion++` (clearing same-tick `scanResultCache`) but leaves a sleeper's paused `ScanPhase` intact, which later writes a stale entry into `scanResultCache` for the new town.

5. **Most important untested cross-branch cases (5 concrete setups):**
   1. **COL + K19 — Paused threat scan across midnight `MoveTo` beside parent's tamed wolf (Finding 1):** Setup in Finding 1 above (both asleep sleeper and walking-to-bed settler with rank-2 distant wolf `D` in `ScanBestId` and parent's tamed wolf `W` at distance 2, plus a second settler `S2` sharing the cell and thinking on the resume tick).
   2. **K24 + K38 (+ COL/R5) — `RestsOnIndoors` must not wake a K24-sheltered sleeper in another's built house (Finding 2):** Setup in Finding 2 above (`InjuredRestScore = 450`, `-8 °C`, half-healed hungry sleeper moved to an empty-store town while asleep in the old town's built house).
   3. **COL + K24 + K38 — Midnight colony founding on a freezing night into an empty-store, houseless colony, plus `WakesForStore`:** Parent town (`DaysPerSeason = 2`, Spring `+12 °C`, Summer `-8 °C`, `Food = 0`, `Wood = 100`, 2 built houses) sends fed and hungry (`350k`, on cooldown) grown children asleep — and one hungry walker-to-bed — at Summer midnight; assert zero post-bedding exposure damage and save/load hash equality; then place a hungry (`500k`) homeless colonist asleep on the empty colony's centre with cooldown running, refill the store, and assert `WakesForStore` wakes it to eat before cooldown expiry.
   4. **COL + K40 — New colony as multi-seller wood buyer, abandoned buyer mid-trip, and abandoned seller on last trader's death:** `NeedTrade = true`, `WoodTarget = 30`, `WoodCarried = 20`, `AbandonEmptyTowns = true`, parent + 2 surplus wood sellers founding a colony (`Wood = 20`): assert exact `8 + 2 = 10` wood booked/sold (3rd seller sends 0) and live == loaded; then (a) abandon the buyer colony mid-trip (save/load succeeds, 0 sold, full cargo returned, other seller sends nothing) and (b) kill a seller colony's guard and sole active trader covering a 4-wood shortfall (colony abandoned, buyer uncovered, other seller delivers exact 4 wood).
   5. **COL + K24 + K38 — Winter R5 migration from colony to parent while asleep, re-housed by `TickHouseholds` 50 ticks later:** Two same-faction towns (parent stocked with a free built house, colony empty with a built house) in freezing winter (`-8 °C`); a hungry (`350k`) adult asleep in the colony's house emigrates at midnight (`HouseId -> 0`) and is assigned the parent's free house 50 ticks later while still asleep in the colony's house; assert `IsSheltered == true` before and after `TickHouseholds`, zero exposure damage through dawn, and save/load hash equality.

## What was run and what was not run

- **Ran** (detached worktree `worktrees/int9-antigravity` at `985ed5868464478033ce8c2af11442874b499f81`, one `dotnet` process at a time; no simulation code modified, temporary probe file deleted and `Tests/Simulation.Tests/Program.cs` restored clean afterward):
  - `dotnet run --project Tests/Simulation.Tests -c Release` → **372/372 test groups passed** (exit code 0, 34.6s).
  - Temporary cross-branch probe suite (`INT9Probes.cs`, 5 probe groups covering `P1`/`P1b`, `P2`, `P3a–P3e`, `P4a–P4e`, and `P5` 300-tick realism save/load sweep) via `dotnet run --project Tests/Simulation.Tests -c Release -- INT9` → **5/5 ran cleanly** (exit code 0), reproducing Finding 1 (`P1`/`P1b`) and Finding 2 (`P2`) and verifying Q2–Q4 (`P3`, `P4`, `P5`).
  - Git merge-integrity verification comparing `66244f4..985ed58` against each of the five parent commits (`325c47c`, `d1be897`, `0e55995`, `fe8f150`, `fa2732a`) across all 16 modified `Simulation/` files and `Tests/Simulation.Tests/Program.cs`.
- **Not run:**
  - `Tests/WorldReport` 20-world runs (excluded by task instructions; known issues K42, sheep starvation, and rabbits were not re-investigated or reported).
  - `Game/Game.sln` build and the 7 Godot acceptance scenes (only `Game/Presentation/EventFeed.cs` changed by 2 lines from COL, already verified on COL).
  - Empirical execution of the proposed 1-line fixes (no simulation code was edited in any worktree; both fixes were verified by code trace against all callers of `SaveScanCursor`, `MoveTo`, `IsSheltered`, and `RestsOnIndoors`).
