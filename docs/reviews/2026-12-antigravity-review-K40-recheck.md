Verdict: approved (0 High, 0 Medium, 0 Low).

Independent recheck of `fix/K40-goods-on-road` at `fe8f150` against the prior review base `3868adb` (`review/K40-antigravity`, `0514016`) on isolated worktree `worktrees/review-K40b-antigravity` (branch `review/K40b-antigravity`). `fe8f150` touches only `Tests/Simulation.Tests/K40Tests.cs`, `docs/reports/K40-goods-on-road.md`, and `docs/handoffs/K40.md` (zero simulation code changes since `3868adb`). Both Low test-strength findings from `0514016` are cleanly resolved, verified by mutation, and accurately documented.

## High

None.

## Medium

None.

## Low

None.

## Recheck of the three questions

1. **`HandedBack` (`Tests/Simulation.Tests/K40Tests.cs:298–331`) — mutation `MP3`, real-code reason, and stability:**
   - **Catches `MP3`:** Removing `if (e.TradePartner > 0) GoodsOnRoadChanged();` in `Simulation/SimulationWorld.Possession.cs:48` now fails `HandedBack` (`13/14`: live world books a second load from its stale `CachedDeal` and `Inbound == 0` while the copy saved while held and released at the same tick books none, so `Loads(seen) == 2` and `copy.StateHash() != world.StateHash()`).
   - **Passes for the right reason:** Holding the first trader until `Planned()` (`K40Tests.cs:309–311`) forces Town 3's member to run `PlanWork` → `TradeDeal` → `FindTradeDeal` → `Covered` → `Inbound` while the trader is held (`PossessedBy == Player`), advancing both `inboundRevision` (`inboundFood[1] = 0`) and `town3.CachedDealRevision` (`CachedDealPartner = town2`) to `marketRevision`. Because `ProcessPaths:171` always schedules `ActionStep` for `>= now + 1` even when the trader already stands on `(46, 8)` (`path.Length == 0`), stopping on the tick `Planned()` first fires guarantees `Loads(seen) == 1` with Town 3's `TradeLoad` pending. On the next tick, `Execute` runs `ReleaseCommand` → `HandBack` before `scheduler.Run` runs `ActionStep` → `LoadTrade`: `GoodsOnRoadChanged()` moves `marketRevision`, forcing `LoadTrade` → `TradeDeal` / `Inbound` to recount the released trader's load and drop the plan identically in both `world` and `copy`.
   - **Stability:** The test does not rely on hard-coded tick numbers or manual member positioning. In `Market`, Town 3 has no other work (`FarmPlots = 0`, no resources, stores above targets, `HouseCost = 0`, `Vitals = 0`), so nothing else moves `marketRevision` between `Planned()` and `LoadTrade`. Every precondition (`Loads == 1` after `Run(5)`, `ReadPossession == first.Actor`, `Planned()`, `ReadPossession == 0`, `PaidTo == [1]`) is explicitly asserted, so any future timing shift that changed who loads first or prevented planning would fail loudly rather than passing silently. Moreover, even if Town 3's trader happened to start a few tiles from `(46, 8)` so `LoadTrade` fired on `T + k` instead of `T + 1`, the subsequent `6 * Day` lockstep loop (`:323–330`) still catches both hash divergence and the extra load under `MP3`.

2. **`UsesWood` (`Tests/Simulation.Tests/K40Tests.cs:215–237`) — delayed second wood load:**
   - Line 232 now mirrors `UsesFood:207`, asserting `loads.Count == 2 && loads[1].Town == 3 && loads[1].Kind == ResourceKind.Wood && loads[1].Amount == 1 && loads[1].Tick < FirstSaleTick(seen)`.
   - Verified by mutation: both `MW1` (skipping a wood buyer in `FindTradeDeal:171` whenever `Inbound(p, Wood) > 0`) and `MW2` (returning early in `LoadTrade:266` whenever `Inbound(partner, Wood) > 0`) delay the second wood load past `FirstSaleTick(seen)` (`tick 50`) and fail `UsesWood` (`13/14`).

3. **`docs/reports/K40-goods-on-road.md` — mutation table and `MP3` explanation:**
   - **Mutation table (`:74–91`):** Every row tested (`XM1–XM5`, `XM8–XM10`, `MB`, `ML`, `MP1–MP3`, `MC1`, plus `MW1` and `MW2` at `:109–112`) matched the actual failing K40 cases exactly, including `ML` (`if (Covered(p, ResourceKind.Food)) continue;` at `Trade.cs:171`, failing all 4 wood cases; an alternative `kind == ResourceKind.Food && Covered(p, kind)` also fails `ElsewhereWood`). `XM6` (`TradeCfg.NeedTrade` gating) is covered by `Legacy`, and `XM7` (dead traders) is genuinely equivalent because `Die` calls `DropCarry` and `LeaveSettlement` (clearing `TradePartner`).
   - **Account of why `MP3` used to survive (`:99–107`):** Accurate. In `3868adb`, holding for 1 tick left `inboundRevision` and `town3.CachedDealRevision` behind `Possess`'s `marketRevision++`, so the first read after release recounted the released trader even without `HandBack`'s revision bump. Requiring a read while held (`Planned()`) closes that gap cleanly.

