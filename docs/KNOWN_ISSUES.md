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
| K10 | M | IMPROVED by RB + RP + RD + LR + MKT: townsfolk thirst deaths fixed (0 in 20 runs). 10 seeds x 30 days: starvation avg 17.0% (7/10 under 25%); 60 days: wolves and all species alive 10/10, starvation <25% on 9/10. LR: hungry tamed and farm herds may graze 8 tiles beyond grounds they have grazed bare, so far fewer starve (all starvation −67% over 20 worlds x 240 days), though about 14 herbivores a world still starve (PP report). MKT: towns trade by need (613 sales over 100 worlds x 60 days, 282 before). Still: predator-prey swings on a small map; wolves die out on long runs, and deer or rabbits die out after them on some worlds (K36). Was: rabbits 282 of 348 creatures, deer down to 2, starvation 58% of deaths, 0 trades. | `docs/reports/example-world-1-30d.md`, `docs/reports/LR-longrun.md`, `docs/reports/MKT-trade.md`. |
| K11 | L | FIXED by FIX-R3 except #4 (dense-crowd noise budget, partly) and #15 (animals sleep in place). Was: R1 review: 17 findings (3 High: sleep→rest healing differs live vs loaded; noise lost when the event log is full; arriving home at dawn sleeps a whole day). | `docs/reviews/2026-11-codex-review-R1.md`; fix as FIX-R3 after R2 merges (same files). |
| K1 | — | FIXED by R2 (2026-11-25): guards retreat and raise the alarm when outmatched. Previously: guards never retreat. Against a dragon, each new guard volunteers and fights to the death one after another; a town can lose most adults. | Observed in the T019 visual run (Ashford 10 → 7 people in ~20 s). Needs a "too strong" check (compare power and health) and retreat or group defence. |
| K2 | — | FIXED by K2: a very brave person (950/970 of 1000) stays with the animal they court. Wolf taming had been rare (56 in 100 worlds), not impossible. | K2. |
| K3 | L | Early games have almost no mages: magic needs one finished book (300 pages of idle reading). | By design for now; tune after playtest. |
| K4 | L | No weapon or armour items. Guards carry a spear, bow or crossbow that follows from their aptitude (RG; not stored, no ammunition; see K41). Dragons have no flight or breath attack. | GDD equipment and dragon abilities are future work. |
| K5 | L | Population balance is untuned (per-species vitals rates exist since R1). | See K10 / task RB. |
| K6 | L | Temperature does not affect animals or water; seasons change in steps. | T012 open item. |
| K7 | L | One generic book per town; there is no teaching, and no book topics. | T017 open item. |
| K8 | — | FIXED by R5: prices follow each town's stock. A town still buys only when under its target. | R5. |
| K9 | L | Old saves are rejected after every schema bump (currently 32); there is no migration code. | T013 open item; fine before the first release. |
| K12 | L | Fixed by FIX-R4 within the 2,000-node long search: a member far from home now walks there to sleep. A very winding way can still fail. | FIX-R4. |
| K13 | L | PARTLY FIXED by MKT: a town with no reachable timber now buys its wood and builds, but only until its coins run out (250 pay for one or two houses' wood at the price ceiling); after that it earns only by selling food to a lean neighbour, which is rare. Was: such a town could not build, so it had no births. | R3; MKT, `docs/reports/MKT-trade.md`. R5 migration does not respond to a lack of timber. |
| K14 | L | Mostly fixed by R7: parents take food to hungry children. A child with no house still feeds itself, and a parent on guard duty runs no errand. | R7. |
| K15 | L | House-site and refuge searches are outside the per-tick path budget; only opening-sized towns are timed. | docs/reports/R3-houses.md |
| K16 | L | Partly fixed (FIX-R4): the badly hurt go indoors. Others stay out in the cold, mostly idle or wandering, and guards on watch. Measured 2026-12-08 over 20 worlds x 60 days: cold takes health but never pushed any townsperson from above half health to below it, so no change was made. | R4, FIX-R4. |
| K17 | L | Fixed by FIX-R4: a predator that is not hunting people no longer pins a villager away from home. | FIX-R4. |
| K18 | — | FIXED by FIX-K18: a defender walks round, and leaves a foe it cannot reach. | FIX-K18. |
| K19 | L | Only the nearest feared creature is considered, so a harmless predator can hide a farther dangerous one. | FIX-R4 review. |
| K20 | — | FIXED by R7: harvest stops at 10 food per member (at least 180). Loads in flight can leave a store a little above that. | R7. |
| K21 | M | Migration and ruins never happen in the opening (one town per faction). | R5. On 240-day runs towns grow from 10 to 77–175 people and stop only when their grounds hold no more house sites (days 90–150; LR report); daughter towns are COL (paused, `feat/COL-colonies`). |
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
| K34 | — | FIXED by K34: livestock and tamed animals no longer flee a tamed hunter that spares them (sheep 4186 back to 5044 over 100 worlds). | K34. |
| K35 | L | Timid feeders do not look past a feared nearest tame candidate; a crowded or late-tick look for other beasts counts as danger; courting has no path search. | K2. |
| K36 | M | Wild wolves die out on long runs (realism preset): the founding wild wolves peak at 11–24, and every wolf, tamed ones included, is gone between about day 70 and day 140 on all 20 measured worlds; the prey that remain are mostly the towns' tamed herds, which on some worlds still die out later (by day 240 deer on 4 and rabbits on 6 of 20 worlds, all but one of them after the last wolf). Wolves stay an early threat that hunger and the towns wear down; no animal appears from nothing. | PP closed without meeting its acceptance (owner decision C, 2026-12-09): behaviour options, caps, about 20 wolf life histories (B) and edge arrivals (A, reverted) all failed; `docs/reports/PP-predator-prey.md`. Untried: packs that hold territories; feeding the wolves from the prey side (D). |
| K37 | L | Towns tame about 100 animals per world in 60 days (100 worlds: median 95, max 157), close to the herbivores at the start; by day 56 most surviving deer and rabbits are town herds. Owner's call whether that is intended. | LR report finding 6; PP report (where the prey is). |
| K38 | M | Seed 1 (WorldReport opening, realism preset) has 71–96 human deaths from exposure over 240 days, seen on main and on MKT. Not investigated. | LR report, "Not done here". |
| K39 | L | With LR, hungry sheep graze outside their pen, where wolves eat more of them: flocks lost on 3 of 20 worlds against 1 on main over 240 days (seed 1 borderline on both builds). | LR. |
| K40 | L | Trade: two sellers can each send a load to the same buyer before it arrives (one load more than it lacked); a town trades only with its nearest buyer; no return cargo or barter, and coins still move between treasuries by themselves. | MKT, "Not done". |
| K41 | L | A ranged guard's strength counts one blow, not the pace: a crossbowman counts 450,000 (a spearman 350,000) though it shoots six times slower, and three unhurt bowmen fall back from a dragon where three spearmen would stand. Arrows never miss and fly over rock and trees, ammunition is unlimited (owner's choice for now), and wolves neither flee nor fight back when shot. | RG report, "Limits". |

