Verdict: approved with 2 Low documentation findings (0 High, 0 Medium, 2 Low; 0 code or test defects).

Independent recheck of `feat/COL-colonies` at `56f0ea5a842020455b607c24f416cf6abd18accb` against the prior review base `77ae890152ca627187a2213fa16018d4aa07e9d2` (`review/COL-antigravity`, `a37390d`) on isolated worktree `worktrees/review-COLb-antigravity` (branch `review/COLb-antigravity`). All six findings from `a37390d` are cleanly resolved in code and tests or kept for sound reasons. No code or test defect remains; two Low documentation mismatches in `docs/reports/COL-colonies.md` and `docs/handoffs/COL.md` should be cleaned up before or during merge.

## High

None.

## Medium

None.

## Low

1. **Stale pre-re-measurement numbers and contradictory run provenance remain in `docs/reports/COL-colonies.md` and `docs/handoffs/COL.md`.**
   `docs/reports/COL-colonies.md:4–5`, `:53–55`, `:72`, `:112`, `:245`; `docs/handoffs/COL.md:44`, `:53–54`, `:78`, `:93–96`, `:116`, `:126`.
   While all core updated figures from the 2026-12-12 re-measurement agree arithmetically and across the updated sections (`119` colonies, `106 of 106` founded by day 200, `6` rabbit extinctions / `311` vs `267` alive / `+2.2`, `16,677` vs `5,202` people = `833.9` vs `260.1` = `3.2×`, `5.8%` vs `5.1%` starvation share, step-time ratios `0.725 / 0.646 = 1.12×` overall and `1.527 / 0.983 = 1.55×` on days 161–240 with `603 / 253 = 2.4×` people, `285/285` full suite, `17` COL groups), several older passages were left un-updated and contradict the new text:
   - `docs/reports/COL-colonies.md:4–5` still opens with *"Rabbits are at their limit: 7 worlds without rabbits... Two adversarial reviews were run"*, contradicting `:67`, `:172`, `:242` and `docs/handoffs/COL.md:38, :105, :114` (`6` worlds without rabbits; third independent review). (`COL-colonies.md:112` also opens `## Review` with *"Two adversarial reviews ran on the change"* above three review entries.)
   - `docs/handoffs/COL.md:53–54` and `:93–96` still describe the pre-third-review measurement: `:53` says *"The 20 worlds ran on the build after the first review"*, contradicting `:32` and `:104` (*"measured again on 2026-12-12 with the third review's fixes"*); `:94` claims *"no event dropped on any day"* across the 20 worlds, contradicting `COL-colonies.md:92` (*"dropped events were not counted again for this one"*); `:44` and `:95` (and `COL-colonies.md:72`) state the seed-3 97-tick reload sweep without noting `COL-colonies.md:208` (*"run on 77ae890, not again"*); `:54` and `:96` (and `COL-colonies.md:53–55`) still claim the final build's daily hashes match the earlier measured build, which no longer applies now that `fa2732a` was measured directly and differs from `77ae890` on seeds 5, 7, 9 and 12.
   - `docs/handoffs/COL.md:116` still quotes **`4,966 R5 moves`** (the `77ae890` count), contradicting `COL-colonies.md:90–91` (**`4,940` R5 migrations**, noting `4,966` was the first measurement).
   - `docs/handoffs/COL.md:78` still lists `Tests/Simulation.Tests/COLTests.cs (new, 11 groups)` (and omits `SimulationWorld.Paths.cs` from `## Changes`, though `:107` lists it), contradicting `:85` (`17 COL groups`). Minor wording leftovers: `COL.md:126` omits *"who are not old"* (present in `COL-colonies.md:260`), and `COL-colonies.md:245` says *"by 7 a world"* while `:84` moved from `+7.2` to `+7.5`.
   - **Why it matters:** The owner reviews the report and handoff to make the merge decision; contradictory provenance on what ran on the final build vs `77ae890` and stale headline numbers (`7` rabbits, `4,966` moves, `11` groups) obscure the true evidence.
   - **Minimal fix:** Sync the opening summary (`COL-colonies.md:4–5`, `:53–55`, `:72`, `:112`, `:245`) and the handoff's stale blocks (`COL.md:44`, `:53–54`, `:78`, `:93–96`, `:116`, `:126`) with the 2026-12-12 re-measurement and explicitly mark the seed-3 reload sweep and dropped-event check as `77ae890`-only everywhere they appear.

