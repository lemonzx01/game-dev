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
Group K24 (4 cases):
- The midnight migration of a sleeping mother and child: both unharmed on a freezing night, with at least 4 cold checks
  while they slept there.
- A grown child re-housed by the housing pass in its sleep: it lies on in its mother's house through the freezing night,
  unharmed. This is how the rule acts in the opening (see After).
- Who is sheltered:
  - one's own built house, awake: yes;
  - another's built house, asleep: yes;
  - another's house, awake, on the way to bed, or resting but not asleep: no;
  - asleep outdoors: no;
  - asleep on an unbuilt site: no.
- Save and load: three round trips in the night after the move, then the third loaded copy kept in step with the live
  world for 500 ticks, through the cold checks and waking.

Each rule was checked by breaking it on purpose; every mutation broke a K24 test:

| Mutation | Fails |
|---|---|
| The K24 rule removed | night migration, night re-housing, who is sheltered |
| Any house, built or not | who is sheltered (unbuilt site) |
| Awake in any built house | who is sheltered (awake on another's house) |
| Asleep anywhere but an unbuilt site | who is sheltered (asleep outdoors) |
| The sleep action, asleep or not | who is sheltered (on the way to bed) |
| Resting, asleep or not | who is sheltered (resting, not asleep) |

The R4 test "a snowy night harms the unsheltered and not the one at home" also fails when sleepers outdoors count as
sheltered.

Full suite: 272/272 (main 268 + 4). Game build: 0 warnings. Godot scenes: 7/7 pass.

## After
Seeds 1–20 × 240 days. Five worlds are identical to main (seeds 5, 6, 10, 11, 13); the other fifteen first differ on a
winter day (days 109–223), the only time the K24 rule can act.

No one migrates in these worlds: the opening has one human and one demon town, and people move only to a town of their own
faction. So the change comes from the other night moves, mainly the housing pass: every 50 ticks it moves grown children
still living with a parent into a free built house, at any hour, and a sleeper moved that way lay on in the parent's house
without a roof until it woke.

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
| 3. Default options unchanged, no save schema change, every test passes | Met (golden hash test passes, 272/272) |
| 4. Not worse elsewhere | **Missed by the letter on rabbits**: 9 worlds without rabbits against main's 5, where the limit was main + 2. Deer 5 (limit 8), sheep 2 (limit 4), starvation share 4.7% (limit 10.1%), both towns 20 (limit 20) and people alive 5,225 (limit 4,682) are met |
| 5. A save taken in the night after the move loads and stays equal | Met (test) |

About the rabbit miss:
- The rule cannot reach rabbits directly: it changes only who takes cold damage on winter nights.
- The four extra worlds without rabbits (seeds 9, 16, 17 and 20) had only 3 to 9 rabbits left on day 240 on main.
- Rabbits alive across all worlds rose from 267 to 309, but all of the rise is seed 18 (6 → 62); without it they fell
  from 261 to 247.
- On main, 7 of the 15 worlds that keep rabbits have fewer than 10 left. Any change that makes a world go differently
  flips some of them, both ways: COL lost rabbits on 4 worlds and kept them on 2 that main lost; K38's first version 3
  and 2; K24 4 and 0. Against main's 5 worlds without rabbits that is +2 for COL, +1 for K38 and +4 for K24 (K19 and K40
  leave the worlds unchanged).
- So K24's +4 is within what a re-roll of these few rabbits can do, but it is the largest of the three, and the criterion
  is missed as written. The reviewer or the owner decides. (The second review left it to the owner: the rule cannot
  reach rabbits, and on seed 18 the two runs first differ on day 165, 67 days after the wolves had died out in both.)

## Still open
- Shelter is still a position: someone asleep in another's house takes its roof, whoever the house belongs to.
- Seed 18 lost more people to cold with the fix (36 → 44). The second review (Antigravity, `review/K24-antigravity`
  9984f51, which approved the code and tests with no findings) traced it. On day 195 the fix saved 13 of Cinderhold's
  demons (36 → 23 exposure deaths); the 11 more who lived ate the store empty three days earlier in the next winter (9
  empty-store days against 7), and 21 died of exposure on days 222-223. All 44 were awake, housed and hungry outdoors by
  the empty store, none asleep: the winter famine that K38 deals with, not a sleeper losing its roof.
- The "worlds without rabbits" limit (main + 2) is tight for counts this small (see the rabbit miss above). A wider limit,
  a total-count criterion, or more seeds is a choice for the owner.
