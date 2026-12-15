Verdict: approved (0 High, 0 Medium, 0 Low).

Independent recheck of `fix/K38-famine` at `6954e81` (`b65f0af` code/tests, `d1be897`..`6954e81` docs) against the prior review base `421f431` (`review/K38-antigravity`, `cc4df08`) on isolated worktree `worktrees/review-K38b-antigravity` (branch `review/K38b-antigravity`). All six findings from `cc4df08` are correctly fixed or declined with verified rationale, nearby systems and save/load remain intact, and the report and handoff accurately describe both the fixes and the four items intentionally left open for the owner.

## High

None.

## Medium

None.

## Low

None.

## Recheck of the three questions

1. **All six findings from `cc4df08` — correctness, completeness, and test failure without the fix:**
   - **Finding 1 (queued/blocked `NeedsShelter` redirected to empty centre):** Fixed cleanly via `NeedsShelter(e, tick + 1, forRoute: true)` in `Simulation/SimulationWorld.Paths.cs:65`, `Simulation/SimulationWorld.WayHome.cs:82–91`, and `NothingToFetch` in `Simulation/SimulationWorld.Sleep.cs:204–206`. When choosing shelter (`Mind.cs:540, :649`), `forRoute` stays `false` so wild food is still searched first; when routing an already-chosen `ReturnHome` (`ProcessPaths:93` and `NoteDistantThreat:49`), `forRoute: true` drops only the expired `NoFoodUntil > now` gate while keeping `Food <= 0`, `!HoldsOwnFood`, `!OnTrip`, `TradePartner == 0`, `Thirst < DrinkStartNeed`, cold, and `Health < InjuredRestHealth` (under which `WorksFirst` is always `false`). Removing `forRoute: true` fails `K38Tests` (`37/39`, including `BlockedRouteGoesIndoors:1031`, alongside `LateRouteGoesIndoors:988`); bypassing `NothingToFetch` for routes fails `37/39` (including `badly hurt with food in hand`).
   - **Finding 2 (homeless hungry sleeper at town centre ignoring a refilled store):** Fixed cleanly for sleepers via `WakesForStore(e)` (`Simulation/SimulationWorld.Mind.cs:609`; `Simulation/SimulationWorld.Sleep.cs:279–282`), gated on `IsAsleep(e)`, `SettlementOf(e) is { Food: > 0 } s`, Chebyshev distance `<= AtTownCentre (1)`, and `CanWalk(e.X, e.Y, c => c == Cell(s.X, s.Y))`, for `ActionKind.Eat` only, without clearing `NoFoodUntil`. All 7 mutations of `WakesForStore` (removing it, allowing `Drink`, admitting awake members, dropping `CanWalk`, admitting `Food >= 0`, dropping distance cap, tightening to `== 0`) each fail `K38Tests` (`HomelessSleeperGetsUp:1209`, `HomelessSleeperEmptyStore:1222`, `SleeperBesideCentre:1247`, `StoreWakesForFoodOnly:1277`, `StoreWakeLiveEqualsLoaded:1301`, and `RipeCropsBeforeBed:394`).
   - **Finding 3 (worn-out parent holding food put to bed by `SleepOrReplan`):** Fixed cleanly by replacing `!TakesFoodHome(e, town, v, now)` in `NothingToFetch` (`SimulationWorld.Sleep.cs:205`) with `!HoldsOwnFood(e)` (`:211`). Checking the full truth table confirms `!HoldsOwnFood(e)` differs from `421f431` in one and only one case — a worn-out parent (`!WorksFirst && WorksOnceRested`) holding its own food beside its hungry child — while eliminating coupling between `NothingToFetch` and `TakesFoodHome`. Covered by `WornParentStaysUp` (`K38Tests.cs:912`, both `(650k, 600k)` and `(600k, 350k)` with live/loaded hash checks) and `FitTraderCarriesOn` (`:840`, pinning non-own trip food for fit workers); reverting to `421f431` or dropping `CarriesFood` for `WorksFirst` each fails its group.
   - **Finding 4 (missing `RestsOnIndoors` and `AtTownCentre` test guards):** Fixed completely. `HurtWithRipeCrop` (`K38Tests.cs:499`, `:524–525`) now asserts `Health < RecoveredHealth`, `RestOnNeedsColdAndHunger` (`:1060`) pins `WeatherCfg.Enabled` and `v.Hunger >= EatStartNeed`, and `OneTileIsAtCentre` (`:1083`) pins `dx == 1` vs `dx == 2` across thirst, stocked store, and food in hand. All 5 corresponding mutations fail as expected, and the mutation table in `docs/reports/K38-famine.md:186–249` has all 62 rows updated.
   - **Finding 5 (`BirthFoodReserve = 0` building before harvesting):** Declining a code change is sound. As verified by the full-night probe (`K38-famine.md:443–452`), a worker finishes the wanted house in 228 ticks and then harvests and eats at tick `4,738` (sooner than sleeping all night until `5,459` under the alternative), no preset sets `BirthFoodReserve = 0`, and changing R3's `HousingGoal` order would alter `main` and Body-off behaviour. Documented accurately at `SimulationWorld.Sleep.cs:249–251`, `K38-famine.md:443–452, :559–563`, and `K38.md:154–155`.
   - **Finding 6 (report omissions):** Completely addressed in `docs/reports/K38-famine.md`: Criterion 2 is in the acceptance table (`:469`), winter starvation is split by species (`343 → 534` herbivores `+56%`, wolves `80 → 77`, sapients `131 → 0`, matching non-winter and total counts exactly, `:512–520`), and the K24 trial-merge rabbit regression (`9/20` vs limit `7`, herbivores `4,343`) is stated plainly (`:523–527`).

