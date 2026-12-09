# K24 — A sleeper moved to a new home lost its roof for the night

Measured with `Tests/WorldReport` (game opening, realism preset, 128×128 map, two towns, built-in species values), seeds
1–20 × 240 days, this branch against main 66244f4, the same command for both.

## Before
- KNOWN_ISSUES K24 (R5): a child asleep at midnight loses its shelter when the parent migrates, for the rest of that night.
- People are sheltered from the cold only while standing on their own built house (`IsSheltered`).
- Emigration runs at midnight. It moves a hungry adult and its young children to a better-fed town with `MoveTo`, which lets
  a sleeper sleep on and set out on waking, but clears its house at once (`MoveInto(e, null)`).
- So the migrant and its children slept on in their old house without a roof and took full cold damage at every check until
  they woke. The same happens to anyone re-housed during the night: the housing pass also moves adults and their young
  children between houses every 50 ticks.
- The new test `K24 a family that emigrates at midnight in its sleep keeps its roof until it wakes` fails with the K24 rule
  removed: the mother loses 128,000 health that night.

## Fix (only where weather exposure runs, the realism preset; default options unchanged)
- A person is sheltered on their own built house, as before, or while asleep in any built house.
- Nothing else changes: awake on someone else's house, asleep outdoors, or asleep on an unbuilt site is not shelter.

## Tests
Group K24 (3 cases): the midnight migration of a sleeping mother and child (both unharmed on a freezing night, at least 4
cold checks while they slept there); who is sheltered (own built house awake: yes; another's house awake: no; another's
built house asleep: yes; asleep outdoors: no; asleep on an unbuilt site: no); a world saved every 37 ticks through the night
after the move loads equal, and one loaded copy stays equal to the live world for 500 ticks.

Each rule was checked by breaking it on purpose; every mutation broke a K24 test:

| Mutation | Fails |
|---|---|
| The K24 rule removed | night migration, who is sheltered |
| Any house, built or not | who is sheltered (unbuilt site) |
| Awake in any built house | who is sheltered (awake on another's house) |

Full suite: 271/271 (main 268 + 3). Game build: 0 warnings. Godot scenes: 7/7 pass.

## After
Seeds 1–20 × 240 days. Five worlds are identical to main (seeds 5, 6, 10, 11, 13); the other fifteen first differ on a
winter day (days 109–223), the only time the K24 rule can act.

| | main | K24 |
|---|---:|---:|
| Human and demon deaths from exposure | 329 | 276 |
| Human and demon deaths from starvation | 131 | 78 |
| Die-off town-days (a town loses ≥ 10 people or ≥ 8% in a day) | 17 | 14 |
| People alive on day 240 | 5,202 | 5,225 |
| People born | 6,249 | 6,164 |
| People dead of old age | 987 | 985 |
| Starvation share of all deaths | 5.1% | 4.7% |
| Worlds with both towns lived in on day 240 | 20 | 20 |
| Worlds without deer / sheep / rabbits on day 240 | 6 / 2 / 5 | 5 / 2 / 9 |
| Deer / sheep / rabbits alive on day 240 (all worlds) | 1,034 / 3,438 / 267 | 1,021 / 3,534 / 309 |
| Trades | 383 | 375 |

People die of cold or hunger in only five of the twenty worlds. Exposure and starvation deaths per world (main → K24):
seed 1 94/36 → 72/22, seed 15 32/21 → 32/21, seed 17 80/43 → 78/24, seed 18 36/1 → 44/5, seed 19 87/30 → 50/6. So
three are better, one is worse and one is unchanged.

| Acceptance | Result |
|---|---|
| 1. A family moved at midnight in its sleep keeps its shelter until it wakes | Met (test) |
| 2. Built house needed; another's house only while asleep | Met (tests) |
| 3. Default options unchanged, no save schema change, every test passes | Met (golden hash test passes, 271/271) |
| 4. Not worse elsewhere | **Missed by the letter on rabbits**: 9 worlds without rabbits against main's 5, where the limit was main + 2. Deer 5 (limit 8), sheep 2 (limit 4), starvation share 4.7% (limit 10.1%), both towns 20 (limit 20) and people alive 5,225 (limit 4,682) are met |
| 5. A save taken in the night after the move loads and stays equal | Met (test) |

About the rabbit miss:
- The rule cannot reach rabbits directly: it changes only who takes cold damage on winter nights.
- The four extra worlds without rabbits (seeds 9, 16, 17 and 20) had only 3 to 9 rabbits left on day 240 on main.
- Rabbits alive across all worlds rose from 267 to 309. In seed 18 they went from 6 to 62.
- Other rule changes run on the same seeds move this count as much: COL 7 and K38 6, against main's 5.
- So the count looks like the spread any change to these worlds produces, not an effect of the rule. The criterion is still
  missed as written, and the reviewer decides.

## Still open
- Shelter is still a position: someone asleep in another's house takes its roof, whoever the house belongs to.
- Seed 18 lost more people to cold with the fix (36 → 44). It is one world of the fifteen that changed and no single cause
  was traced.
- The "worlds without rabbits" limit (main + 2) is tighter than the spread these 20 worlds show under any change (5 to 9).
  A wider limit, or more seeds, is a choice for the owner.
