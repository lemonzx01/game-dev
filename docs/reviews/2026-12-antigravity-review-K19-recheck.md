Verdict: approved with 2 Low documentation findings (0 High, 0 Medium, 2 Low; 0 code or test defects).

Independent recheck of `fix/K19-hidden-threat` at `8b7fb30` (`4904f36` code/tests, `0e55995`..`8b7fb30` docs) against the follow-up review base `3f11d32` (`review/K19b-antigravity`, `ccb44e9`) on isolated worktree `worktrees/review-K19c-antigravity` (branch `review/K19c-antigravity`). Both Low findings from `ccb44e9` and the fourth-review fixes in `4904f36` are cleanly implemented and verified by the new `K19Tests` cases and mutation checks; no code or test defect remains. Two Low documentation mismatches in `docs/reports/K19-hidden-threat.md` and `docs/handoffs/K19.md` should be cleaned up before or during merge.

## High

None.

## Medium

None.

## Low

1. **Stale "not yet repeated on 4904f36" / pending step-time lines remain after commit `8b7fb30` recorded the 2026-12-12 step-time run.**
   `docs/reports/K19-hidden-threat.md:250`, `:270–275`; `docs/handoffs/K19.md:3`, `:104–105`, `:139`.
   Commit `8b7fb30` appended the quiet-machine `4904f36` step-time measurement (`0.5915 ms` vs main's `0.6457 ms`, `−8.4%`, per seed `−15.1%, −2.3%, −9.9%`, *"Criterion 6 is met on the final code"*) at `K19-hidden-threat.md:272–275` and `K19.md:104–105`, but left three contradictory passages un-updated:
   - `docs/reports/K19-hidden-threat.md:250` (acceptance table row 6) still says `on 28b51a0` and `yes on 28b51a0; not yet repeated on 4904f36`.
   - `docs/reports/K19-hidden-threat.md:270` still says *"It has not been measured again on the later commits, which produce the same worlds."* two sentences before `:272` reports the `4904f36` measurement.
   - `docs/handoffs/K19.md:139` (`## Next step`) still begins with *"Step time on 4904f36's code (criterion 6; seeds 1–3, one run at a time on a quiet machine, against main)."* as an open step (`K19.md:3` also still carries `2026-12-10`).
   - **Why it matters:** The acceptance table and `Next step` tell the owner Criterion 6 is still unmeasured on the final code, directly contradicting the prose below them.
   - **Minimal fix:** Update `K19-hidden-threat.md:250` and `:270–272` to reflect the 2026-12-12 `4904f36` measurement cleanly, and remove the completed step-time sentence from `K19.md:139`.

2. **`Still open` bullet 10 (`docs/reports/K19-hidden-threat.md:323–324`) overstates that no real tick can produce an invalid cached threat pick.**
   `docs/reports/K19-hidden-threat.md:321–325`; `Simulation/SimulationWorld.Combat.cs:81–83`; `Simulation/SimulationWorld.Mind.cs:120–126`, `:324–332`; `Simulation/SimulationWorld.WayHome.cs:24–31`.
   Line 323–324 states: *"No way to it was found in a real tick: thinking comes after all moves and deaths, and a death or a taming empties the shared picks. Test hooks can make it."*
   - For **sapients** (the only entities that ever have `ThreatRank > 0` or K19's `ScanExtraCount == 1` mark, `WayHome.cs:26`), that is true: every field `ThreatTo` reads for a sapient is invalidated via `perceptionVersion++` or `grid.Version`.
   - For **livestock or tamed animals** (`e.TamedTo != 0 || SpeciesOf(e)?.Domestic == true`), there is a real-tick path without test hooks: under K34 (`Combat.cs:83`), a tamed wolf/dragon (`TamedTo > 0`) is a `ThreatTo` livestock/tamed animals only while `other.Mind.Kind == ActionKind.Defend`. If sheep `A` caches that fighting tamed beast, then the beast leaves `ActionKind.Defend` in its own `Think` (which does not increment `perceptionVersion`), and then co-located sheep `B` (paused mid-scan) reads the cache entry in the same tick, `ValidateScanWinner` returns `false` (`valid == false`), so `RunCachedBestScan:332` clears `B`'s paused cursor before dropping the entry. That is pre-existing `main` + K34 behaviour and never affects K19's run-again mark (`ThreatRank == 0` for non-sapients), so no code change is needed.
   - **Why it matters:** Keeps `Still open` strictly accurate against `Combat.cs:83`.
   - **Minimal fix:** Narrow `K19-hidden-threat.md:323–324` to sapients (or note the pre-existing K34 livestock/tamed-beast `Defend` case).

## Recheck of the three questions

1. **Follow-up findings from `ccb44e9` — correctness and test coverage:**
   - **Finding 1 (`RunCachedBestScan` wiping a co-located reader's paused scan and `ScanExtraCount = 1` mark on a stale `rerun == 1` pick):** Fixed cleanly on the reader's side in `Simulation/SimulationWorld.Mind.cs:324–346`. Moving `ClearScanCursor(ref e.Mind)` inside `if (!countsLess)` leaves the reader's paused scan and run-again mark intact whenever a cached `NearestThreat` pick fails `StillRanks`, removes `cacheKey`, and resumes `RunMeteredBestScan` where the reader left off. Omitting the writer-side filter is sound: every co-located reader sharing `cacheKey` has `ThreatReach == int.MaxValue` (`Mind.cs:392`) and evaluates the exact same `StillRanks` predicate (either refusing and removing the stale entry without touching its cursor, or validly reusing it only if the threat genuinely rose back in rank later in the same tick). Without the fix, `StaleSharedPickLeavesOwnScan` (`K19Tests.cs:822`) fails (`M1`, `29/30`).
   - **Finding 2 (re-measuring step time on the final code):** Measured on `4904f36` on 2026-12-12 (`0.5915 ms` vs main's `0.6457 ms`, `−8.4%`, per seed `−15.1%, −2.3%, −9.9%`, identical 20 worlds), closing the benchmark requirement; this is a benchmark rather than a unit test, and the leftover "not yet repeated" doc lines are captured in Low 1.

2. **`4904f36` shared-pick refusal and dropping pending picks — every order of events and save/load:**
   - **Shared-pick refusal (`SimulationWorld.Mind.cs:322–347`):** Verified all four cache-hit outcomes (`cached.Id == 0`, `valid && !countsLess`, `valid && countsLess`, `!valid`) and all scan phases. For phases other than `NearestThreat`, `countsLess` is always `false` (behaviour identical to `main`). For `NearestThreat`, `countsLess == true` skips `ClearScanCursor`, evicts `cacheKey`, and resumes `RunMeteredBestScan` with the reader's cursor and `ScanExtraCount` preserved — whether the reader was paused (`ScanExtraCount` 0 or 1) or starting fresh (`ScanPhase.None`), and whether the cached pick was a `rerun == 1` pick or a rank-1 creature that stopped fighting earlier in the tick. Because `scanResultCache` is transient per tick (`EnsureScanCacheValid(now)`) and never crosses save boundaries, while preserved cursors and `ScanExtraCount` serialize/deserialize verbatim via `WriteMindScan`/`ReadMindScanFrom` (`Mind.cs:965–1008`), live and reloaded runs remain identical across every ordering.
   - **Dropping pending picks (`SimulationWorld.Mind.cs:61–75`):** Changing `ClearScanCursor(ref e.Mind)` to `ClearScanState(ref e.Mind)` when `e.Mind.ScanPhase == ScanPhase.NearestThreat && ThreatReach(e) != reach` clears any stray `Pending*` fields alongside the cursor (matching `StartIdle`, `Mind.cs:778`). Audited all callers of `SetResting` (`StartFight`, `BeginSleep`, `EndSleep`, `TryStart`, `StartIdle`, `Possession`): in real runs `NearestThreat` is always the first scan of `Think` (`Mind.cs:458–473`), so no valid pending picks exist yet; for a hand-made save carrying pending picks beside `ScanPhase.NearestThreat`, `ClearScanState` prevents live-vs-loaded hash divergence once `WriteMindScan` omits `Pending*` for `ScanPhase.None` (verified by `PendingPicksGoWithTheScan`, `K19Tests.cs:623`, mutation `M2` fails at `tick +1`), while later scan phases remain untouched (`LaterScanIsKeptOnLyingDown`, `K19Tests.cs:540`, mutation `M3` fails).

3. **Docs (`docs/reports/K19-hidden-threat.md` "Review" & "Still open"; `docs/handoffs/K19.md` "Unresolved"):**
   - Every count (`30` K19 cases, `298/298` full suite, `69` mutations = `66` failing + `3` unreachable/redundant, `6 + 6 + 11 + 19 + 27 = 69`), every code explanation in `Fix` and `Review`, and `Still open` bullets 1–9 match the code and tests accurately. Only the two Low items above (stale pre-`8b7fb30` step-time text and the K34 livestock caveat on `Still open` bullet 10) need minor edits.

## What was run and what was not run

- **Ran (isolated worktree `F:\Code\game-dev\worktrees\review-K19c-antigravity`, branch `review/K19c-antigravity` from `8b7fb30`, one `dotnet` process at a time):**
  - `dotnet run --project Tests/Simulation.Tests -c Release -- K19` → **30/30 test groups passed** (exit code 0, 11s).
  - `dotnet run --project Tests/Simulation.Tests -c Release` → **298/298 test groups passed** (exit code 0, 23s).
  - **10 sequential single-line mutation checks** against `dotnet run --project Tests/Simulation.Tests -c Release -- K19` (each reverted immediately via `git checkout -- <file>`, leaving `git status -s` clean before writing this review; 1m16s total):
    1. `Mind.cs:332`: move `ClearScanCursor` back before `if (!countsLess)` (reverts follow-up Finding 1) → **FAIL `StaleSharedPickLeavesOwnScan`** (`29/30`).
    2. `Mind.cs:74`: revert `ClearScanState` to `ClearScanCursor` in `SetResting` → **FAIL `PendingPicksGoWithTheScan`** (`29/30`, hash divergence at `tick +1`).
    3. `Mind.cs:74`: drop `ScanPhase == NearestThreat` guard in `SetResting` → **FAIL `LaterScanIsKeptOnLyingDown`** (`29/30`).
    4. `Mind.cs:329`: set `countsLess = false` in `RunCachedBestScan` → **FAIL `RankFellThisTick`, `StaleSharedPickLeavesOwnScan`** (`28/30`).
    5. `Mind.cs:329`: skip `StillRanks` on shared pick when `ScanExtraCount != 0` → **FAIL `StaleSharedPickLeavesOwnScan`** (`29/30`).
    6. `Mind.cs:329`: check shared pick against rank 0 only instead of `StillRanks` → **FAIL `SharedPickOfAnyRankIsTaken`** (`29/30`).
    7. `Mind.cs:309`: mark `rerun = 1` on a dead-pick restart → **FAIL `DeadPickIsNotTheRunAgain`** (`29/30`).
    8. `Mind.cs:308`: clear `rerun = 0` on a dead-pick restart → **FAIL `DeadPickKeepsTheMark`** (`29/30`).
    9. `Mind.cs:379`: `AwareDistance >= VillagerFleeDistance` in `ThreatReach` → **FAIL `DefaultSleeperScan`, `BedDownRestartsScan`** (`28/30`).
    10. `Mind.cs:369`: check `ThreatReach` at live Manhattan distance instead of `seenAt` in `StillRanks` → **FAIL `SleeperReachAtSeenDistance`** (`29/30`).
- **Not run:** `Tests/WorldReport` 20-world runs, step-time benchmarks, `Game/Game.sln` build, the 7 Godot headless acceptance scenes, and the remaining 59 rows of the 69-mutation table.