2. **Inaccurate mating-rule rationale in `docs/reports/COL-colonies.md:187` (and narrow framing of the K34 wolf owner question at `:205` / `docs/handoffs/COL.md:111`).**
   `docs/reports/COL-colonies.md:187`, `:205`; `docs/handoffs/COL.md:111`; `Simulation/SimulationWorld.Life.cs:54–56`, `:80`, `:121`; `Simulation/SimulationWorld.Colonies.cs:143–145`; `Tests/Simulation.Tests/COLTests.cs:965–969`.
   - `docs/reports/COL-colonies.md:187` explains keeping elder men home as *"(only adults mate)"*. In `SimulationWorld.Life.cs`, `CanAttemptMate` (`:54–56`) requires `StageOf(e, now) == LifeStage.Adult` for **females** only; `MateVisitor` (`:80`) and `TryScanMate` (`:121`) admit any male with `StageOf(m, now) != LifeStage.Juvenile`, so `LifeStage.Elder` males can father children. The code comment in `SimulationWorld.Colonies.cs:143–144` already states the accurate reasons (an elder woman cannot conceive, elders have at most a fifth of their lifespan left, and ID order would send them first).
   - Separately, `COL-colonies.md:205` and `COL.md:111` frame the open K34 wolf question as *"whether a tamer's own wolf should follow"*, whereas `COLTests.ParentsWolf` (`:965–969`) shows that brave departing colonists (`Bravery >= FightBackBravery` with `>= 2` nearby allies) wake up and kill *any* peaceful sleeping parent-owned wolf beside them — not only a wolf they personally tamed.
   - **Why it matters:** Keeps the report aligned with `Life.cs` and gives the owner the full scope of the K34 wolf question before deciding.
   - **Minimal fix:** Replace `(only adults mate)` in `COL-colonies.md:187` with the `Colonies.cs:143–144` rationale, and note in `COL-colonies.md:205` / `COL.md:111` that brave departing settlers can also kill a parent's peaceful tamed wolf on the way out.

## Recheck of the six questions

1. **Finding 1 (`houseSiteRevision` cache and un-taken proposals):**
   - **Cache soundness:** Audited every input read by `FindHouseSite`, `FirstWalkable` and `IsHouseSite` (`SimulationWorld.Housing.cs:81–152`) across `Simulation/`: `terrain[]` (written only in `ApplyTerrain`, `Paths.cs:216–217`, and fresh `Load`, `Save.cs:284`), `settlements`/`Plots` (added only in `CreateTown`, `Settlements.cs:172–175`, and `ReadSettlements`), `houses`/`h.Cell` (mutated only in `MoveCutOffSites`, `Housing.cs:136–137`; `StartHouse`, `Housing.cs:161–162`; `AddHouseForTest`, `Housing.cs:402–403`; and `ReadHousesFrom`), `resources` node presence (`ResourceStore` nodes/index are fixed at construction, `Resources.cs:54–66`; `IsHouseSite` never reads `Amount`), and immutable town coordinates/config. On `Load`, `houseSiteRevision` starts at `0`, every restored `Settlement` starts with `CachedSiteRevision = -1` (`Settlements.cs:95`), and nothing calls `FindHouseSite` during `Load`. No runtime path, reload, or test hook can leave a stale cached answer.
   - **Mutation coverage:** Removing each of the five `houseSiteRevision++` bumps, changing `CachedSiteRevision` initialization from `-1` to `0`, or disabling the cache each fails the three new COL groups (`OneWalk`, `KeptSite`, `KeptSiteTaken`) — exact results below.
   - **Un-taken proposals (`PlanWork` called twice per work start, flat `houses` list, world-wide budgets):** Only cost remains, no correctness defect. `PlanWork` (`Mind.cs:562, :654`) is idempotent within a tick and now hits the O(1) `FindHouseSite` cache; linear `houses` scans remain in `UnfinishedHouse`/`TickHouseholds`, and world-wide budgets still carry forward deterministically at 8 full towns (`ARCHITECTURE.md §4`), while reported step time dropped from `2.45×` to `1.12×` overall (`3.6×` to `1.55×` on days 161–240).

