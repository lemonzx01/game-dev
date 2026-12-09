# PP — predator–prey balance: acceptance not met (Claude Code, 2026-12-09)

**Outcome: no simulation change is kept.** No variant tried keeps wild wolves alive to day 240 on a single world, and every
variant run on 20 worlds leaves fewer deer, sheep and rabbits than LR. Kept: a wild-wolf measure in WorldReport.
The owner chose option B on 2026-12-09 (change the wolf's life history). Its screen, about 20 wolf variants on 6
worlds, found no wolf that lasts either (section "Option B"). The task waits on a new owner decision (last section).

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

## Option B: the wolf's life history (screened 2026-12-09)
The owner chose B. It was screened with no simulation change:
- WorldReport on this branch's build with `--species`, a copy of the species table with only the wolf changed;
- realism preset, seeds 1–6 × 240 days, compared with LR on the same seeds;
- carcass life changed through a scratch switch (the preset's carcasses last 4800 ticks, two days);
- the last screen rebuilt the behaviour options ("Not kept" below) from their saved patch.

The wolf today:

| Life | Adult at | Wait between litters | Litter | Appetite |
|---|---|---|---|---|
| 70 days | 8 days | 10 days | 2 | 50 % (hunger rises at half the base rate) |

Limits set before screening:

| Setting | Allowed |
|---|---|
| Life | at most 140 days |
| Adult at | 6–11 days |
| Wait between litters | 10–25 days |
| Litter | 2–3 |
| Appetite | at least 46 %, never below 35 % |

Appetite at or below the dragon's 30 % would make a wolf eat as rarely as a dragon. Variants outside the limits were run to see what it would take. "Killed" counts wolf deaths in fights.

**With LR's behaviour** (wolves walk into town grounds):

| Wolf (changes only) | Worlds | Wild breeding pair, day 240 | Wild peak, mean / max | Deer / sheep / rabbits per world, day 240 | Worlds without deer / sheep / rabbits | Wolf deaths per world: starved / killed / old age |
|---|---|---|---|---|---|---|
| none (LR) | 6 | 0 | 13.3 / 20 | 61 / 119 / 17 | 1 / 2 / 2 | 13.3 / 5.0 / 3.5 |
| life 140 | 6 | 0 | 15.8 / 23 | 40 / 145 / 10 | 1 / 1 / 2 | 17.3 / 7.0 / 0.0 |
| life 100, adult 11, wait 11 | 6 | 0 | 13.0 / 16 | 49 / 180 / 14 | 1 / 1 / 3 | 13.2 / 4.3 / 2.0 |
| life 120, adult 11, wait 11 | 6 | 0 | 13.0 / 16 | 55 / 161 / 13 | 2 / 1 / 3 | 13.8 / 4.3 / 1.0 |
| life 140, adult 11, wait 11 | 6 | 0 | 13.0 / 16 | 58 / 160 / 14 | 2 / 1 / 2 | 14.5 / 5.2 / 0.2 |
| life 120, wait 11 | 5 | 0 | 14.4 / 22 | 40 / 179 / 6 | 1 / 1 / 3 | 18.2 / 4.2 / 0.0 |
| litter 1 | 6 | 0 | 10.7 / 17 | 70 / 222 / 17 | 1 / 0 / 3 | 5.0 / 2.5 / 3.5 |
| appetite 25 % | 6 | 0 | 39.7 / 65 | 27 / 76 / 0 | 3 / 2 / 6 | 49.2 / 24.8 / 16.2 |
| life 120, litter 1, wait 11, appetite 35 % | 6 | 0 | 10.8 / 14 | 31 / 170 / 3 | 2 / 0 / 3 | 7.7 / 5.8 / 1.2 |
| life 140, litter 1, wait 11, appetite 30 % | 6 | 0 | 12.3 / 18 | 40 / 120 / 9 | 2 / 1 / 2 | 9.8 / 9.3 / 0.3 |
| life 140, litter 1, wait 11, appetite 25 % | 6 | 0 | 12.7 / 21 | 68 / 149 / 7 | 1 / 1 / 4 | 5.8 / 11.2 / 1.8 |
| life 140, litter 1, wait 11, appetite 20 % | 6 | 0 | 11.8 / 23 | 79 / 206 / 22 | 0 / 1 / 2 | 4.8 / 9.8 / 3.8 |
| life 168, litter 1, wait 11, appetite 20 % | 6 | 0 | 12.2 / 23 | 87 / 162 / 12 | 1 / 1 / 4 | 6.3 / 11.3 / 2.3 |
| life 140, wait 39, appetite 25 % | 6 | 0 | 21.8 / 38 | 38 / 88 / 7 | 1 / 2 / 4 | 21.8 / 13.8 / 0.8 |
| carcasses last 4 days | 2 | 0 | 22.0 / 32 | 14 / 53 / 0 | 0 / 1 / 2 | 26.5 / 9.0 / 4.0 |
| carcasses last 6 days | 2 | 0 | 25.0 / 27 | 25 / 53 / 10 | 0 / 1 / 1 | 24.0 / 10.0 / 7.0 |
| carcasses 4 days; life 140, litter 1, wait 11 | 2 | 0 | 12.0 / 14 | 31 / 134 / 0 | 1 / 0 / 2 | 6.0 / 9.5 / 0.0 |
| carcasses 6 days; life 140, litter 1, wait 11 | 2 | 0 | 13.5 / 17 | 13 / 95 / 0 | 0 / 1 / 2 | 6.5 / 6.0 / 0.0 |

The carcass runs on 2 worlds were cut short when the screen moved to the behaviour options.

**With the behaviour options:** wolves stay out of town grounds, roam with new headings, and pups follow their mother.
These were rebuilt from the saved patch (realism preset; no yearly litter limit):

| Wolf (changes only) | Worlds | Wild breeding pair, day 240 | Wild peak, mean / max | Deer / sheep / rabbits per world, day 240 | Worlds without deer / sheep / rabbits | Wolf deaths per world: starved / killed / old age |
|---|---|---|---|---|---|---|
| none | 6 | 0 | 35.2 / 48 | 5 / 6 / 0 | 5 / 5 / 6 | 44.3 / 1.2 / 3.7 |
| life 140, litter 1, wait 11 | 6 | 0 | 13.8 / 20 | 18 / 41 / 0.3 | 2 / 3 / 5 | 18.0 / 1.8 / 0.0 |
| carcasses last 4 days | 6 | 0 | 42.0 / 53 | 7 / 13 / 0 | 5 / 5 / 6 | 58.3 / 1.7 / 4.2 |
| carcasses 4 days; life 140, litter 1, wait 11 | 6 | 0 | 18.3 / 27 | 16 / 42 / 0 | 3 / 3 / 6 | 21.0 / 3.5 / 1.3 |
| life 140, litter 1, wait 11, appetite 25 % | 6 | 0 | 21.7 / 37 | 14 / 26 / 4 | 4 / 3 / 4 | 22.3 / 12.8 / 2.7 |
| life 140, litter 1, wait 11, appetite 20 % | 6 | 0 | 24.2 / 52 | 17 / 43 / 7 | 3 / 4 / 4 | 20.8 / 12.5 / 4.0 |

No wild wolf is alive at day 240 in any of these 36 runs.

1. **No wolf lasts.** No variant has a wild breeding pair at day 240 on any world. The only wild wolves left at the end are
   lone females, on 2 of 6 worlds, with life 168 and appetite 20 %. On other worlds the wolves still alive are tamed town
   wolves, which do not count.
2. **Inside the limits little changes.** Longer lives, later adulthood and longer waits leave the peak at 13–16 and the
   wolves still starve (13–18 per world) once the prey near them are eaten.
3. **Eating less moves the deaths to the towns.** At appetite 20–25 % with single pups, starvation falls from 13.3 to 5–6
   per world, but fights kill 10–11 wolves per world instead of 5. The wolves live long enough to keep walking into town
   grounds, where the guards kill them (finding 2). Appetite 25 % with litters of 2 booms (peak 40, at most 65) and
   leaves no rabbits on any of the 6 worlds.
4. **Longer-lasting carcasses feed more wolves; they do not cut kills.** Nothing ties a wolf to its kill: it remembers
   the meal, but no rule reads that memory, so it drifts away and the next hungry wolf that passes eats the rest. A
   code read with a count over 3 worlds × 120 days found:
   - kills per wolf-year fall 27 % at 4 days and 33 % at 6 days;
   - but wolf-days rise 50–64 % and total kills rise 10 %.

   Over 240 days (2 worlds each) the peak rises to 22–25 and more wolves starve. Longer-lasting carcasses also stay
   rotting longer near herbivores, which can catch fever from them.
5. **The behaviour options make it worse.** With wolves kept out of town grounds, fights kill only 1–2 wolves per world
   instead of 5. Nothing else holds the wolves back:
   - The unchanged wolf peaks at 35 (at most 48). It leaves no rabbits on any world and no deer or sheep on 5 of 6, and
     44 wolves starve per world.
   - Single pups with a 140-day life keep the peak at 14 (at most 20). The wolves still eat the rabbits out on 5 of 6
     worlds and then starve (18 per world).
   - Longer-lasting carcasses raise the peak again: 42, or 18 with single pups.
   - Eating less (20–25 %) gives peaks of 22–24 (at most 52), and 12–13 wolves per world die in fights.

**Option B does not meet the acceptance on this map.** That holds inside the limits and outside them, with LR's
behaviour and with the behaviour options. No variant keeps a wild breeding pair to day 240 on any of 6 worlds, so none
went on to 20 worlds. The wolves die in one of three ways:
- inside the limits, they starve once the prey near them are eaten;
- when they eat less, the towns kill them;
- with the options, they boom and empty the map.

Even the smallest peak (14 wolves) ate the rabbits out. The prey on this map seem unable to carry that many wolves for
long. This is an estimate: it was not tested with fewer wolves at a fixed number. Nothing from the screening is kept.

## Decision for the owner
The owner chose B on 2026-12-09. It does not work on this map (section above). The remaining options are untested on
this problem.
- **A. Wolves arrive from outside the map.** When a map has no wild breeding pair, a pair walks in from the map edge (for
  example once a year in spring). Needs the owner's OK: the acceptance rules out animals from nothing. Cost: one task (a
  realism option with a saved timer, tests, a 20-world run). Wolves stay by construction, but each arrival repeats LR's
  boom and crash on the prey unless arrivals are rare and small.
- ~~B. Change the wolf's life history.~~ Screened above: no variant works.
- **C. Accept that wolves die out on long runs.** Wolves stay an early threat (days 0–100) that the towns wear down (finding
  2); PP closes as not met and K36 goes to KNOWN_ISSUES as known behaviour. Cost: none.
- **D. Feed the wolves from the prey side.** Rabbits and deer breed on more days of the year or in larger litters, or
  have refuges where wolves do not hunt, so the map carries a few wolves. Untested. It changes other species, which
  option B's screening ruled out, and every herbivore's numbers with them. Cost: a screen like option B's with
  `--species`, then a realism change.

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