2. **Nearby interactions and regressions:**
   - **Sleep and shelter:** `WakesForStore` requires `IsAsleep(e)` (always `false` with `BodyCfg.Enabled == false`), matches `CanEatAt` (`Mind.cs:347`), leaves `NoFoodUntil` untouched (so if the store empties before arrival, the sleeper returns to bed without looping), and keeps the `430k` wake threshold (`SleepScore + InertiaBonus`) uniform for housed and homeless sleepers. `RestsOnIndoors` and `InjuredRestTicks` are unchanged in behaviour and now fully pinned.
   - **Walk home and route:** Checked every path entering `WorkGoal.ReturnHome` (`NeedsShelter`, `HomeForNeedsScore`, `PlanWork`). Thirsty members, traders on a trip, stocked-store walks, and own-food carriers all continue routing to `(home.X, home.Y)` so `EndTrip` (`Trade.cs:262–275`) deposits cargo and clears cooldowns only when the store holds food.
   - **Food/water/work searches and cooldowns:** `TryStart(ActionKind.Drink)` is untouched (`StoreWakesForFoodOnly`), `NoFoodUntil` is preserved on `WakesForStore`, and default options (`Body` off) cannot hit any new branch.
   - **Save/load and determinism:** Zero new saved fields, schema `32` and golden hash unchanged, every helper reads only saved authoritative state with no RNG draws or derived caches, and live/loaded hash parity is verified across `LateRouteGoesIndoors`, `WornParentStaysUp`, and `StoreWakeLiveEqualsLoaded` (in addition to the full 307-group suite).

3. **Docs accuracy (`docs/reports/K38-famine.md` "Review" & "Still open"; `docs/handoffs/K38.md` "Unresolved") and the four intentionally open items:**
   - Every statement, count (`39` K38 cases, `307/307` full suite, `62` mutations, `343 → 534`, `3,958` reloads, step-time `-14.3%` from `0.5531` vs `0.6457 ms`), and code rationale matches the implementation and tests.
   - All four intentionally left-open items are described truthfully and are **acceptable for merge**:
     1. *Awake villager beside a stocked store waits out `NoFoodUntil` (`K38-famine.md:546–554`, `K38.md:149–151`):* Matches `Mind.cs:609` and `Sleep.cs:280` (`IsAsleep(e)`). Preserves `main`'s daytime behaviour and avoids breaking `RipeCropsBeforeBed` (confirmed by mutation `K2c`: removing `IsAsleep(e)` fails `1` of `39` K38 cases, matching the report's `ripe crops` mutation entry where the harvester eats its first load and sleeps while the guard goes unfed).
     2. *Work cooldown (`60` ticks) blocking `ReturnHome` to a refilled store beyond the centre (`K38-famine.md:555–558`, `K38.md:152–153`):* Matches `Mind.cs:645` and `Paths.cs:162`. Shared `NoWorkUntil` is pre-existing architecture; splitting it would require a schema change, and the bounded delay causes no famine deaths.
     3. *Town with `BirthFoodReserve = 0` building before harvesting (`K38-famine.md:443–452, :559–563`, `K38.md:154–155`):* Matches `Housing.cs:55, :65` and `Settlements.cs:247–250`. Non-preset edge case; leaving R3's work priority intact for the owner is right.
     4. *Fed parent going to bed with food in hand beside its hungry child (`K38-famine.md:564–567`, `K38.md:156`):* Matches `Sleep.cs:181` and `Mind.cs:560, :563` (`SleepScore 280 > WorkScore 150` when `v.Hunger < EatStartNeed`). Identical to `main` and outside K38's hungry-only scope.
   - (Owner merge considerations already flagged transparently in both docs: Acceptance 1 at `0.69` vs `0.5` due to the wrong baseline, and the combined K38+K24 trial merge reaching `9/20` worlds without rabbits vs limit `7`.)