2. **Finding 2 (elders excluded from `PickSettlers`):**
   - As noted in Low 2, `CanAttemptMate` checks `LifeStage.Adult` only on females (`Life.cs:56`), while males only need `!= LifeStage.Juvenile` (`Life.cs:80, :121`).
   - Even so, excluding both elder women and elder men (`Colonies.cs:145`) is the right rule: elders have at most 20% of their lifespan left (≤40 days in Realism), and ascending-ID selection would otherwise send dying elder men ahead of young adults, risking a 1-couple colony losing its only male before building and conceiving. Ageless species (`LifespanTicks == 0`, `LifeStage.None`) are unaffected (`COLTests.cs:432–437`).
   - It will not stall a healthy growing town: humans/demons mature at 16 days and stay `Adult` for ~144 days (`Data/species.json:6–7`), and an empty `PickSettlers` result does not stamp `LastColonyTick`, so the town retries the next day once a young couple matures. Only a degenerate/dying town whose remaining unsettled men are all elders with no boys maturing would hold off, which is acceptable.

3. **Finding 3 (`ReadSettlements` load check):**
   - Cannot refuse any save a real world can write (`Settlements.cs:481–485`). Every settlement is created inside `Advance` at `next >= 1` (`1 <= FoundedTick <= tick`; tick 0 has 0 settlements). `ColonyConfig.Validate` (`CooldownDays >= 1`) and `CalendarConfig.Validate` (`TicksPerDay >= 1`) guarantee `now - Math.Max(FoundedTick, LastColonyTick) >= 1`, so `s.LastColonyTick > s.FoundedTick` and `parent.FoundedTick < s.FoundedTick` always hold strictly. `SendSettlers` stamps `parent.LastColonyTick = now == colony.FoundedTick`, and later attempts only increase it.
   - Using strict `<` on `parent.Abandoned && parent.AbandonedTick < s.FoundedTick` (rather than `<=`) is sound: no real run without test hooks can empty a parent on its founding tick (`moving.Count < parent.Members` at the end of `Step`), while `<` avoids refusing a save where `KillForTest` (or a test `phase`) empties the parent immediately after tick `now` (`COLTests.cs:757–762`).

4. **Findings 4 and 5 (`FindColonySite` early exit and `Share` rounding):**
   - Checking `if (LastColonyPathChecks >= ColonyCfg.SiteChecksPerDay) return null;` at the top of the ring loop (`Colonies.cs:199`) is right: once the last path check fails, the next iteration exits before `LastColonyCandidates++` and `IsColonySite`, while a successful last path check still returns `(x, y)` on line 206.
   - Both new share cases (`Founding` `poor`: `34 * 4 / 6 = 22.67` food, `100 * 4 / 6 = 66.67` coins; `Settlers` `family`: `120 * 5 / 7 = 85.71` coins plus child counted in the `50`-food cap) have fractional parts `> 0.5`. Confirmed by mutation that round-up, round-to-nearest, and giving the indivisible remainder to the colony all fail both groups (`15/17`).