## What was run and what was not run

- **Ran (isolated worktree `F:\Code\game-dev\worktrees\review-K40b-antigravity`, branch `review/K40b-antigravity` from `fe8f150`, one `dotnet` process at a time):**
  - `dotnet run --project Tests/Simulation.Tests -c Release -- K40` → **14/14 test groups passed** (exit code 0, 15s).
  - `dotnet run --project Tests/Simulation.Tests -c Release` → **282/282 test groups passed** (exit code 0, 27s).
  - **18 sequential single-line mutation checks** against `dotnet run --project Tests/Simulation.Tests -c Release -- K40` (each reverted immediately via `git checkout -- <file>`, leaving `git status -s` clean before writing this review; 3m29s total):
    1. `MP3` (`Possession.cs:48`, omit `GoodsOnRoadChanged()` in `HandBack`) → **FAIL `HandedBack`** (`13/14`: `the copy saved while held differs`).
    2. `MP2` (`Possession.cs:38`, omit `GoodsOnRoadChanged()` in `Possess`) → **FAIL `Possessed`, `HandedBack`** (`12/14`).
    3. `MP1` (`Trade.cs:100`, count held traders in `Inbound`) → **FAIL `Possessed`, `HandedBack`** (`12/14`).
    4. `MW1` (`Trade.cs:171`, skip wood buyer if any wood `Inbound > 0`) → **FAIL `UsesWood`** (`13/14`, `first sale 50`).
    5. `MW2` (`Trade.cs:266`, block wood booking if any wood `Inbound > 0`) → **FAIL `UsesWood`** (`13/14`, `first sale 50`).
    6. `XM1` (`Trade.cs:171`, drop `Covered` skip in `FindTradeDeal`) → **FAIL `Elsewhere`, `ElsewhereWood`, `HandedBack`** (`11/14`).
    7. `XM2` (`Trade.cs:265`, drop `Inbound` in `LoadTrade`) → **FAIL `Split`, `UsesFood`, `UsesWood`, `ElsewhereWood`, `SaveMidTrip`** (`9/14`).
    8. `XM3` (`Trade.cs:280`, omit `GoodsOnRoadChanged()` on booking) → **FAIL 12/14** (all except `OneSeller` and `Legacy`).
    9. `XM4` (`Trade.cs:293`, omit `GoodsOnRoadChanged()` on sale) → **FAIL `OneSeller`** (`13/14`).
    10. `XM5` (`Trade.cs:236`, omit `GoodsOnRoadChanged()` on failed trip) → **FAIL `TripFails`** (`13/14`).
    11. `XM8` (`Trade.cs:77`, drop both cover bits in `BuyerSignature`) → **FAIL `UsesFood`, `UsesWood`** (`12/14`).
    12. `XM9` (`Trade.cs:94`, never refresh `Inbound`) → **FAIL 12/14** (all except `OneSeller` and `Legacy`).
    13. `XM10` (`Trade.cs:102`, do not accumulate `inboundWood`) → **FAIL `Covered`, `UsesWood`, `ElsewhereWood`, `CutForSaleCovered`** (`10/14`).
    14. `MB` (`Trade.cs:77`, drop `WoodCovered` in `BuyerSignature`) → **FAIL `UsesWood`** (`13/14`).
    15. `ML` (`Trade.cs:171`, `Covered(p, ResourceKind.Food)`) → **FAIL `Covered`, `UsesWood`, `ElsewhereWood`, `CutForSaleCovered`** (`10/14`).
    16. `ML` variant (`Trade.cs:171`, `kind == ResourceKind.Food && Covered(p, kind)`) → **FAIL `ElsewhereWood`** (`13/14`).
    17. `ML` variant (`Trade.cs:85`, `Covered` food-only) → **FAIL `ElsewhereWood`, `CutForSaleCovered`** (`12/14`).
    18. `MC1` (`Trade.cs:200`, drop `!Covered(p, Wood)` in `HasTreelessWoodBuyer`) → **FAIL `CutForSaleCovered`** (`13/14`).
- **Not run:** `XM6` (verified by code inspection against `Legacy`), `XM7` (equivalent by code inspection), `Game/Game.sln` build, the 7 Godot acceptance scenes, and `Tests/WorldReport` 20-world runs (no simulation files changed since `3868adb`).