## What was run and what was not run

- **Ran (isolated worktree `F:\Code\game-dev\worktrees\review-K38b-antigravity`, branch `review/K38b-antigravity` from `6954e81`, one `dotnet` process at a time):**
  - `dotnet run --project Tests/Simulation.Tests -c Release -- K38` → **39/39 test groups passed** (exit code 0, 20s).
  - `dotnet run --project Tests/Simulation.Tests -c Release` → **307/307 test groups passed** (exit code 0, 24s).
  - **16 sequential single-line mutation checks** against `dotnet run --project Tests/Simulation.Tests -c Release -- K38` (each reverted immediately via `git checkout -- <file>`, leaving `git status -s` clean before writing this review; 2m26s total; every failed count matched `docs/reports/K38-famine.md:188–249` exactly):
    1. `Paths.cs:65`: remove `forRoute: true` → **FAIL** (`37/39`, 2 failed).
    2. `WayHome.cs:89`: `forRoute ? true : NothingToEat(...)` → **FAIL** (`37/39`, 2 failed).
    3. `Mind.cs:609`: remove `WakesForStore(e)` bypass → **FAIL** (`35/39`, 4 failed).
    4. `Mind.cs:609`: drop `kind == ActionKind.Eat &&` → **FAIL** (`38/39`, 1 failed).
    5. `Sleep.cs:280`: drop `IsAsleep(e) &&` (awake members too) → **FAIL** (`38/39`, 1 failed).
    6. `Sleep.cs:282`: drop `CanWalk(...)` → **FAIL** (`38/39`, 1 failed).
    7. `Sleep.cs:280`: `Food: > 0` → `Food: >= 0` → **FAIL** (`38/39`, 1 failed).
    8. `Sleep.cs:281`: drop `<= AtTownCentre` distance check → **FAIL** (`38/39`, 1 failed).
    9. `Sleep.cs:281`: `<= AtTownCentre` → `== 0` → **FAIL** (`38/39`, 1 failed).
    10. `Sleep.cs:205`: revert `!HoldsOwnFood(e)` to `!TakesFoodHome(e, town, v, now)` (`421f431`) → **FAIL** (`38/39`, 1 failed).
    11. `Sleep.cs:206`: drop `CarriesFood(e)` from `WorksFirst` branch → **FAIL** (`38/39`, 1 failed).
    12. `WayHome.cs:101`: drop `&& NothingToEat(e, v, now)` from `RestsOnIndoors` → **FAIL** (`38/39`, 1 failed).
    13. `WayHome.cs:99`: drop `WeatherCfg.Enabled &&` from `RestsOnIndoors` → **FAIL** (`38/39`, 1 failed).
    14. `WayHome.cs:99`: drop `&& v.Hunger >= MindCfg.EatStartNeed` from `RestsOnIndoors` → **FAIL** (`38/39`, 1 failed).
    15. `Settlements.cs:233`: `AtTownCentre = 1` → `0` → **FAIL** (`35/39`, 4 failed).
    16. `Settlements.cs:233`: `AtTownCentre = 1` → `2` → **FAIL** (`36/39`, 3 failed).
- **Not run:** `Tests/WorldReport` 20-world runs, step-time benchmarks, the 160-day seed-1 save/load sweep, `Game/Game.sln` build, Godot headless acceptance scenes, and the remaining 46 pre-existing rows of the 62-row mutation table.