## Presentation
| ID | Sev | Issue | Notes |
|---|---|---|---|
| P1 | L | No job outfits but the guards'. Back views of grazing or resting sheep and of eating or biting wolves were never drawn (the front view is used), demon guards shoot without a bow in their hands, and a dead dragon is the standing one on its side. | ISO2: children, young animals and lying people are drawn. |
| P2 | — | FIXED by ISO2: the dead lie where they fell until their meat is gone. After a load, whose meat is left on a cell with several bodies is guessed. | ISO2. |
| P3 | — | FIXED by ISO: houses are drawn as buildings; seen in recorded frames. | ISO. |
| P4 | L | The warm lighting, lamps and tilt-shift requested by the owner are not done yet. | ChatGPT/Codex, prompt 4 (T018-mood). |
| P5 | — | FIXED by ISO2 (archers, crossbowmen, arrows and bolts are drawn) and P5 (V shoots, the feed tells of shots). Nobody has played with the key yet. | ISO2, P5. |
| P6 | L | At x1 a person crosses a 6 m cell in 0.2 s, so walking looks hurried. It follows from 10 ticks per second; halving that would also double the length of a day. | UX2; owner decision. |
| P7 | L | Trees in the zoomed-out baked layer do not thin under the mouse. | UX2. |
| P8 | L | The thatched cottage's door is lower than a person; the redrawn picture `39d` mends it. Fields by a lake and some trees reach a little into shallow water. | ISO2, "Not done". |

## Process
| ID | Sev | Issue | Notes |
|---|---|---|---|
| X1 | M | Codex cannot write to the shared `.git` or reach GitHub from its sandbox. Its work arrives as separate local clones that Claude Code fetches and merges. | Keep the "set to REVIEW, Claude integrates" path in prompts. |
| X2 | L | Running Godot `--import` rewrites `.import` files with different line endings. | Revert with `git checkout -- Game/Assets` before committing. |
| X3 | L | `Play.cmd` imports assets only when `Game/.godot/imported` is missing, so art that arrives with a merge is not imported in a checkout that has run before. | Run Godot with `--headless --path Game --import` once after such a merge (done on main 2026-12-22). |
