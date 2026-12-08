# K2: brave tamers (2026-12-08, Claude Code)

## Problem
K2 said people who fear an animal could never tame it. Measured on main this was not quite true: wolves were fed often but tamed
rarely (56 tames in 100 worlds x 60 days), because a person sneaked in, fed once and fled at the next think.

## Rule
- A brave, fit, fed adult does not treat the wild wolf or dragon they are courting as a threat, and prefers it over ordinary work.
- Bravery needed: 950 of 1000 for a wolf, 970 for a strong beast (dragon). `TamingConfig.BraveTamer` above 1000 switches it off.
- Not courted: a beast among the houses (unless already engaged), one claimed by someone else, one that hurt or targets them,
  when another beast matters nearby, during a town alarm, or when hurt, sick, tired, sleepy, hungry or thirsty.
- Timid people no longer walk up to a feared animal.
- Pups of a tamed wolf belong to the town, so they are not wild beasts inside it.
- No new saved fields. Save schema 29 (config is part of the state).

## Evidence
- 232/232 test groups (11 new K2 cases). Save/load sweep: seeds 2, 9, 14, 17, 55 days, a round trip every 29 ticks, no divergence.
- 7 Godot acceptances pass. Benchmark 1000 entities: p99 1.75 ms.
- Two review rounds; findings fixed except those listed under Limits.

## 100 worlds x 60 days, off vs on (950/970)
| | off | on |
|---|---|---|
| wolves tamed (events) | 56 | 286 |
| wolves alive at end: wild / tame | 404 / 16 | 452 / 185 |
| worlds with no wild wolf / no wolf | 9 / 8 | 9 / 3 |
| townspeople alive | 6685 | 6700 |
| starvation deaths (all species) | 3251 | 3451 (+6%) |
| sheep alive | 5119 | 4186 (-18%) |
| fights started | 6758 | 3698 |

The threshold was chosen by measurement: at 700 wild wolves fell 404 to 309 and worlds without wild wolves rose 9 to 15;
at 850, 364 and 18.

## Limits
- No dragon appears in the report worlds, so dragon taming is covered by tests only.
- Not watched on screen.
- While courting there is no path search: one blocked greedy step gives the animal up for a while.
- Timid feeders drop a feared nearest tame candidate instead of looking past it (deer tames -5%, rabbit -4%).
- An incomplete look for other beasts (very crowded spot, or late in a tick's query budget) counts as danger.

## What the numbers say
- Fights started fell by almost half; wolf combat deaths fell 914 to 394. Not attributed (likely tamed wolves are no longer
  treated as town threats). Wild wolves held level partly because fewer were killed, and more of them later starve:
  wolf starvation rose 857 to 1188, more than the whole rise of 200, so other species starved slightly less.
- Sheep (100 worlds): born 8451 to 7699, predation 2785 to 2976, starvation 649 to 668, thirst 1412 to 1556.
  Tamed wolves cannot hunt livestock. A likely cause of fewer births is that sheep still fear a town's tame wolf; not tested.
