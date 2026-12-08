# PP — predator–prey balance: acceptance not met (Claude Code, 2026-12-09)

**Outcome: no simulation change is kept.** No variant tried keeps wild wolves alive to day 240 on a single world, and every
variant run on 20 worlds leaves fewer deer, sheep and rabbits than LR. Kept: a wild-wolf measure in WorldReport.
The task waits on an owner decision (last section).

## Problem
LR report findings 3 and 7 (K36 at integration): on long runs (realism preset, WorldReport opening: 128 × 128 map, 120
animals including 6 wolves, 3 female and 3 male, two towns of 10) the wolves eat the prey within reach and then starve;
every one of 20 worlds loses its wolves by about day 60–140. Wolves and prey breed only in spring and summer.
Acceptance: `docs/handoffs/PP.md` (fixed before design).

## Method
A scratch harness (not kept) runs the WorldReport opening on the LR build with switches for each idea and reads the event
stream: wild and tamed wolves and wild adults by sex (every 10 days), births by year, deaths by cause, who kills wolves and
where, why wolves enter town grounds, and for each spring and summer day of each non-pregnant wild adult female the first
rule that stops her conceiving. 35 screening runs on 6 worlds came first (120 or 240 days); the LR baseline and the seven
most promising variants then ran on seeds 1–20 × 240 days (one lost a seed to a stopped queue: 19 worlds). "Day 230" is
the harness's last 10-day sample; every wild wolf population was gone long before it.

## Results (20 worlds × 240 days)
All variants except LR include the **behaviour options**: wild wolves do not walk into town grounds to eat, drink or chase
(hunting prey inside grounds was already off since RP); they pick a new roaming direction every 60 ticks instead of 600 and
turn when the way ahead is blocked; their pups walk back to their mother when they stray 3–24 tiles. **Cap 10**: no
conception that would take the wild wolves (alive plus unborn) past 10. **2 litters a year**: at most two wild wolf
litters per world per year. Wild = not tamed to a town. Per world means averaged over the worlds.

| | wild breeding pair at day 230 | wild wolf peak, mean / max | wild wolves gone by (median day) | deer / sheep / rabbits per world, day 230 | worlds without deer / sheep / rabbits | prey eaten / starved per world | wild wolf deaths per world: starved / killed by townsfolk / old age / thirst |
|---|---|---|---|---|---|---|---|
| LR (options off) | 0 of 20 | 14.1 / 22 | 100 | 56 / 124 / 15 | 4 / 2 / 6 | 174 / 13.7 | 14.0 / 8.2 / 3.1 / 1.3 |
| options, no limit | 0 of 19 | 32.3 / 46 | 100 | 12 / 7 / 3 | 15 / 15 / 15 | 221 / 1.1 | 43.2 / 2.7 / 2.5 / 1.5 |
| cap 10 | 0 of 20 | 9.9 / 10 | 135 | 36 / 52 / 6 | 5 / 8 / 10 | 204 / 16.1 | 3.2 / 1.6 / 6.2 / 0.6 |
| cap 10, adults not tamed | 0 of 20 | 9.9 / 10 | 100 | 37 / 59 / 7 | 5 / 7 / 8 | 196 / 14.3 | 3.5 / 1.4 / 8.2 / 0.5 |
| cap 10, litter 3 | 0 of 20 | 9.2 / 10 | 100 | 48 / 69 / 12 | 5 / 2 / 7 | 191 / 12.5 | 2.2 / 1.7 / 6.0 / 0.3 |
| cap 10, adults not tamed, litter 3 | 0 of 20 | 9.1 / 10 | 90 | 46 / 62 / 8 | 2 / 6 / 9 | 193 / 12.4 | 2.8 / 1.2 / 8.6 / 0.3 |
| cap 10, adults not tamed, founders' ages spread over 40 days | 0 of 20 | 9.8 / 10 | 130 | 25 / 36 / 7 | 7 / 10 / 12 | 206 / 8.0 | 6.0 / 2.2 / 10.2 / 0.3 |
| 2 litters a year | 0 of 20 | 11.8 / 17 | 105 | 33 / 55 / 6 | 5 / 6 / 12 | 210 / 10.7 | 5.0 / 1.2 / 6.7 / 0.7 |

Screening runs on 6 worlds: caps of 6–16 and mates that follow or seek each other left no wolf alive at the end on any
world in the 12 screens that ran 240 days. Territories of 24–40 tiles and elders exempt from the cap ran 120 days only
(wolves of any kind, tamed included, alive on 2–5 of 6 worlds at day 110) and were not taken further. Spread founder ages
looked best at 120 days (4–5 of 6 worlds) and failed on 20 worlds (table).

## Findings
1. **The harness agrees with LR.** With every switch off it ends with no wild wolves anywhere, deer gone on 4 worlds and
   rabbits on 6, as the LR report found at day 240 (sheep: 2 worlds at day 230, LR 3 at day 240).
2. **Towns are what holds the wolves down today.** On LR, townsfolk kill 163 wolves on 20 worlds (145 of them guards),
   72 inside town grounds and most of the rest just outside (the killer 11–16 tiles from home). Wolves walk into town
   grounds 513 times: to drink 222, to eat a carcass 141, chasing prey 139. With the behaviour options they enter 3–9 times
   (only while wandering) and townsfolk kill 1.2–2.7 wild wolves per world instead of 8.2 (guards 1–5 per 20 worlds). The
   wolves then live longer and eat more: prey eaten per world rises from 174 to 191–221, and every variant ends with fewer
   deer, sheep and rabbits than LR. Keeping wolves out of towns works as a behaviour, but it removes the only brake on them.
