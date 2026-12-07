# R6 disease and wounds

## Rules
- One fever. A creature is incubating (half a day), then ill (two days), then immune (ten days). State is saved and hashed (schema 25; older saves are rejected).
- Sources: a wound of 100,000 health or more (6% chance), a carcass past half its decay time beside a creature (0.3% a pass), and a town outbreak (3% a day per town with 4 or more members).
- Spread: from the ill, not the incubating, to their own kind (people to people, animals within a species) within one tile: 2.5% a pass each, at most 8 contacts.
- Every 100 ticks the fever costs 50,000 health (60% of that when not hungry). A creature that is neither hungry, thirsty nor old never drops below 25% health from it; hungry, thirsty or old ones can die (`DeathCause.Disease`).
- The ill lie down (below any pressing need). Heal reaches a feverish townmate at any health and cuts one day-half (1,200 ticks), never below one pass after onset.
- Meat eaters have no source of the fever, so wolves and the dragon never catch it.
- Off by default (`DiseaseConfig`); on in the realism preset, so the game has it.
- Game: the inspector shows SICK or immune; the event feed reports fever and recovery. No new art.

## Measured (20 worlds x 60 days, same build, disease off vs on)
| | off | on |
|---|---|---|
| starvation deaths | 727 | 668 |
| all deaths | 5,111 | 5,049 |
| disease deaths | 0 | 14 (0.3%): rabbits 7, deer 5, sheep 2; no people |
| worlds with starvation under 25% | 17 | 18 |

- Fever occurred in 20/20 worlds. Infections: wound 333, contact 314, outbreak 81, carcass 67.
- Both towns survived in every world.
- **Acceptance not fully met:** wolves ended extinct in one world (seed 4) that had wolves with the disease off. Wolves cannot catch the fever; across tuning runs the affected seed moved (5, 12, 19, 4), which points to small wolf numbers drifting once anything in the world changes, not to the fever itself. This was not proven by a separate experiment.
- Across all 20 worlds wolves are level: 104 alive at day 60 with the disease off, 103 with it on; worlds ending with at most one wolf 3 vs 4. Prey totals: deer 586 / 615, sheep 906 / 905, rabbit 492 / 534. Status: DONE partial.
- Disease is mild by design: it slows and weakens, and seldom kills.

## Verification
- 193/193 test groups (9 new R6 scenarios). Ten deliberately broken rules were each caught (checked before the review fixes).
- Final code: six Godot acceptances pass; save/load sweep 4 x 4,468 = 17,872 round trips clean; step time level with main (mean 0.096-0.104 ms vs 0.096-0.116 ms).
- Adversarial review (self-run agents, A009) found three defects, all fixed: unbounded contact search in crowds, a fever shorter than a pass going unseen, and Heal ending a fever before it was reported.
- Not seen on screen by a person.
