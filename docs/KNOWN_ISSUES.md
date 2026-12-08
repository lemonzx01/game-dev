# Known issues (2026-11-25)

Consolidated from handoff "Open" sections, independent reviews and observed play. Update this list when fixing or finding issues;
link the fix branch. Severity: **H** = wrong outcome or blocks play, **M** = noticeable or risky, **L** = cosmetic or future work.

## Being fixed now
| ID | Sev | Issue | Owner / where |
|---|---|---|---|
| T019 #13 | M | Durable milestone archive cap (ARCHITECTURE §9) still open; design proposal in `docs/handoffs/FIX-R2.md`. | unassigned |

Done: FIX-R1 (12/12), FIX-R2 (14 of 15; #13 open), FIX-R2-visuals, R1, R2, FIX-R3.

## Gameplay / simulation
| ID | Sev | Issue | Notes |
|---|---|---|---|
| K10 | M | IMPROVED by RB + RP + RD: townsfolk thirst deaths fixed (0 in 20 runs). 10 seeds x 30 days: starvation avg 17.0% (7/10 under 25%); 60 days: wolves and all species alive 10/10, starvation <25% on 9/10. Still: winter herbivore die-offs where wolves are few, predator-prey swings on a small map, 0 trades (R5 added spoilage and prices; trade is still rare, 0–5 sales in 60 days). Was: rabbits 282 of 348 creatures, deer down to 2, starvation 58% of deaths, 0 trades. | `docs/reports/example-world-1-30d.md`. Needs a balance task (reproduction vs food regrowth vs predation) measured with WorldReport over several seeds. |
| K11 | L | FIXED by FIX-R3 except #4 (dense-crowd noise budget, partly) and #15 (animals sleep in place). Was: R1 review: 17 findings (3 High: sleep→rest healing differs live vs loaded; noise lost when the event log is full; arriving home at dawn sleeps a whole day). | `docs/reviews/2026-11-codex-review-R1.md`; fix as FIX-R3 after R2 merges (same files). |
| K1 | — | FIXED by R2 (2026-11-25): guards retreat and raise the alarm when outmatched. Previously: guards never retreat. Against a dragon, each new guard volunteers and fights to the death one after another; a town can lose most adults. | Observed in the T019 visual run (Ashford 10 → 7 people in ~20 s). Needs a "too strong" check (compare power and health) and retreat or group defence. |
| K2 | — | FIXED by K2: a very brave person (950/970 of 1000) stays with the animal they court. Wolf taming had been rare (56 in 100 worlds), not impossible. | K2. |
| K3 | L | Early games have almost no mages: magic needs one finished book (300 pages of idle reading). | By design for now; tune after playtest. |
| K4 | L | No weapons or armour items; guards' damage stands in for being armed. Dragons have no flight or breath attack. | GDD equipment and dragon abilities are future work. |
| K5 | L | Population balance is untuned (per-species vitals rates exist since R1). | See K10 / task RB. |
| K6 | L | Temperature does not affect animals or water; seasons change in steps. | T012 open item. |
| K7 | L | One generic book per town; there is no teaching, and no book topics. | T017 open item. |
| K8 | — | FIXED by R5: prices follow each town's stock. A town still buys only when under its target. | R5. |
| K9 | L | Old saves are rejected after every schema bump (currently 29); there is no migration code. | T013 open item; fine before the first release. |
| K12 | L | Fixed by FIX-R4 within the 2,000-node long search: a member far from home now walks there to sleep. A very winding way can still fail. | FIX-R4. |
| K13 | L | A town with no reachable timber cannot build, so it has no births. | R3; R5 migration does not respond to a lack of timber. |
| K14 | L | Mostly fixed by R7: parents take food to hungry children. A child with no house still feeds itself, and a parent on guard duty runs no errand. | R7. |
| K15 | L | House-site and refuge searches are outside the per-tick path budget; only opening-sized towns are timed. | docs/reports/R3-houses.md |
| K16 | L | Partly fixed (FIX-R4): the badly hurt go indoors. Others stay out in the cold, mostly idle or wandering, and guards on watch. Measured 2026-12-08 over 20 worlds x 60 days: cold takes health but never pushed any townsperson from above half health to below it, so no change was made. | R4, FIX-R4. |
| K17 | L | Fixed by FIX-R4: a predator that is not hunting people no longer pins a villager away from home. | FIX-R4. |
| K18 | — | FIXED by FIX-K18: a defender walks round, and leaves a foe it cannot reach. | FIX-K18. |
| K19 | L | Only the nearest feared creature is considered, so a harmless predator can hide a farther dangerous one. | FIX-R4 review. |
| K20 | — | FIXED by R7: harvest stops at 10 food per member (at least 180). Loads in flight can leave a store a little above that. | R7. |
| K21 | M | Migration and ruins never happen in the opening (one town per faction). | R5. |
| K22 | M | A ruin is permanent: people spawned beside it do not join, and no town can be founded nearby. Design question for the owner. | R5. |
| K23 | L | Migration way checks (at most 12 a town a day) are outside the per-tick path budget; 0.81 ms worst day tick with four lean towns. | R5. |
| K24 | L | A child asleep at midnight loses its shelter when the parent migrates, for the rest of that night. | R5. |
| K25 | L | With R6 on, wolves end extinct on one of 20 worlds that kept them with it off (totals 104 vs 103). Wolves are few enough that any change in a world can tip them. | R6; RP baseline. |
| K26 | L | In a dense crowd the fever's contact search stops after 64 creatures, favouring low ids and earlier grid buckets. | R6 review trade-off. |
| K27 | L | A played child can attack, although its AI would not. | T020. |
| K28 | L | Feeding while playing can be refused briefly after the AI failed to reach work (shared delay). | T020. |
| K29 | L | A played guard or trader keeps the job, so the town lacks a working guard, or cannot send another trader, until release. | T020. |
| K30 | M | With R7, wolves end about 10% fewer over 200 worlds. Cause not explained. | R7 report; see K25. |
| K31 | L | With stores capped, winters can drain a town below its birth reserve (94 of 400 town histories), pausing births and building for a while. Tune FoodStockPerMember if unwanted. | R7. |
| K32 | L | Child-errand reachability checks run outside the per-tick path budget; timed only on opening-sized towns. | R7, like K15. |
| K33 | L | A defender remembers one unreachable foe (two can alternate), ignores it for 300 ticks even if a way opens, and allies that cannot reach a foe are still counted. | FIX-K18. |
| K34 | M | With K2, sheep end 18% fewer over 100 worlds (mostly fewer births). Likely they still fear their town's tame wolf; not tested. | K2 report. |
| K35 | L | Timid feeders do not look past a feared nearest tame candidate; a crowded or late-tick look for other beasts counts as danger; courting has no path search. | K2. |

## Presentation
| ID | Sev | Issue | Notes |
|---|---|---|---|
| P1 | L | Characters face left or right only; no job outfits or child sprites (rows lack Job and LifeStage). | T018-art open item. |
| P2 | L | Carcasses are not drawn (no read model). | T008/T009 open item. |
| P3 | L | Houses exist since R3 as plain shapes; they have not been checked on screen. | Playtest; art later. |
| P4 | L | The warm lighting, lamps and tilt-shift requested by the owner are not done yet. | ChatGPT/Codex, prompt 4 (T018-mood). |

## Process
| ID | Sev | Issue | Notes |
|---|---|---|---|
| X1 | M | Codex cannot write to the shared `.git` or reach GitHub from its sandbox. Its work arrives as separate local clones that Claude Code fetches and merges. | Keep the "set to REVIEW, Claude integrates" path in prompts. |
| X2 | L | Running Godot `--import` rewrites `.import` files with different line endings. | Revert with `git checkout -- Game/Assets` before committing. |
