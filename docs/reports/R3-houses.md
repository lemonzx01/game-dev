# R3 — Houses and households

## Rules (on in the game's realism preset; `HouseCost = 0` keeps them off)

- **Building:** a town with unsettled adults (homeless, or grown and still living with a parent) pays 20 wood to mark out one
  site at a time: the first free grass tile in walking order from the centre, at least 2 tiles out. 200 person-ticks of labour,
  in shifts of 20. Danger or any other interruption keeps the ticks already worked.
- **Priority:** house work comes before harvest and gathering once stored food reaches 2 per member. A third of the members
  per day (rotating) collect wood when the town has less than 20.
- **Households:** 4 beds, at most a couple of householders. Adults are matched every 50 ticks and when a house finishes.
- **Births:** a woman conceives only with a house, a free bed (pregnancies counted) and the food reserve. People with no town
  therefore have no children.
- **Home:** members sleep at their house and run to it during an alarm (guards still rally at the centre).
- **Children:** a young person more than 4 tiles from a living parent walks back (mother first).
- **Opening:** towns are founded by water **and** by timber (4 wood nodes within 8 tiles) when the column allows it.

## Measured (Tests/WorldReport, seeds 1–10, same machine)

| | main, 30 d | R3, 30 d | main, 60 d | R3, 60 d |
|---|---|---|---|---|
| Starvation share of all deaths (average) | 17.0% | 18.8% | 17.1% | 16.0% |
| Seeds under 25% starvation | 7/10 | 6/10 | 9/10 | 8/10 |
| All species alive | 10/10 | 10/10 | 10/10 | 10/10 |
| Townsfolk thirst deaths | 0 | 0 | 0 | 0 |
| Births per town | 11–15 | 11–14 | 20–28 | 21–31 |

At 60 days the R3 towns have 31–41 people in 13–19 houses and nobody homeless.

- Houses do not slow growth at this length: wood and food are plentiful for the opening towns.
- Before the timber rule, 2 of 20 towns stopped after 1–4 houses (seed 7 human town: no wood within 14 tiles) and had 1–3
  births. The starvation numbers moved with the town positions (17.0 → 12.4% before the rule, 19.0% after it, 30 days).

## Review (adversarial workflow, 3 reviewers + 3 verifiers) and fixes

| Finding | Result |
|---|---|
| A builder who fights back kept an open shift; the save was then rejected (needs a custom species table) | Fixed |
| A building site cut off by terrain blocked all further housing and pre-empted farm work | Fixed: the site moves, wood and labour kept |
| Sites chosen outside what a builder can path to | Fixed: sites within a work path of the centre; house work offered only when walkable |
| Members with no timber in reach kept failing to fetch wood | Fixed |
| Villagers could stall behind obstacles on the way to their house | Fixed: they follow a real route, or rally at the centre |
| A member more than 8 tiles from their house sleeps where they stand | Open, low (the same limit applied to the town centre before) |
| Children walking back to a parent ignore remembered danger | Not a defect with the shipped species: nothing hunts people |
| A site more than 8 tiles away is never worked | Refuted by experiment |

Save/load sweep: seeds 1, 2, 5, 7, 9 for 60 days, saved and reloaded every 29 ticks (4,965 round trips each) with a
reloaded copy run in lockstep.

Step time (60-day games, seeds 5, 6, 8, two runs each, idle machine): mean 0.11–0.14 ms against 0.10–0.13 ms on main;
worst daily p99 0.8–1.3 ms against 0.6–1.0 ms. The house-site and route searches are not counted against the per-tick path
budget and allocate on each call; towns much larger than the opening ones (about 40 people) have not been measured.

## Not done
- **Parents bring food from storage** (in the roadmap text, not in the acceptance list): children feed themselves as before.
- A town whose reachable timber runs out, or a god-founded town without timber, cannot build and therefore has no births.
  Wood regrows 1 unit per 1200 ticks; timber trade and migration are R5.
- Siblings or parent and child are not excluded from pairing (mating never checked kinship).
- Drawing of houses and construction sites was not checked visually.
