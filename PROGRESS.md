# Progress & handoff

## Current state

T001–T014 DONE and merged to main (2026-11-24; T003–T014 merged by owner instruction without independent review). Main verified: simulation suite 68/68, Godot acceptance T007 + T008 pass, Game/Sandbox/Benchmarks build. Performance baseline: docs/PERFORMANCE.md (1,000 animals p99 ≈ 3–4 ms/tick). Playable: `Play.cmd` + docs/PLAYING.md (God tools, F5/F9 save/load). T015 settlements merged (human Ashford + demon Cinderhold in the opening scene). Remaining roadmap: T018 owner playtest, T016 trade/guards, T017 skills/reading, T018 playtest/build, T019–T020 stretch.

## Handoff log

### 2026-12-23 | Claude Code | ISO2 and P5 merged on main (not pushed)
- Owner approval 2026-12-23. ISO2 is 6617e6f, P5 (Antigravity) is 6ebcab8, both cut from 9a48e38, no conflicts. They were merged and tested on `integrate/ISO2-P5`, then main moved to it. `Simulation/` and `Tests/` are unchanged, so the save format (schema 32) does not change.
- On the merged code: Game build 0 warnings, 8/8 Godot acceptances (ArtAcceptance is new), Simulation.Tests 268/268. NOT RUN: a person playing with the V key, long runs with the drawing on.
- Missing art, only in the owner's Gemini chat: `39d-cottage-204-cell.png` (also mends the low door of the thatched cottage), `41k-house-tile-204-cell.png`, `57-ground-grass-b-204-cell.png`, `58-ground-grass-c-204-cell.png`. `build/windows` is still the export of 2026-12-08.
- Under way on their own branches: INT11 (six simulation branches), SIZE2 (body sizes), LIFE (a person's story), NEWWORLD (new world button), FUN (plan and the design of B slice 1).

### 2026-12-22 | Claude Code | UX1 and UX2 merged on main, with the isometric view (not pushed)
- Owner approval 2026-12-22. UX1 (3450e39) is built on `feat/ISO-isometric`, so ISO up to ca2c15e came in with it; UX2 is 8f6d9dc. No conflicts; `Simulation/` and `Tests/` are unchanged, so the save format (schema 32) does not change. ISO stays in progress (later art sheets not imported).
- On main after the merge: Game build 0 warnings, 7/7 Godot acceptances, Simulation.Tests 268/268; a 45-frame run in a real window drew the new opening. NOT RUN: long runs, a window other than 1152x648; the owner has tried earlier versions but not reported on the final one.
- The 49 untracked art sheets in the main checkout were byte-identical to the committed ones and are now tracked. New art needed one `--import` in this checkout (X3). `build/windows` is still the export of 2026-12-08, without any of this.

### 2026-12-09 | Claude Code | LR, MKT, RG and PP integrated on main (not pushed)
- Merged in the order LR, MKT, RG, PP; state schemas renumbered LR 30, MKT 31, RG 32 (golden `C33CC8E1…`). After the last merge: Simulation.Tests 268/268, Game build 0 warnings, 7 Godot acceptances pass, WorldReport builds (one old warning) and reports both RG's and PP's wolf counts. COL (paused, stacked on MKT) and ISO (in progress) are not merged. Review (7 agents): comment and doc fixes only; with default options, and with the realism preset's new features off, runs are identical to main (6 worlds x 60 days, daily digests); each feature alone is identical to its own branch; a save/load sweep of the full preset (6 worlds x 60 days, reload every 97 ticks) stayed identical. 10 worlds x 60 days on the full preset: wolves alive on all, towns 2/2, starvation 4.5% of deaths, 56 sales, 104 shots.

### 2026-12-09 | Claude Code | PP predator-prey closed (acceptance not met) and merged
- Owner decision C: no variant kept a wild wolf population to day 240 (behaviour options, caps, about 20 wolf life histories, map-edge arrivals A, reverted; A's pairs alive at day 240, on 8 of 20 worlds, were mostly that year's arrivals or their pups). Merged: the report and the WorldReport wild-wolf measures; K36. COL waited for a K36 fix and needs a new resume condition from the owner.

### 2026-12-09 | Claude Code | RG ranged guards merged
- About a third of guards shoot a bow and a third a crossbow (realism preset); event `Shot` (226), possession verb `Shoot`. 20 worlds x 240 days against main: rabbits +7 a world at day 120; deer, sheep and people level; wolves still die out. K41, P5. No archer sprites or arrows on screen yet.

### 2026-12-09 | Claude Code | MKT need-driven trade merged
- Towns buy and sell food by size, restock wood, and a town with no trees buys its wood (K13 partly fixed). 100 worlds x 60 days: sales 282 to 613; starvation, towns and species level. K10 and K13 updated, K40. Not seen on screen.

### 2026-12-09 | Claude Code | LR long-run collapse merged (done partial)
- Hungry tamed and farm animals graze up to 8 tiles beyond their leash (realism preset). 20 worlds x 240 days: starvation −67%, worlds without rabbits 17 to 6, without deer 8 to 4; wolves still die out (K36). K37–K39. Not seen on screen.

### 2026-12-08 | Claude Code | K34 livestock fear merged
- Sheep and tamed animals do not flee a tamed hunter (unless a player holds it or it fights). 238/238 tests, sweep and 7 acceptances pass. 100 worlds: sheep 4186 to 5044, flights from tamed wolves 2.0M to 0, wolves and starvation unchanged within noise. Not watched on screen.

### 2026-12-08 | Claude Code | K2 brave tamer merged (done partial)
- Very brave adults (950 wolf, 970 dragon) stay with the animal they court; pups of tamed wolves are tame. Schema 29. 232/232 tests, sweep and 7 acceptances pass. 100 worlds: wolf tames 56 to 286, wild wolves level, sheep -18% (K34), fights halved. Dragons by test only; not watched on screen.

### 2026-12-08 | Claude Code | FIX-K18 defender path merged
Defenders walk round obstacles and give up foes they cannot reach. Schema 28, old saves rejected. 221/221 tests; ecology unchanged over 40 worlds. Report: docs/reports/FIX-K18.md. Not seen on screen.

### 2026-12-08 | Claude Code | R7 stores and households merged
Full stores stop the harvest; parents take food to hungry children (K20, K14). Schema 27, old saves rejected. 211/211 tests; DONE partial (K30, K31). Report: docs/reports/R7-stores-households.md. Not seen on screen.

### 2026-12-07 | Claude Code | T020 possession merged
Play any creature (P/X, WASD, E R T H Y Z); schema 26, old saves rejected. 202/202 tests, 7 Godot acceptances. Report: docs/reports/T020-possession.md. Not tried by a person.

### 2026-12-07 | Claude Code | R6 disease and wounds merged
One fever (wounds, rotting carcasses, town outbreaks), spread, immunity, Heal; schema 25, old saves rejected. 193/193 tests, 6 Godot acceptances, 17,872 save/load round trips, no speed regression. Wolves lost on 1 of 20 worlds (totals level), so DONE partial. Report: docs/reports/R6-disease.md. Not seen on screen.

**2026-12-06 | Claude Code | R5 economy and migration | main | merged (self-reviewed, A009)**

- Food spoils 2% a day, prices follow stock, hungry members of a lean town move within their faction, empty towns become ruins (A012). Schema 24: older saves rejected. 184/184 tests, 6 Godot acceptances, sweep clean. 20 worlds x 60 days: starvation share 14.4% (was 14.2%), no townsfolk deaths. Migration and ruins never occur in the two-town opening. docs/reports/R5-economy.md.

**2026-12-05 | Claude Code | FIX-R4 the way home | main | merged**

- Members sleep at home from any distance, ignore a distant predator that is not after them, walk round remembered danger, go indoors when hurt and cold; worn-out defenders drop a fight not yet joined. 173/173 tests, 6 Godot acceptances, sweep clean. 20 worlds x 60 days: townsfolk exposure/thirst deaths 3 -> 0, starvation share 14.5 -> 14.2%. docs/reports/FIX-R4-way-home.md.

**2026-12-05 | Claude Code | R4 weather, cold and shelter | main | merged**

- Daily weather from seed (rain, snow, drought); cold harms the unsheltered (houses shelter people, forest shelters animals), heat raises thirst, rain/drought change growth. Schema 23, 165/165 tests, 6 Godot acceptances, save/load sweep clean. 60 days: starvation share 16.6% (before 16.0%), 2 townsfolk froze while cut off by a wolf. Not seen on screen; nobody seeks shelter on purpose. docs/reports/R4-weather.md.

**2026-12-05 | Claude Code | R3 houses and households | main | merged**

- Houses from stored wood and shared labour; births need a bed and a food reserve; couples share a house; children stay near a parent; home is the sleeping place and refuge. Review found 5 real defects, all fixed. Schema 22, 157/157 tests, 6 Godot acceptances, save/load sweep clean. 60 days: towns reach 31–41 people in 13–19 houses. Not seen on screen; parents bringing food deferred. docs/reports/R3-houses.md.

**2026-12-05 | Claude Code | RD townsfolk thirst | main | merged**

- Members with no water in sight walk back to the town centre; towns founded near water; wolf thirst 60%. Review caught a save that failed to load while a guard walked home (fixed). 0 townsfolk thirst deaths over 10 seeds at 30 and 60 days. Schema 21, 144/144 tests, 6 Godot acceptances. docs/reports/RD-town-water.md.

**2026-11-25 | Claude Code | RP predator viability | main | merged (partial acceptance)**

- Diagnosed with WorldReport --trace-wolves: wolves died resting inside town grounds (guards), of thirst (water search only 8 tiles) and in boom-bust. Fixes (Body on): roaming when hungry predator or failed water/food search; wild predators keep out of town grounds (no hunting, roaming, resting there); one wolf pair per 32 animals, sheep at the towns; rabbit/wolf tuning; winter growth 60%. 60 days x 5 seeds: wolves alive 5/5, max share 41.8%, starvation <25% on 4/5 (seed 2: 29.3%). Schema 20, 141/141 tests, all 6 Godot acceptances. docs/reports/RP-predators.md, docs/handoffs/RP.md.

**2026-11-25 | Claude Code | RB ecology balance | main | merged (partial acceptance)**

- Measured with WorldReport (now per-species deaths + SUMMARY line + --species). Realism preset shared by game and tool; breeding seasons; rabbit/deer/sheep tuning. 10 seeds x 30 days: starvation avg 18.7% (was ~55%), max species share 43.8% (was up to 88%), all species alive; starvation <25% on 7/10 seeds. 60 days: wolves die out on 4/5 seeds -> task RP. Schema 19, 136/136 tests, all 6 Godot acceptances. docs/reports/RB-balance.md, docs/handoffs/RB.md.

**2026-11-25 | Claude Code | FIX-R3 (Codex review of R1) | main | merged (self-reviewed, A009)**

- 15 of 17 findings fixed with regressions (two mutation-checked), #4 partly (per-cell noise coalescing), #15 open (owner decision). Highs: rest/sleep rates now identical live vs loaded; fight noise independent of event-log capacity; bed-down rechecks eligibility at dawn. Schema 18. 134/134 tests, all 6 Godot acceptances, --body p99 1.68 ms. Handoff docs/handoffs/FIX-R3.md.

**2026-11-25 | Antigravity + Claude Code | R2 danger response | main | merged**

- Antigravity: integer threat assessment, guard retreat + town alarm (TownAlarm/GuardRetreated/TownAlarmEnded), Gather action, group defence, danger-memory avoidance; schema 17; 123/123 tests. Claude Code: integrated with main, rewrote EffectsAcceptance for the new behaviour, upright sleeping frames for animals. All 6 Godot acceptances pass; --body 1,000-entity p99 1.56 ms. Fixes K1.

**2026-11-25 | Claude Code | Integrated Codex R1 review + WorldReport | main | merged**

- Codex's R1 review (17 findings) merged; fixes queued as FIX-R3 after R2. WorldReport tool merged (Tests/WorldReport; fixed a stray brace that broke its build on the committed branch). Its 30-day example shows an ecology imbalance (K10) -> task RB.

**2026-11-25 | Claude Code | R1 species bodies + sleep | main | merged (self-reviewed, A009)**

- BodyConfig (off by default, on in the game): per-species hunger/thirst rates via the vitals anchor, sleep/wake windows (diurnal/nocturnal), townsfolk sleep at home, guards keep watch, fights wake sleepers, 400%/250% healing asleep/resting. Schema 16. 117/117 tests, all 6 Godot acceptances pass. Handoff docs/handoffs/R1.md.

**2026-11-25 | Claude Code | Realism roadmap | main | docs**

- Owner direction: simulation realism first, graphics later (only need to stay readable). docs/design/realism-roadmap.md defines R1–R6 with acceptance; TASKS.md rows R1–R5 added. All start after FIX-R2 merges (Antigravity holds Simulation/** now).

**2026-11-25 | Google Antigravity | FIX-R2 review fixes for T019 (simulation) | main | merged (self-reviewed, A009)**

- Fixed T019 simulation review findings `1–9, 14, 15-sim` from `docs/reviews/2026-11-codex-review-T019.md` on `fix/R2-review-T019` (`Simulation/**`, `Tests/**`, `docs/handoffs/FIX-R2.md` only; zero `Game/**`, `tools/**`, `Assets/**`, or `Data/**` edits; `ReadAdventure` signature unchanged; shared helpers `CanCastFirebolt`/`CastFirebolt`, `CanHeal`/`CastHeal`, `CanHunt`, `IsEligibleFeeder`/`CanFeedAnimal`/`Feed`, and `Attack`/`Hurt` extracted for T020 reuse):
  - **High (#1–#2):** `HuntStep` re-checks `CanHunt` before movement/fatigue/damage/XP; `Load` validates `ManaTick` bounds, species `TameTrust` limits, and `TamerId` allocation (living or archived dead feeder).
  - **Medium (#3–#9, #13 Open):** Revalidated concurrent feeder claims (`TameStep`/`Feed`), added expiring `TameAttemptUntil` (`Schema 15`) preserving completed durable bonds, charged `FatiguePerAttack` on `Heal`, widened `Damage`/`ManaAt`/`Feed` arithmetic against signed overflow, enforced town-radius animal leashes across `Wander`/`Chase`/`Flee`/`Eat`/`Drink` + deterministic `ReturnHomeStep`, and added `CandidateVisitBudgetPerTick = 16384`/`QuerySliceBudget = 256`, resumable `ScanPhase` cursors, per-tick query cache, and zero-allocation `SpatialGrid.IGridVisitor` scans. Finding `#13` (architectural 256-milestone archive cap per `ARCHITECTURE.md §9`) left **Open** with concrete design proposal in `docs/handoffs/FIX-R2.md`.
  - **Low (#14, #15-sim):** Strengthened `T019Tests` (`Dragon`, `Magic`, `SaveMidAction`) and added `FixR2Tests #14/#15` proving sequence-ordered retaliation, pre-save partial bond & active combat replay, exact Firebolt/Heal costs, and rejected targets causing zero debit/hit.
- StateSchema bumped `14 -> 15` (`1 6169E3B9DB1C72B55C0C7F35FAEC8177A21797E8121BB03010FA8A5C33BF9F9F`).
- Merged `fix/R2-review-T019` into `main`: `Simulation.Tests` **112/112** pass; 1,000-entity 3,000-tick benchmark → `p50 0.936 ms, p99 1.912 ms, 26.1 KB/tick` (vs pre-FIX-R2 `~2.6 ms` p99, `88.0 KB/tick`); `Game.csproj` Debug 0 warnings/errors; Godot headless `EffectsAcceptance` (`tick=8`) and `SettlementAcceptance` (`tick=3002`) pass. Handoff `docs/handoffs/FIX-R2.md`.

**2026-11-25 | Claude Code | Owner character art | main | merged (self-reviewed, A009)**

- Owner AI-generated art (4 JPEGs) imported by tools/art/import_owner_art.py into Game/Assets/Art/owner_sheet.png (grid recovery, median per art pixel, magenta key, derived poses); renderer draws people 2 cells tall, guards in the guard sprite, dragon at 2x. All 6 Godot acceptances pass; frames docs/handoffs/owner-art-*.png. Tool/terms of the image generator still to be recorded. Handoff docs/handoffs/owner-art.md.

**2026-11-25 | Claude Code | FIX-R2-visuals | main | merged (self-reviewed, A009)**

- T019 review findings 10/11/12/15(visual)/2(inspector) fixed in Game/** with EffectsAcceptance regressions (mutation-checked for #10). Simulation findings handed to Antigravity as FIX-R2. All 6 Godot acceptances pass. Handoff docs/handoffs/FIX-R2-visuals.md.

**2026-11-25 | Claude Code | T018-mood takeover + T019 review integrated | main | merged**

- Codex's T018-mood (stopped at its usage limit, uncommitted) reviewed and finished: town lamp falloff fixed (hard-edged box at dusk), comments, handoff docs/handoffs/T018-mood.md. Codex's T019 review merged (docs/reviews/2026-11-codex-review-T019.md, 15 findings). Combined main with Antigravity's FIX-R1: 101/101 tests, T007/T008/GodTools/Settlement/Effects/Mood acceptances pass.

**2026-11-25 | Google Antigravity | FIX-R1 review fixes for T015–T017 | main | merged (self-reviewed, A009)**

- Fixed all 12 findings from `docs/reviews/2026-11-codex-review-T015-T017.md` on branch `fix/R1-review-T015-T017` (`Simulation/**`, `Tests/**`, `docs/handoffs/FIX-R1.md` only; `ReadSettlements()` signature unchanged, zero `Game/**` changes):
  - **High (#1–#2):** Outbound trade failures return cargo via `ReturnHome`, keep/release `TradersOut` once on arrival or death, and suppress `(seller, buyer)` for `TradeConfig.UnreachableCooldownTicks`; long routes (`TradeTravel`/`ReturnHome`) use bounded deterministic A* (`Navigation.FindPath`) capped at `min(RouteNodeBudget, PathNodeBudgetPerTick)` and counted in `LastPathExpansions`/`remaining`.
  - **Medium (#3–#11):** `ApplyTerrain` rejects edits incompatible with settlement centres/plots; `MaybeBecomeGuard` defers while `CarryAmount > 0` or `ActionKind.Work` is in flight; `CarryCapacity` and `GainXp` (`ScholarBonusPercentPerLevel <= 1000`, `Int128` clamp to `long.MaxValue`) prevent signed overflow; `Load` validates crop timers (`CropGrow`), unsigned collection lengths before narrowing, book keys/session timestamps, carry/trade invariants and reconciles `Members`/`Guards`/`TradersOut`; `T016Tests.Trade` reconciles both towns, payments, and per-actor cargo; `ReadSettlements` caches one O(entities) pass per completed tick; `TradeDeal` caches lookups per seller and `marketRevision` with buyer threshold tracking and load-time verification.
  - **Low (#12):** `Found` skips candidate farm offsets with Manhattan distance `> 3`.
- StateSchema bumped `13 -> 14` (`1 DD6B0AB8F7FD17B3104F74439801DFE39CD90344FF74DB07A0D325FC44AD5A7F`).
- Merged `fix/R1-review-T015-T017` into `main`: `dotnet test Tests/Simulation.Tests -c Release -m:1` → **101/101** groups pass; `Game.csproj` Debug builds cleanly (0 warnings/errors); 1,000-entity 3,000-tick benchmark → `p50 1.926 ms, p99 5.180 ms, 88.1 KB/tick` (worktree run 1: `p99 3.058 ms, 88.0 KB/tick`; baseline `origin/main` in same session: `p99 6.316 ms, 88.0 KB/tick`). Handoff `docs/handoffs/FIX-R1.md`.

**2026-11-25 | Claude Code | T018 playtest checklist, known issues, T020 design | main | docs**

- docs/PLAYTEST.md (owner checklist, Thai, 15–30 min), docs/KNOWN_ISSUES.md (consolidated; new K1: guards never retreat from a dragon), docs/design/T020-possession.md (grants, commands, AI suspension, save/hash, tests, Godot controls, owner questions). PLAYING.md covers T015–T019 behaviour.

**2026-11-25 | Claude Code | T019 visuals | main | merged (self-reviewed, A009)**

- Dragon 48 px sprite (tools/art/make_dragon.py, CC0); pixelfx effects (fireball, blunt-hit, heal-aoe, collect-burst; MIT, commit 5294518) driven by real SpellCast/Attacked/AnimalTamed events in a camera-following FxLayer; inspector mana/trust/tamed; feed lines; God spawn cycle includes the dragon. Merged main: 89/89 tests; T007, T008, GodTools, Settlement and new Effects acceptances pass; frames checked (docs/handoffs/T019-visuals*.png). Handoff docs/handoffs/T019-visuals.md.

**2026-11-25 | Claude Code | Integrated Codex review of T015–T017 | main | merged (doc only)**

- docs/reviews/2026-11-codex-review-T015-T017.md: 12 findings (2 High, 9 Medium, 1 Low). Fixes handed to Antigravity as FIX-R1 (docs/prompts/antigravity-review-fixes.md; Simulation/** + Tests/** only) while Claude Code does T019 visuals in Game/**.

**2026-11-25 | Claude Code | Integrated T018-env (Codex) | main | merged after review**

- Codex's environment art (independent local checkout, could not reach the shared repo) fetched, reviewed (renderer diff limited to environment parts, generator script read) and merged on top of T019. Merged main: 89/89 tests, T007/T008/GodTools/Settlement acceptances pass, in-game frame checked.

**2026-11-24 | Claude Code | T019 combat, magic, dragon, taming (simulation) | main | merged (self-reviewed, A009)**

- Validated attacks with fatigue cost; damage from skill, health, allies and toughness; villagers fight back when cornered or brave with friends. Firebolt/Heal for scholars with mana. Dragon species (armoured, retaliates, feared). Taming by feeding town food: refusal, personal trust, durable AnimalTamed milestone; tamed beasts stay home, are not threats, spare livestock. Schema 13. 89/89 tests, all Godot acceptances pass, 1,000-entity p99 2.6 ms. No Game/** changes (parallel T018-env). Handoff docs/handoffs/T019.md.

**2026-11-24 | Claude Code | T018 character art pass | main | merged (self-reviewed, A009)**

- Project-owned animated 24 px character sheet (8 human + 4 demon variants, sheep, deer, rabbit, wolf; idle/walk/work/attack/read/dead) from tools/art/make_characters.py; renderer glides creatures between cells, mirrors facing, depth-sorts and picks poses from actions. All Godot acceptances pass. Handoff docs/handoffs/T018-art.md.

**2026-11-24 | Claude Code | T017 skills and reading | main | merged (self-reviewed, A009)**

- Six skills with XP only from real activity (harvest, gather, hits, sales, pages); small level effects. Reading at the town centre in sessions; interrupted sessions credit exactly the pages read, finished books never re-award XP. Schema 12. 82/82 tests; all Godot acceptances pass; 1,000-entity p99 3.1 ms. Handoff docs/handoffs/T017.md.

**2026-11-24 | Claude Code | T016 trade and guards + visual polish | main | merged (self-reviewed, A009)**

- Visual polish: pixel-art terrain/sprites from placeholder atlases, readable panels, F3 debug, day/night (docs/handoffs/T018-visuals.md).
- T016: settlement coins, trade trips with conserved goods and coins, guards defending towns (Combat deaths). 78/78 tests; all Godot acceptances pass. Handoff docs/handoffs/T016.md.

**2026-11-24 | Claude Code | T015 settlements | main | merged (self-reviewed, A009)**

- Human/demon settlements with storage, seasonal farm plots and jobs (deliver, harvest, gather, woodcut); identical rules for both peoples; conservation proven over 3,000 ticks; Godot towns display and God founding tool. 74/74 tests; all Godot acceptances pass. Handoff docs/handoffs/T015.md.

**2026-11-24 | Claude Code (owner-requested) | T018 part 1 | main | merged**

- Playable build: God mode spawn tool and terrain brush via validated God commands with feed feedback, F5/F9 in-game save/load (drops old cursors, corrupt saves refused), terrain texture refresh, `Play.cmd`, Windows export preset, docs/PLAYING.md. Godot headless: GodTools, T007, T008 acceptances pass on main; simulation 68/68.
- Standalone export done after owner-approved template download (SHA-512 verified): `build/windows/FantasyWorldSimulator.exe` runs. Remaining: owner 15–30 min playtest.

**2026-11-24 | Claude Code (owner-requested) | T008 + T014 | main | DONE**

- T008 observer UI (pause/speed/step, select, follow, inspector with dead history, event feed, 120-animal starter herd): Godot headless `T008_ACCEPTANCE_PASS`; T007 acceptance still passes. Handoff docs/handoffs/T008.md.
- T014 profiling: benchmark harness and docs/PERFORMANCE.md; fixed stale decisions consuming the budget and a T013 load rejection of carried-over decisions (regression test); allocations −75 %. 68/68 tests. Handoff docs/handoffs/T014.md. Independent review still recommended.

**2026-11-24 | Claude Code (owner-requested integration) | merge T003–T013 + T007 | main | DONE**

- Merged `feat/T012-seasons-climate` (linear stack T003 → T004 → T005 → T006 → T009 → T011 → T010 → T013 → T012) and `feat/T007-godot-bridge` into main with no conflicts. The owner instructed the merge; no independent agent review was done, so a follow-up review is recommended.
- Verified on main: simulation suite 67/67 (exit 0), Game and Sandbox builds, Godot headless acceptance pass. Per-task evidence: docs/handoffs/T003.md … T013.md.
- Codex's earlier T003/T007 claims were taken over (Codex idle since 17:34; its fix branch was empty, its Game draft continued into T007). The `worktrees/T007-godot-bridge` clone and branch `wip/orch-drafts` are superseded.

**2026-11-24 | Claude Code (owner-requested) | Integrate into main | main | merge**

- Fast-forward `main` → `chore/multi-agent-workflow` (includes `prep/N3-presentation-contract-sync`), then merge `feat/T002-simulation-foundation` (T002 + A008) from the `T001-review` clone.
- Conflicts resolved: TASKS.md uses the A008 table (no owner column, no Active Claims table; claims = branch + docs/handoffs) with N3 DONE and T003 REVIEW; PROGRESS.md keeps every handoff entry from both sides. docs/MULTI_AGENT_WORKFLOW.md and scripts/agent-status.ps1 read claims from docs/handoffs instead of the removed table.
- Not pushed. Sandbox `.godot/` build cache was unstaged (ignored by Sandbox/.gitignore), not committed.

**2026-11-24 | Claude Code (owner-requested) | Process A008 | feat/T002-simulation-foundation | role removal**

- ยกเลิกการแบ่งบทบาท AI ตามคำสั่งเจ้าของ: แก้ AGENTS.md, CLAUDE.md, ANTIGRAVITY.md, START_HERE.md, README.md, TASKS.md (ลบคอลัมน์ Default owner), ROADMAP.md, ARCHITECTURE.md §3 heading และเพิ่ม A008 ใน docs/DECISIONS.md รายการประวัติเดิมใน PROGRESS/DECISIONS ไม่แก้
- ตรวจ agent-orchestrator: 4 session ใน `~/.local/share/agent-orchestrator/platform.sqlite3` อยู่ในสถานะ COMPLETED/STOPPED ไม่มี session ที่แจกงานอยู่ ลบ worktree/branch `orch/*` ที่ว่าง (ไม่มีไฟล์แก้และ commit อยู่ใน HEAD แล้ว) 7 ชุด: T002, T003, T004, T005, T006, T009, T010 เก็บ 4 ชุดที่มีงานยังไม่ commit ไว้: `orch/T007-claude-…` (Game/ project), `orch/SUB-T007-N3-…` (PRESENTATION_PLAN.md), `orch/SUB-T013-SCHEMA-…` (SAVE_SCHEMA_DRAFT.md), `orch/SUB-T006-MOCK-…` (MOCK_SCENARIOS.md)
- หมายเหตุ: orchestrator DB บันทึก T003 เป็น DONE แต่ worktree ไม่มีไฟล์เปลี่ยนเลย ถือว่า T003 ยังไม่ได้ทำ

**2026-11-24 | Google Antigravity | Multi-Agent Shared Workflow + Status Board | chore/multi-agent-workflow | REVIEW / READY TO MERGE**

- ออกแบบและติดตั้งระบบทำงานร่วมกันแบบยืดหยุ่น (ไม่แบ่งหน้าที่ตายตัวตามชื่อแอป) ใน [docs/MULTI_AGENT_WORKFLOW.md](docs/MULTI_AGENT_WORKFLOW.md):
  - ใช้ Git Repo เดียว + `git worktree` ใน `.worktrees/<TASK_ID>-<agent>` (`1 Task ID = 1 Branch = 1 Worktree = 1 Active Owner`)
  - เพิ่มตาราง `## Active Claims` บนสุดของ `TASKS.md` + โฟลเดอร์ `docs/handoffs/<TASK_ID>.md` (แยกบันทึกส่งต่อราย Task เพื่อลด Merge Conflict บน `PROGRESS.md`)
  - เพิ่มสคริปต์ read-only [scripts/agent-status.ps1](scripts/agent-status.ps1) สำหรับเช็คใน 1 วินาทีว่าแต่ละแอป/worktree กำลังทำ Task ใด, Branch ใด และมีไฟล์แก้ค้างกี่ไฟล์
- อัปเดต [docs/handoffs/T007-prep.md](docs/handoffs/T007-prep.md) และ `.gitignore` (`/.worktrees/`)
- **Exact next step:** เจ้าของตรวจและ merge `chore/multi-agent-workflow` + ช่วยตรวจรัน `T002` (`dotnet test Tests/Simulation.Tests -c Release -m:1` สำหรับ commit `48bb41f`) แล้วรวมเข้า `main` จากนั้นทุกแอปสามารถหยิบ `T003`, `T007` ฯลฯ ผ่าน `.worktrees/` ได้ทันที

**2026-11-24 | Google Antigravity | Prep + N3 + Prototype Presentation Sandbox | prep/N3-presentation-contract-sync | BLOCKED (T007 waiting on T002/T003)**

- รับ commit `9648887` (`T001 DONE`, `global.json` pinned SDK `10.0.404`) มายัง branch `prep/N3-presentation-contract-sync` โดยไม่แตะต้อง `T001-review/` และ `main`
- **N3 เสร็จสมบูรณ์:** ปรับปรุง [docs/PRESENTATION_PLAN.md](docs/PRESENTATION_PLAN.md) ให้ตรงกับ `A007 revision 2` (แยก `ReadSnapshot()` <= 1/frame ออกจาก `ReadEvents(afterSequence, limit)`, ออกแบบ `EventGapRecovery`, `OutcomeUnknown` receipts, `ReadHistory` catch-up, reset cursors on load)
- **เตรียม Asset ชั่วคราว (`CC0 1.0 / Project-owned`):** 6 placeholder PNG atlases ใน `Assets/Placeholders/` (Terrain, Modular Human/Demon, Animals + True Dragon `64×64` + Buildings, Plants/Flora, UI Icons, Combat/Magic/Weather VFX) + ทะเบียนแหล่งที่มาใน `Assets/CREDITS.md`
- **พื้นที่ทดสอบแยก (`Sandbox/PresentationTest/` — Mock Data เท่านั้น, ไม่เชื่อม `ISimulation`):**
  - เพิ่ม `ChunkedTerrainPreview` (`16×16` chunks = `64` chunks, frustum culling, dirty rebuild `+1`, `CanvasModulate` ฤดูกาล/กลางคืน), Minimap `128×128` คลิกเลื่อนกล้อง + viewport box, Overlays (`Population`/`Threat`), `+1 Step`, `Backlog` badge, `WorldSelectionRing`, 2-frame walk/breath animation และ `Test Gap UI`
  - คอมไพล์ `PresentationTest.csproj` (`net8.0`, `Godot.NET.Sdk/4.7.2`) ด้วย System `dotnet 10.0.404` (`global.json`) `-c Release` ผ่าน `0 Warning(s), 0 Error(s)` และรัน `godot-mono.exe --headless --path Sandbox/PresentationTest -- --run-sandbox-tests` → **`[SANDBOX_TESTS_PASSED]`**
- **งานที่ยัง BLOCKED:** `T007` (Production `Game/` bridge กับ `ISimulation`) ยัง `BLOCKED` จนกว่า `Codex` จะสร้าง `Simulation/Simulation.csproj` (`T002`/`T003`)
- **Exact next step:** รอ `Codex` ดำเนินการ `T002` และ `T003` จากนั้น merge/sync branch แล้วเริ่ม `T007` บน `feat/T007-godot-presentation`

**2026-11-24 | Antigravity (Coordinator) | T002 DONE | feat/T002-simulation-foundation | runtime verification**

- ตรวจรับ T002 ครบตามเกณฑ์ 9 ข้อใน TASKS.md และตรวจสอบ Source Code (`Simulation/Determinism.cs`, `Tests/Simulation.Tests/Program.cs`) ตรงกับ Release build ปัจจุบัน (`Simulation.dll`, `Headless.dll`, `Simulation.Tests.dll`)
- ผลรันจริงบน Windows Host โดยเจ้าของโปรเจกต์: `dotnet run --project ./Tests/Simulation.Tests -c Release --no-build` → Exit Code `0`, ผ่าน `7/7 T002 test groups passed` (`Pure simulation assembly`, `A007 RNG vector`, `Monotonic identity and checked exhaustion`, `Stable canonical hash and process replay`, `Paged events and explicit gap`, `Owner-thread and re-entry guards`, `Snapshot lifetime`)
- สถานะ: เปลี่ยน T002 เป็น `DONE`; งาน `T003` พร้อมเริ่ม และสามารถแตกงานอิสระคู่ขนานสำหรับ `T007` (N3 / UI prototype), `T013` (Save schema draft), และ `T006` (Mock/Benchmark specs) ได้โดยไม่ข้าม Mandatory Dependencies

**2026-11-24 | Codex | T002 | feat/T002-simulation-foundation | runtime verification**

- T001 commit 9648887 ต่อจาก 58c398e ใช้ Scoop Godot เท่านั้น ผู้ใช้ยืนยันใน Terminal ของเครื่องว่า Editor เปิด obj/toolchain-check/Game โดยไม่มี error หลังจาก Codex build C# ผ่าน การเปิด headless editor ใน Codex พบ Assemblies not found ทั้งจาก junction และ path 4.7.2; ตรวจ DLL/ไฟล์ใน Api/Debug และ Tools เทียบกับ Scoop cache 71 รายการตรงกัน
- Simulation/ เก็บ fixed tick, A007 interface, typed IDs, SplitMix64, canonical SHA-256, paged bounded event log, snapshot cache และ owner guard ส่วน Tests/Headless และ Tests/Simulation.Tests เป็น runner และ offline acceptance suite ตาม docs/TESTING.md
- เกณฑ์ 1 ผ่าน: SDK 10.0.404, Godot 4.7.2.stable.mono.official.ed1daf0bf เกณฑ์ 2 ผ่าน: dotnet build Simulation/Simulation.csproj -c Release และ dotnet build Tests/Simulation.Tests -c Release --no-restore -m:1 ผ่านทั้ง 3 โปรเจกต์ 0 warnings / 0 errors ตรวจ dotnet list package --include-transitive ไม่มี package และ PEReader ของ Release Simulation.dll พบเฉพาะ System.* ไม่มี GodotSharp
- รัน dotnet test Tests/Simulation.Tests -c Release --no-restore -m:1 จริงใน Codex: test runner เปิดได้, 0/7 กลุ่มผ่าน, 7/7 ล้มเหลวจาก Windows Application Control 0x800711C7 เมื่อโหลด Simulation.dll (MSB3073 exit 1) ยังยืนยันผล behavioral tests จากรอบนี้ไม่ได้ แยกจากผล build และการตรวจ metadata ข้างต้น
- ค่าอ้างอิงสำหรับข้อ 7 จาก Python struct.pack little-endian + SHA-256: seed=42, WorldId=1, streams=1,2,3, tick=1 ได้ 480C1B5668F5FF4B9A67A359E6AD9235F00C688E7CBC86E16A7FC94C09805D4B ไม่ใช้ผล Python แทน replay ของ C#
- ขั้นยืนยันใน Terminal ปกติ: dotnet test Tests/Simulation.Tests -c Release -m:1 ต้องเห็นผลจริงทุกกลุ่มก่อนส่ง Claude ตรวจเฉพาะ diff T002 T003 ยัง TODO ไม่มีการ push หรือ merge

**2026-11-24 | Codex | T001 DONE | feat/T001-simulation-contract | base 58c398e**

ตรวจ dotnet --list-sdks ได้ 10.0.404 (Windows x64), godot-mono --headless --version ได้ 4.7.2.stable.mono.official.ed1daf0bf ใช้ global.json pin SDK และใช้ Godot .NET SDK 4.7.2 ฝั่ง Game ตัวสร้างโปรเจกต์จริง GodotTools.ProjectEditor.ProjectGenerator.GenAndSaveGameProject ให้ desktop TargetFramework=net8.0 (android override net9.0) ไม่มีการติดตั้งเพิ่มหรือเปลี่ยน system PATH

ใน obj/toolchain-check ทดสอบ dotnet build Simulation/Simulation.csproj -c Release และ dotnet build Game/Game.csproj -c Debug ด้วย local NuGet cache, Game ใช้ ProjectReference ไปยัง Simulation ผ่านทั้งคู่ 0 warnings / 0 errors ตรวจ AssemblyRef ของ Simulation.dll ด้วย PEReader พบ System.Runtime เท่านั้น เป็น project ชั่วคราวสำหรับ gate ไม่ใช่ source ของ T002 การลองรันฉากเสริมก่อนหน้านี้ใน sandbox ล้มเหลวด้วย Assemblies not found จึงยังไม่อ้างผล Godot runtime integration

**2026-11-24 | Claude Code | T001 environment install | feat/T001-simulation-contract**

- ติดตั้งตามคำขอเจ้าของ ผ่าน winget จากแหล่งทางการ (winget ตรวจ installer hash ผ่านทั้งคู่):
  - `.NET SDK 10.0.404` (Microsoft.DotNet.SDK.10) → `dotnet --list-sdks` = `10.0.404 [C:\Program Files\dotnet\sdk]`
  - `Godot 4.7.2 .NET` — ใช้ชุดที่ติดตั้งผ่าน Scoop (`godot-mono`) ที่ `%USERPROFILE%\scoop\apps\godot-mono\current\` (shim `godot-mono` อยู่ใน PATH); `godot-mono.console.exe --version --headless` = `4.7.2.stable.mono.official.ed1daf0bf`; ทดสอบ headless `--editor --verbose` พบ `.NET: hostfxr initialized`, `GodotPlugins initialized`, `Found .NET Sdk version 10.0.404` (ยังไม่ได้เปิดหน้าต่าง editor จริง) ชุดที่เคยแตกจาก `winget download` ถูกลบแล้วตามคำขอเจ้าของ
- หมายเหตุ: รุ่นนี้ต่างจากที่ Codex เสนอ (Godot 4.5.1) เพราะ winget มี 4.7.2 เป็น stable ล่าสุด ให้ยืนยัน TargetFramework จาก project ที่ Godot 4.7.2 สร้างจริงก่อน pin
- สิ่งที่ยังไม่ทำ: ยังไม่มี .csproj/project.godot จึงยังไม่มี build/test ใด ๆ (NOT RUN) เกณฑ์ "actual build commands" ของ T001 ยังไม่ครบ เจ้าของตัดสินว่าจะปิด T001 หรือย้ายการยืนยัน build ไปเป็นข้อ 1–3 ของ T002

**2026-11-24 | Claude Code | T001 review close-out | feat/T001-simulation-contract | BLOCKED (environment)**

- เจ้าของรับรอง A007 revision 2 เป็น Accepted (docs/DECISIONS.md) T001 คงเป็น BLOCKED (environment) จนกว่าจะติดตั้ง .NET SDK + Godot .NET และผ่านเกณฑ์ T001
- บันทึก N1, N4 → T003; N2 → T013; N3 → Antigravity ก่อน T007; acceptance tests 9 ข้อ → T002 ใน TASKS.md
- N5: ลบบันทึกเก่าท้าย PROGRESS.md ที่ระบุ T001 = REVIEW (ข้อมูลเดียวกันอยู่ใน handoff ของ Codex แล้ว) และใช้สถานะ BLOCKED (environment) ตรงกันใน TASKS/PROGRESS
- Implementation และ automated tests: NOT RUN ทั้งหมด ไม่มี source code ใน checkout
- ขั้นถัดไป: เจ้าของติดตั้งเครื่องมือแล้วรัน `dotnet --list-sdks` → ปิด T001 → มอบ T002 ให้ Codex

**2026-11-24 | Claude Code | T001 Re-Review (A007 rev 2) | feat/T001-simulation-contract @ 233a9dd (uncommitted)**

ผลแยกเป็นสามส่วน:
1. **Architecture (เอกสาร): ARCHITECTURE APPROVED** — H1–H4, M1–M5, L1–L2 แก้ครบในระดับสัญญา เงื่อนไข N1–N2 ด้านล่างไม่บล็อก T002 แต่ต้องปิดใน task ที่ระบุ
2. **Implementation: NOT RUN** — ไม่มี source/.csproj/project.godot ไม่มี acceptance test ใดผ่าน
3. **Environment: ENVIRONMENT BLOCKED** — รัน `dotnet --list-sdks` ซ้ำ ผลว่าง, ไม่มี `C:\Program Files\dotnet\sdk`, ไม่พบ Godot .NET

หลักฐานที่ตรวจจริงรอบนี้: `grep "^## "` ARCHITECTURE.md ได้ §1–10 ไม่ซ้ำ (H1); อ่าน §3, §4 Deterministic work, §8, §9 และ TESTING.md T001 Revision; คำนวณ RNG test vector ใหม่ด้วย Python อิสระจากสเปกใน ARCHITECTURE.md:78 ได้ init `a95b939b9ebb349a`, draw `5fb88fd6df7259e5`, `b8b82154685001e7` ตรงกับ TESTING.md (สูตร SplitMix64 ตรงมาตรฐาน); parent repo `git check-ignore -v T001-review` → `.gitignore:1` และ `git ls-files --stage -- T001-review` ว่าง (L2)

| ข้อ | ผล | หมายเหตุ |
|---|---|---|
| H1 | ผ่าน | ไม่มีหัวข้อซ้ำ; pause/speed/track อยู่ใน host (§3:47) |
| H2 | ผ่าน | event log แยก, EventSequence ต่อเนื่อง, cursor exclusive, Gap ระบุช่วงชัด, ไม่มี callback (§3:55-59) |
| H3 | ผ่าน | re-entry throw ก่อน mutation, TargetTick = LastCompletedTick+1, reject ไม่ใช้ sequence, ลำดับ apply ตาม sequence ก่อน systems; คิว/ตัวนับอยู่ใน save (§3:47-51, §9:105) |
| H4 | ผ่าน | ID 64-bit ไม่ reuse แม้หลัง load, Dead ใน D และหายจาก D+1, death record durable (§3:63) |
| M1 | ผ่าน (สัญญา) | on-demand, chunk < 85,000 B, host ถือ 2 ภาพ; ตัวเลข allocations ยังไม่วัด |
| M2 | ผ่าน | budget นับเป็นจำนวน, เรียงด้วย key คงที่, เวลา host ไม่มีผล (§4:76) |
| M3 | ผ่าน | SHA-256 + SplitMix64 + StateHash canonical encoding, fixed-point (§4:78-80) |
| M4 | ผ่าน | thread-affine ไม่ผูก main thread, ทางไป sim thread ผ่าน inbox + immutable publish (§8:96) |
| M5 | ผ่าน | 64/32 ต่อ entity + tie-break คงที่ (§9:114) |
| L1 | ผ่าน | 1 instance = 1 WorldId, IssuerId/Mode/grants |
| L2 | ผ่าน | ยืนยันด้วยคำสั่งด้านบน |

ข้อสังเกตใหม่ (ไม่บล็อก T002):
- **N1 Medium · ARCHITECTURE.md:51,55 → T003** ผล Applied/Rejected ถูก emit เป็นอันดับแรกของ tick ถ้า tick เดียวผลิต event > 4096 (เช่น Burst scenario ใน TESTING.md) ผลคำสั่งของ tick นั้นจะถูก evict ก่อนผู้อ่านมีโอกาสอ่าน แม้ host อ่านทุก tick receipt จะกลายเป็น unknown แก้ทางใดทางหนึ่ง: (ก) จำกัด/รวม event ต่อ tick ให้ ≤ capacity และ validate config ว่า capacity ≥ เพดานต่อ tick หรือ (ข) เก็บผลคำสั่งล่าสุดแบบมีเพดานแยกให้ค้นด้วย CommandSequence ทดสอบ: tick ที่ผลิต 5,000 events พร้อมคำสั่ง 1 รายการ อ่านทุก tick แล้วต้องได้ผลคำสั่งเสมอ
- **N2 Medium · ARCHITECTURE.md:108,116 → T013** archive ของ history ที่อยู่นอก checkpoint อาจไม่ตรง timeline เมื่อโหลด save เก่า (ได้ milestone ของอนาคตที่ยังไม่เกิด) และการเขียน archive ระหว่าง Step ทำให้มี file I/O ใน owner thread แก้: ผูก archive กับ save slot/timeline, ตอน load ตัด/ละเว้น record ที่ EventSequence ≥ NextEventSequence ของ checkpoint, เขียน archive เฉพาะที่ save boundary; สำหรับ MVP ยอมเก็บ death summary ทั้งหมดใน checkpoint ได้ ทดสอบ: save A → ฆ่า X → save B → load A → ReadHistory/ReadEntityDetails ต้องไม่เห็นการตายของ X
- **N3 Low · F:/Code/game-dev/docs/PRESENTATION_PLAN.md:73,85 → ก่อน T007** แผน Godot ยังอ่าน WorldEvent จาก `ReadSnapshot()` หลังทุก Step ซึ่งขัดสัญญาใหม่ Antigravity ต้องเปลี่ยนเป็น drain `ReadEvents(cursor, limit)` ต่อ frame + จัดการ Gap และ snapshot ≤ 1 ครั้ง/frame (ส่วน SnapshotReadCache 2 ภาพ, MaxTicksPerFrame, backlog indicator สอดคล้องแล้ว)
- **N4 Low · ARCHITECTURE.md:49 → T003** "trusted session grants" ยังไม่ระบุแหล่งที่มา (ไม่มี API) แนะนำ MVP ให้ส่ง grants ผ่าน construction options ของ simulation และบันทึกใน save
- **N5 Nit** TASKS.md ใช้สถานะ "READY FOR RE-REVIEW" ซึ่งไม่อยู่ในรายการสถานะของ AGENTS.md; PROGRESS.md บรรทัดท้ายไฟล์ (ใต้ Performance baseline) เป็นบันทึกเก่าที่ยังบอก T001 = REVIEW ควรย้ายหรือลบโดยเจ้าของเอกสาร

**Acceptance tests ที่ T002 ต้องผ่าน (ยังไม่ผ่าน — NOT RUN ทั้งหมด):**
1. `dotnet --list-sdks` และ Godot .NET `--version` ได้รุ่นจริง บันทึกลง PROGRESS.md
2. `dotnet build Simulation/Simulation.csproj -c Release` ผ่าน แยกจาก Game; ตรวจ reference (รวม transitive) และ DLL metadata ไม่มี GodotSharp
3. `dotnet test Tests/Simulation.Tests -c Release` ผ่าน
4. RNG C# ให้ค่าตรง test vector: seed=42, tag=2, scope=17 → `a95b939b9ebb349a`, `5fb88fd6df7259e5`, `b8b82154685001e7`
5. EntityId: เริ่มที่ 1, เพิ่มขึ้นตลอด, ไม่ reuse หลังตาย; ตัวนับ fail ชัดเจนก่อน overflow
6. Headless runner seed เดียวกันใน 2 process แยก ได้ StateHash ตรงกันทุก tick (รวมกรณี host sleep และสลับลำดับ insert/remove ใน hash collection)
7. StateHash ไม่ใช้ reflection/GetHashCode/ลำดับ Dictionary; ใช้ encoding ตาม §4:80
8. Fixture event log ตามแถว H2 ใน TESTING.md (อ่าน 1–50 ทีละ 7; capacity=4 ได้ Gap [1,46])
9. API ถูกเรียกจาก thread อื่นหรือซ้อนใน Step ต้อง throw InvalidOperationException ก่อนแก้ state

ขั้นถัดไป: (1) เจ้าของติดตั้ง .NET SDK + Godot .NET แล้วบันทึกรุ่น → ปิด T001 (2) เจ้าของรับรอง A007 เป็น Accepted (3) มอบ T002 ให้ Codex พร้อมรายการ acceptance ข้างบน (4) Antigravity แก้ PRESENTATION_PLAN.md ตาม N3 ก่อนเริ่ม T007

**2026-11-24 | Codex | T001 Revision | feat/T001-simulation-contract @ 233a9dd (uncommitted)**

| ข้อ | ข้อตกลงที่แก้ | หลักฐาน | สถานะ |
|---|---|---|---|
| H1 | รวม §1–3 ที่ซ้ำ กำหนด pause/speed/track ใน host | ARCHITECTURE.md §1–3 | ตรวจหัวข้อและ interface |
| H2 | event cursor แยกจากภาพ มีช่วง Gap และวิธีกู้หลัง overflow | §3 Events and recovery | ตรวจสัญญา; runtime รอ |
| H3 | ห้าม re-entry ระบุ TargetTick, queue, sequence และ checkpoint ที่มี pending commands | §3 Commands, §9 Save/load | ตรวจสัญญา; runtime รอ |
| H4 | ID 64-bit เพิ่มตลอด เก็บ Death และ history แม้ข้ามเฟรม | §3 Identity, §9 History | ตรวจสัญญา; runtime รอ |
| M1 | snapshot เมื่อขอ, chunk <85,000 bytes, host เก็บ 2 ภาพ | §3 Identity | รอวัด allocations/GC |
| M2 | นับงานและ expansions ต่อ tick เลื่อน backlog ตาม stable order | §4 Deterministic work | รอ replay host ที่ช้า |
| M3 | SHA-256, SplitMix64 และ encoding ที่กำหนดแน่นอน | §4 Deterministic work, docs/TESTING.md | ตรวจตัวอย่าง RNG สอง Python processes; C# hash รอ |
| M4 | owner thread แยกได้ภายหลังด้วย inbox และ immutable publications | §8 Multithreading | รอ profile และ threaded parity |
| M5 | memory 64/relationships 32 ต่อ entity; durable milestones และ cache 256 | §9 History, TASKS.md T010 | รอ eviction/archive test |
| L1 | หนึ่งโลกต่อ instance ตรวจ WorldId, IssuerId, Mode และ grants | §3 Commands | ตรวจสัญญา; authorization test รอ |
| L2 | ตรวจ git dirs/worktree และใช้ ignore เฉพาะ path ของ checkout ซ้อน | parent .gitignore บรรทัด 1 | git check-ignore และ ls-files ตรวจจริง |

**Environment Blocker.** Windows x64; git --version = 2.56.0.windows.4; dotnet --info พบ host 10.0.10 และ runtimes 8.0.28/10.0.10; dotnet --list-sdks ว่าง PATH มี C:\Program Files\dotnet\ และเรียก dotnet.exe ได้ Get-Command Godot* ไม่พบ application ค้น executable ใน Downloads, Desktop, Local Programs, WinGet Packages และ Steam common ที่ตรวจได้แล้วไม่พบ Godot .NET ตัว build/test ยังเริ่มไม่ได้ ไม่มี C# source, .csproj, .sln/.slnx หรือ project.godot ใน checkout นี้

**ขั้นตอนติดตั้งสำหรับ Windows x64** (ยังไม่ได้ติดตั้ง) เลือก SDK 10 x64 ของ Microsoft และ Godot 4.5.1 stable รุ่น .NET Windows x86_64 เป็นคู่สำหรับทดลองบน desktop ตามข้อกำหนด Godot 4.5 ที่ใช้ SDK 8 ขึ้นไป แตก ZIP ของ editor ทั้งชุดไว้ด้วยกัน เปิด PowerShell ใหม่ รัน dotnet --list-sdks และเรียกไฟล์ *mono*console*.exe ด้วย full path ตามด้วย --version จึงไม่ต้องแก้ system PATH เมื่อมี project ให้ตรวจ TargetFramework ที่ Godot สร้าง, build Simulation แยกและ Game ตามลำดับ แล้วบันทึกรุ่นจริงก่อน pin ชุดเครื่องมือ แหล่งทางการ [SDK](https://dotnet.microsoft.com/en-us/download/dotnet/10.0), [Godot .NET](https://godotengine.org/download/archive/4.5.1-stable/), [C# prerequisites](https://docs.godotengine.org/en/4.5/tutorials/scripting/c_sharp/c_sharp_basics.html)

**Checkout/Antigravity.** git worktree list --porcelain ของ parent และ child แสดงคนละ Git repository ที่ base เดียวกัน ไม่ใช่ linked worktree Parent มี Assets/ และ docs/PRESENTATION_PLAN.md ของ Antigravity จึงคงทั้งสอง checkout ไว้ เพิ่มเฉพาะ /T001-review/ ใน parent .gitignore; git check-ignore -v ยืนยัน rule และ git ls-files --stage -- T001-review ไม่พบ gitlink สำหรับ T007 ให้ใช้ ReadEvents + cursor ตาม §3 แทนข้อความเดิมของ PRESENTATION_PLAN.md บรรทัด 73 และ 171 ที่อ่าน event จาก snapshot ทุก Step ส่วน previous/current snapshot และ ReadEntityDetails ยังใช้ได้

**ผลตรวจเอกสารรอบนี้.** PowerShell ตรวจหัวข้อหลัก 1–10, interface เดียว, ฟิลด์สัญญาและ save, ตารางครบ 11 ข้อ, ประวัติ Claude และ task board (1 READY FOR RE-REVIEW, 19 TODO) ผ่านทั้งหมด git diff --check ผ่าน การเรียก dotnet build -c Release และ dotnet test -c Release หยุดที่ SDK resolution ทั้งคู่ จึงไม่มีผล compile หรือ test ของโปรเจกต์ ค่าตัวอย่าง RNG ที่คำนวณด้วย Python สอง process ตรงกันตาม docs/TESTING.md

**ส่งตรวจ.** ใน T001-review รัน git diff -- ARCHITECTURE.md docs/DECISIONS.md docs/TESTING.md TASKS.md PROGRESS.md แล้วตรวจ A007 revision 2 กับตารางด้านบนและ acceptance cases ทุกแถว ผล runtime/benchmark ทั้งหมดยัง NOT RUN รอ Claude ลงความเห็นก่อนพิจารณา T002

**2026-11-24 | Codex | T001 | feat/T001-simulation-contract | base 233a9dd | REVIEW**

- checkout สำหรับตรวจคือ F:/Code/game-dev/T001-review มี Git history และ remote จาก checkout เดิม การสร้าง branch ใน checkout หลักติดสิทธิ์เขียน .git/refs ไม่มีการ commit หรือ push
- ก่อนเริ่ม git ls-files พบ README.md กับ FantasyWorldSimulator_AI_Kit.zip เท่านั้น นำเอกสารชุดกลาง 12 ไฟล์จาก ZIP ไปวางที่ root ตาม README ของชุดเอกสาร เก็บชื่อ repository เดิมไว้ใน README เอกสารที่ปรับสำหรับ T001 คือ README.md, ARCHITECTURE.md §3, docs/DECISIONS.md A007, TASKS.md และ PROGRESS.md
- Windows NT 10.0.26300.0 x64, git --version = 2.56.0.windows.4, dotnet --info = host 10.0.10 (win-x64), Microsoft.NETCore.App และ WindowsDesktop.App 8.0.28 และ 10.0.10 คำสั่ง dotnet --list-sdks ไม่มีผลลัพธ์
- Get-Command godot,godot4,godot-mono ไม่พบคำสั่งใน PATH และค้น *Godot*.exe ใน Downloads, Desktop และ WinGet Packages ไม่พบ executable ที่ยืนยันรุ่นได้ จึงยังระบุรุ่น Godot .NET ไม่ได้
- รัน dotnet build -c Release และ dotnet test -c Release แล้ว CLI แจ้ง No .NET SDKs were found ทั้งคู่ ตัว build และ test ไม่ได้เริ่ม ไม่มี .csproj, .sln หรือ project.godot ให้ทดสอบ headless, Godot integration และ benchmark จึงเป็น NOT RUN
- สัญญา §3 ใช้เฉพาะชนิดข้อมูล C# ของ Simulation ตรวจได้ที่ระดับเอกสาร ยังพิสูจน์ dependency จาก assembly จริงไม่ได้ เมื่อมี SDK และ project ตามงานที่ได้รับอนุมัติ ให้ตรวจ dotnet build Simulation/Simulation.csproj -c Release และ dotnet test Tests/Simulation.Tests/Simulation.Tests.csproj -c Release แยกจาก Game จากนั้นตรวจ Godot .NET ด้วย executable จริง --version และ build Game/Game.csproj ด้วย SDK ที่เข้ากัน
- ขั้นถัดไปสำหรับ Claude Code ใน checkout นี้ ให้รัน git status -sb และ git diff -- ARCHITECTURE.md docs/DECISIONS.md TASKS.md PROGRESS.md เทียบกับเอกสารตั้งต้นผ่าน tar -xOf FantasyWorldSimulator_AI_Kit.zip ARCHITECTURE.md ตรวจการลบ/ตายของ entity จากภาพถัดไป การปฏิเสธคำสั่งระหว่าง tick เดียวกัน และการรับผลทุก tick เมื่อ render ช้า บันทึกผลพร้อม severity, file/line, แนวแก้และวิธีทดสอบในไฟล์นี้
- สถานะเครื่องมือและการตรวจสัญญาเป็นคนละประเด็น การ review เอกสารทำได้ทันที การยืนยัน build ต้องมี SDK และ Godot .NET ก่อนเริ่ม T002 ต้องมีผล review และคำอนุมัติของเจ้าของ

**2026-11-24 | Claude Code | T001 review (A007) | feat/T001-simulation-contract | uncommitted | CHANGES REQUESTED**

- ขอบเขต: ตรวจเอกสารเท่านั้น (ยังไม่มี code) เทียบ ARCHITECTURE.md กับต้นฉบับใน ZIP ด้วย `unzip -p FantasyWorldSimulator_AI_Kit.zip ARCHITECTURE.md | diff - ARCHITECTURE.md` ยืนยัน `dotnet --list-sdks` ไม่มีผลลัพธ์ซ้ำ ไม่ได้แก้ ARCHITECTURE.md / code
- ข้อสรุป: แนวทางหลัก (pure C# sim, fixed tick, owner thread เดียว, immutable snapshot, command queue + Sequence, camera-independent LOD) เหมาะกับ MVP 100–1,000 entities แต่ยังอนุมัติ contract ไม่ได้จนกว่าจะแก้ข้อ H1–H4 และ T001 acceptance (build จริง) ยัง BLOCKED จากไม่มี .NET SDK / Godot .NET
- H1 High · ARCHITECTURE.md:55-88 — การแทรก §3 ใหม่ทำให้ §1 ท้ายส่วน, §2 และ §3 เก่าซ้ำ (บรรทัด 55 ขึ้นต้นด้วย "4 .NET" ที่ถูกตัด) §3 เก่ายังบอก `SetSimulationSpeed`/`SetPaused` เป็น GameCommand ขัดกับ §3 ใหม่ที่ให้ host คุม pause/speed แก้: ลบบรรทัด 55-88 แล้วย้ายรายการ commands/DTO ที่ยังต้องใช้ (SpawnEntity, SetTrackedEntity เป็น UI-only, Possess/Move/Interact) เข้า §3 ใหม่ ทดสอบ: `grep -n "^## " ARCHITECTURE.md` ต้องมีหัวข้อ 1–10 ไม่ซ้ำ
- H2 High · ARCHITECTURE.md:47,49 (event delivery) — ให้ events ติดมากับ snapshot และบังคับผู้เรียกอ่านหลังทุก Step ทำให้ต้องสร้าง snapshot ทุก tick (ขัดกับเป้าลดการคัดลอก) และถ้า host ลืมอ่าน ผล Applied/Rejected หายเงียบ แก้: แยก event log ที่มี `EventSequence` แบบ global เพิ่มขึ้นตลอด + `ReadEvents(long afterSequence)` (หรือ `Step()` คืน `StepResult`) มีเพดานและรายงาน overflow/gap ชัดเจน snapshot สร้างเมื่อขอ (≤1 ครั้งต่อ frame) ทดสอบ: Step 50 tick แล้วอ่านครั้งเดียวต้องได้ events ครบเรียงตาม (Tick, order); log เต็มต้องแจ้ง gap ไม่หายเงียบ
- H3 High · ARCHITECTURE.md:45 (SubmitCommand) — "ระหว่าง tick" กำกวม ต้องระบุว่าเรียกได้เฉพาะระหว่าง Step (ห้าม re-entrant จาก Step/event handler) และนิยาม TargetTick = LastCompletedTick + 1 คิวคำสั่ง, next Sequence, next EntityId, next EventSequence ต้องอยู่ใน save (§9 ยังไม่ระบุ) ทดสอบ: submit 2 คำสั่งแย่ง stock เดียวกันใน tick เดียวกัน → อันแรก Applied อันที่สอง Rejected ทุกครั้ง; save ระหว่างมีคำสั่งค้าง → load → ผลเหมือนรันต่อเนื่อง; เรียก SubmitCommand ระหว่าง Step → throw/Rejected
- H4 High · ARCHITECTURE.md:25,48 (identity/death) — ยังไม่กำหนดว่า EntityId ห้าม reuse และ entity ที่ตายหายจาก snapshot เมื่อใด แก้: EntityId สาธารณะเป็นค่า 64-bit เพิ่มขึ้นตลอด ไม่ reuse (ภายในใช้ dense index/slot map ได้) tick ที่ตาย snapshot แสดง LifeState=Dead + Death event แล้ว tick ถัดไปลบออก ReadEntityDetails ของผู้ตายอ่านจาก history store ที่มีเพดาน ต้องตัดสินก่อน T002/T013 เพราะเปลี่ยนภายหลังทำให้ save พัง ทดสอบ: ฆ่า entity แล้ว spawn ใหม่ ID ไม่ซ้ำ; UI ที่เลือกผู้ตายยังอ่านประวัติได้; dead entity ไม่มี action ใน tick ถัดไป
- M1 Medium · ARCHITECTURE.md:47 (snapshot memory) — structural sharing ต่อ chunk ไม่ช่วยเมื่อ entity ส่วนใหญ่ขยับทุก tick (แทบทุก chunk dirty) 10k entities × ~32 B ≈ 320 KB ต่อ snapshot (ประมาณการ ไม่ได้วัด) ถ้าสร้างทุก tick ที่ 10 tps × 10× จะ allocate ~32 MB/s แก้: snapshot แบบ on-demand, struct arrays, chunk < 85 KB (เลี่ยง LOH), เก็บ snapshot ล่าสุด 2 ภาพสำหรับ interpolation ทดสอบ: benchmark allocations/GC ต่อ tick ที่ 1k/10k
- M2 Medium · ARCHITECTURE.md:92,102 + :51 — budget ต่อ tick (decision stagger, path queue) ต้องนับเป็นจำนวนงาน ไม่ใช่มิลลิวินาที มิฉะนั้นผลขึ้นกับความเร็วเครื่อง (ขัด determinism และ camera invariant) และ "ทุก tick ต้องประมวลผลครบ" ควรหมายถึงงานที่ถูก schedule ใน tick นั้นครบ ไม่ใช่ทุก NPC ตัดสินใจทุก tick ทดสอบ: รันเดิมบนเครื่องจำลองช้า (sleep ใน host) ต้องได้ state hash เท่ากัน
- M3 Medium · ARCHITECTURE.md:95 — RNG stream key ห้ามใช้ `string.GetHashCode()` (.NET สุ่มต่อ process) ใช้ stable hash เอง; ห้ามให้ผลเกมขึ้นกับลำดับวน `Dictionary/HashSet` หลังลบ/เพิ่ม ทดสอบ: รัน seed เดียวกันใน 2 process แยก เทียบ state hash
- M4 Medium · ARCHITECTURE.md:51,108 (threading path) — Step บน Godot main thread จะกิน frame budget เมื่อ entity ถึงหลักพัน เตรียมไว้ตอนนี้โดยไม่เปลี่ยน ISimulation: host ภายหลังรัน Step บน sim thread, ส่งคำสั่งผ่าน thread-safe inbox ของ host, publish snapshot ด้วยการสลับ reference (immutable) ไม่ต้องทำใน MVP แต่ห้าม contract ผูกกับ main thread
- M5 Medium · ARCHITECTURE.md:27,112 — relationships/memory ต้องมีเพดานต่อ entity ที่เป็นตัวเลข (เช่น top-K ตาม importance) ไม่งั้นโตแบบ O(n²) เมื่อประชากรมาก ระบุใน T010
- L1 Low — `ReadEntityDetails(worldId, …)` กับ 1 instance ต่อโลกซ้ำซ้อน ระบุว่า MVP 1 ISimulation = 1 WorldId และ reject WorldId อื่น; GameCommand ควรมี Issuer/Mode เพื่อตรวจสิทธิ์ God/Possession
- L2 Low — checkout F:/Code/game-dev/T001-review เป็น nested repo ที่ untracked ใน checkout หลัก ระวัง `git add .` ใน checkout หลักจะเพิ่มเป็น embedded repo ควรย้ายเป็น `git worktree` หรือ add ใน .git/info/exclude
- ต้องทดสอบก่อนอนุมัติ Architecture (หลังติดตั้ง SDK): `dotnet --list-sdks` และ Godot .NET `--version` จริง; build Simulation.csproj แยกและยืนยันไม่มี Godot reference; contract tests ตาม H2–H4; determinism 2-process hash; snapshot เก่ายังอ่านได้หลัง 100 tick
- ขั้นถัดไป: เจ้าของตัดสิน H1–H4 → Codex แก้ ARCHITECTURE.md §3/§9 และ A007 → Claude ตรวจรอบสอง (diff เฉพาะ §3/§9) → เจ้าของติดตั้ง .NET SDK + Godot .NET เพื่อปิด T001 acceptance

Known bugs
None reported because implementation has not started; this does not mean the game is bug-free. Record repro steps, expected/actual, severity, task/commit, and verification here or split BUGS.md when needed.

## Performance baseline
Not measured. Record device CPU, RAM, engine/SDK, build type, seed, entity count, simulation speed, tick percentiles, FPS/frame time, allocations, memory and path queue. Keep comparable scenarios. Never fill with invented numbers.
## T018-env | Codex | Environment art verified locally; integration pending
Base 69e3a51. Pillow generator, two CC0 atlases and renderer integration. Debug build clean,
four Godot acceptance markers and 82/82 simulation groups passed. See docs/handoffs/T018-env.md.