5. **Finding 6 (midnight bedtime and parent's tamed wolf):**
   - **Walking to bed sleeps at the parent (`Economy.cs:142–145`):** Accepted — not a fault. Cancelling `ActionKind.Sleep` when `!IsAsleep(e)` causes `Think` at midnight+1 to restart `ActionKind.Sleep` toward the new town, sending one settler — or a young child in R5 `MigrantBedtime` — across the map alone in the dark while the other settlers (or the child's sleeping mother) sleep in Ashford until 05:00. All four bedtime cases and reload hash parity are now pinned by `Bedtime` and `MigrantBedtime`.
   - **Parent's tamed wolf feared (`COLTests.ParentsWolf`):** Accepted for this branch — not a COL fault. Existing K34/T019/R5 rules make taming town-owned (`TamedTo`) and explicitly require people of another town to fear a tamed wolf (`K34Tests.StrangersFear`), so changing `ThreatTo` here would contradict accepted K34 behaviour. Raising the policy choice for the owner is right (with the broader framing noted in Low 2).

6. **Report and handoff consistency:**
   - The re-measured core numbers (20 worlds, `1.12×` / `1.55×` step time, `285` groups, `17` COL groups) are arithmetically consistent and match across updated sections, but leftover pre-re-measurement paragraphs and figures contradict them as detailed in Low 1.

## What was run and what was not run

- **Ran (isolated worktree `F:\Code\game-dev\worktrees\review-COLb-antigravity`, branch `review/COLb-antigravity` from `56f0ea5`, one `dotnet` process at a time):**
  - `dotnet run --project Tests/Simulation.Tests -c Release -- COL` → **17/17 test groups passed** (exit code 0, 20s).
  - `dotnet run --project Tests/Simulation.Tests -c Release` → **285/285 test groups passed** (exit code 0, 16s).
  - **15 sequential single-line mutation checks** against `dotnet run --project Tests/Simulation.Tests -c Release -- COL` (each reverted immediately via `git checkout -- <file>`, leaving `git status -s` clean before writing this review; 1m29s total):
    1. Remove `houseSiteRevision++` in `MoveCutOffSites` (`Housing.cs:137`) → **FAIL `KeptSite`** (`16/17`: `the kept site is (11,14), a walk finds none (t450)`).
    2. Remove `houseSiteRevision++` in `StartHouse` (`Housing.cs:162`) → **FAIL `KeptSite`, `Sites`, `Corrupt`** (`14/17`).
    3. Remove `houseSiteRevision++` in `AddHouseForTest` (`Housing.cs:403`) → **FAIL `KeptSiteTaken`** (`16/17`: `the kept site is (5,10), a walk finds (5,14) (t63)`).
    4. Remove `houseSiteRevision++` in `ApplyTerrain` (`Paths.cs:217`) → **FAIL `KeptSite`** (`16/17`: `the kept site is none, a walk finds (5,16) (t422)`).
    5. Remove `houseSiteRevision++` in `CreateTown` (`Settlements.cs:175`) → **FAIL `KeptSiteTaken`** (`16/17`: `the kept site is (5,14), a walk finds none (t64)`).
    6. Change `CachedSiteRevision = -1` to `0` (`Settlements.cs:95`) → **FAIL `KeptSite` (`(0,0)` on reload), `Settlers`, `SaveLoad`, `Bedtime`, `MigrantBedtime`** (`12/17`).
    7. Disable cache (`if (true)` in `FindHouseSite`, `Housing.cs:111`) → **FAIL `OneWalk`** (`16/17`: `230 walks; 230 when each decision walks`).
    8. Remove elder exclusion (`Colonies.cs:145`) → **FAIL `Settlers`** (`16/17`).
    9. Restrict elder exclusion to females only (`Colonies.cs:145`) → **FAIL `Settlers`** (`16/17`).
    10. Tighten ruin check `<` to `<=` (`Settlements.cs:484`) → **FAIL `Corrupt`** (`16/17`: rejects valid `emptied` save).
    11. Loosen own-try check `<=` to `<` (`Settlements.cs:482`) → **FAIL `Corrupt`** (`16/17`: `"a try in the town's founding tick"`).
    12. Move `SiteChecksPerDay` check back below `IsColonySite` (`Colonies.cs:199`) → **FAIL `BoundedWork`** (`16/17`: `6 candidates, 1337 cells`).
    13. `Share` round-up (`ceil`) → **FAIL `Founding`, `Settlers`** (`15/17`: `23 food and 67 coins go, 11 and 33 stay`).
    14. `Share` round-to-nearest → **FAIL `Founding`, `Settlers`** (`15/17`: `23 food and 67 coins go, 11 and 33 stay`).
    15. `Share` remainder given to colony (`stock - floor(stock * stayers / members)`) → **FAIL `Founding`, `Settlers`** (`15/17`: `23 food and 67 coins go, 11 and 33 stay`).
- **Not run:** `Game/Game.sln` build, the 7 Godot headless acceptance scenes, `Tests/WorldReport` 20-world / step-time runs, and the 133 earlier mutations from `77ae890`.