3. **Without a limit the boom is bigger.** With the options and no limit the wild wolves peak at 32 on average (46 at
   most), starve (43 per world), and deer, sheep and rabbits are each gone on 15 of 19 worlds.
4. **A cap on heads bounds the peak but locks the age structure.** The founders arrive as young adults of one age. With a
   cap of 10, the founders and their first litters fill it by day 10 (191 wild wolves on 20 worlds); from then on the cap
   stops most conceptions (57% of the in-season days of non-pregnant wild adult females over the run; 72% when adults
   cannot be tamed, since then no wolf leaves the wild count). Between day 50 and day 60 the founders and first litters
   turn elder (elders do not breed): wild adults on 20 worlds fall from 105 to 38 and worlds with a wild breeding pair from
   18 to 7. The few young adults do not rebuild before the end (median day 90–135 across the capped variants). Births by
   year on 20 worlds: LR 206, 201, 135, 25, 2; cap 10: 86, 49, 73, 43, 20, 6.
5. **Litters of 3, no taming of adults, spread founder ages and a yearly litter limit change none of this** (table). The
   yearly limit in the harness counted only live, untamed mothers, so a mother that died or was tamed freed her place; its
   peak of 17 is higher than a saved counter would allow.
6. **Why a small population cannot last.** Even with at most 10 wild wolves per world (and the options), more prey are
   eaten than on LR (191–206 per world against 174) and more prey species die out, so this map's prey seem to carry fewer
   than 10 wolves, and so few do not replace themselves: on LR births run below deaths (2.94 against 3.56 per 100
   wolf-days; with cap 10, 1.53 against 2.19). The wolf's life history leaves little room. It matures at 8 days, lives 70
   (± 10%) and turns elder at four fifths of that, so it sees about two breeding seasons (spring and summer, days 0–13 of
   each 28-day year). After a 3-day gestation a mother waits 10 days before she can conceive again (that wait blocks 52%
   of in-season female days on LR), so she has one litter of 2 in a season, or two when she is ready on its first day, as
   all founders are in year 0. On LR: 206 pups from 60 founding mothers in year 0 (a few of them from early daughters),
   then about 2–3 pups per adult female in years 1 and 2.

## Acceptance: NOT MET
- Wild wolves alive at day 240 on at least 15 of 20 worlds: **not met**, 0 of 20 in every variant.
- Peak bounded: met by the cap 10 variants (at most 10); the 2-litter limit peaks at 17, no limit at 46.
- Deer and rabbits extinct on no more worlds than LR (4 and 6): **not met**, rabbits gone on 7–15 worlds in every variant.
- Sheep alive and starvation not worse: **not met**, fewer sheep in every variant; prey starvation higher with cap 10
  (16.1 per world against 13.7).
- No animals from nothing: met (nothing added).
- Default options, save/load, step time: unchanged, because nothing in the simulation is kept.

## Kept
`Tests/WorldReport/Program.cs`: the SUMMARY line gains `wildWolves`, `wildWolfPeak`, `wildAdultFemales`, `wildAdultMales`
and `wolvesTamed`. A wolf counts as tamed from its `AnimalTamed` event or when it is born to a tamed mother (raised tame);
tame status never ends, so the events are exact. Its wild count matches the harness's own on seeds 4 and 6 (8 and 7 wild
wolves at days 20 and 10, both with tamed wolves alive).

## Decision for the owner
Each option is untested on this problem.
- **A. Wolves arrive from outside the map.** When a map has no wild breeding pair, a pair walks in from the map edge (for
  example once a year in spring). Needs the owner's OK: the acceptance rules out animals from nothing. Cost: one task (a
  realism option with a saved timer, tests, a 20-world run). Wolves stay by construction, but each arrival repeats LR's
  boom and crash on the prey unless arrivals are rare and small.
- **B. Change the wolf's life history.** For example a longer life (wolves live 70 days, deer 60, people 200), so each wolf
  gets more breeding seasons, or a smaller appetite, so fewer kills feed it; aimed at fewer wolves that last longer
  (finding 6: births run below deaths). Cost: a screening run first, with no code: WorldReport loads a species
  table with `--species <json>` (about an hour of machine time per variant at 20 worlds × 240 days); then a small change to
  the realism preset. It may not be enough on a map this size, and it changes how dangerous wolves are.
- **C. Accept that wolves die out on long runs.** Wolves stay an early threat (days 0–100) that the towns wear down (finding
  2); PP closes as not met and K36 goes to KNOWN_ISSUES as known behaviour. Cost: none.

## Not kept: the behaviour options, for a rebuild
Written as realism options with 13 tests, then removed when the runs above failed:
- `PredatorsStayOutOfTowns`: a wild predator outside town grounds does not path into them to eat or drink (path filter
  and goal) and its chase step does not cross into them.
- `PredatorRoamHeadingTicks`: wild predators pick a new roaming direction more often; `PredatorRoamTurns`: when the roam
  path is blocked, try headings (first + 3k) mod 8.
- `PupsFollowMother`: a juvenile wild predator whose mother is alive 3–24 tiles away walks back to her (at most 6 greedy
  steps, never into town grounds).
- Yearly litter limit: a saved and hashed per-species counter of wild litters in the current year (no population scan),
  limit = max(1, map area / `PredatorLitterArea`), 8192 in the realism preset (2 on a 128 × 128 map). This takes the
  next state schema number.

The scratch harness's cap and limit checks scan the whole population and would not be acceptable as written.

## Tests
Simulation.Tests 248/248 on this branch; golden hash unchanged (schema 30, `BE7EB41E…`). WorldReport builds with 0
errors (its one warning, `WolfTrace.huntsVsPeople` unused, predates this branch).
