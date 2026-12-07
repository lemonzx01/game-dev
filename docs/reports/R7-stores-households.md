# R7: full stores and parents feeding children (K20, K14)

## Rules (on in the realism preset, off by default)
- **Full store:** no new harvest while stored food is at least max((SurplusFactor+1) x FoodTarget = 180, 10 per member). Crops stay ripe in the field.
- **Parents:** when a young child of their household reaches 3/4 of the hunger at which it would set off itself, the mother (the father only if she cannot: dead, away, on guard, played) takes food to it, from what she carries or fetched from the store (at most one meal, 4 units). The child must be walkable to inside the work search. Left-over food returns to the store.
- Nothing new is saved: the errand is the work goal plus the carried food. Schema 27 (new work goals and settings); older saves are rejected.

## Evidence
- 210/210 test groups (8 R7), including save/load on every step of an errand and unit-for-unit food accounting.
- Review by independent agents found two real traps (store beyond the search range; child cut off), each reproduced by a test that failed before the fix.
- 7 Godot acceptances pass; save/load sweep over 4 worlds x 55 days stays identical.

## Measured: this branch vs main, same seeds, 60 days
| 20 worlds (seeds 1-20) | R7 | main |
|---|---|---|
| Stored food per town at the end | about 290-400 | 1,200-2,200 |
| Townsfolk deaths other than old age | 0 | 0 |
| Townsfolk alive (sum) | 1352 | 1366 |
| Trade sales | 52 | 34 |
| Starvation deaths (all animals) | 707 | 668 |

### 200 worlds in total (seeds 1-200, final code for all)
| | R7 | main |
|---|---|---|
| Starvation deaths | 6493 | 6428 (+1%, noise) |
| Wolves alive at the end (sum) | 885 | 978 (-10%) |
| Worlds without wolves, seeds 21-200 | 21 of 180 | 15 of 180 |
| Townsfolk deaths other than old age, seeds 81-200 | 2 | 1 |

**Not met without doubt:** wolves may do slightly worse with R7. The gap was large on seeds 21-80 (paired -1.2 per world, standard error 0.6) and small on seeds 81-200 (-0.3, standard error 0.4). The cause was not investigated (K25 shows wolves are easily tipped). No town was lost on any world.

Speed is unchanged: seeds 3 and 7, 30 days, mean 0.083 ms per tick both, worst p99 0.85 vs 0.83 ms.

## Limits
- A child whose family has no house gets no errand and feeds itself, as before.
- A parent on guard duty does not run errands.
- A load already on its way is still delivered, so a store can sit a little above the cap.
- Not watched on screen; the event feed has no line for these errands.
