# PP — predator–prey balance: acceptance not met (Claude Code, 2026-12-09)

**Outcome: acceptance not met; closed by the owner's decision C (2026-12-09, section "Decision"): option A taken out
and the wolves' die-out recorded as known behaviour (K36 at integration).** No variant tried keeps a wild wolf
population to day 240. The behaviour options and caps (first sections) and about 20 wolf life histories (option B) leave
no wild pair on any world. Option A, built and tested on this branch and then reverted, had a pair of wolves walk in at
the map edge each year once none was left: a pair was alive at day 240 on 8 of 20 worlds, nearly always that year's
arrival or its pups, and the visits cost the towns' sheep (−35 per world, t −3.9). Screens without deer and rabbit
taming, with a prey check and on one larger map with the same towns all lose their wolves too. On most worlds the
founders boom, eat the wild prey down within one or two breeding seasons and starve; on the rest (9 of 20 LR worlds) they
never pass 13 and still die out while prey they do not reach is alive (22–74 deer, mostly tamed herds near the towns).
Kept on the branch: the wild-wolf measures in WorldReport and this report.

## Problem
LR report findings 3 and 7 (K36 at integration): on long runs (realism preset, WorldReport opening: 128 × 128 map, 120
animals including 6 wolves, 3 female and 3 male, two towns of 10) the wolves eat the prey within reach and then starve;
every one of 20 worlds loses its wolves by about day 70–140 (measured here on LR: every wolf, tamed ones included, is
gone between day 71 and day 141). Wolves and prey breed only in spring and summer.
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

| | wild breeding pair at day 230 | wild wolf peak (10-day samples), mean / max | wild wolves gone by (median day) | deer / sheep / rabbits per world, day 230 | worlds without deer / sheep / rabbits | prey eaten / starved per world | wild wolf deaths per world: starved / killed by townsfolk / old age / thirst |
|---|---|---|---|---|---|---|---|
| LR (options off) | 0 of 20 | 14.1 / 22 | 100 | 56 / 124 / 15 | 4 / 2 / 6 | 174 / 13.7 | 14.0 / 8.2 / 3.1 / 1.3 |
| options, no limit | 0 of 19 | 32.3 / 46 | 100 | 12 / 7 / 3 | 15 / 15 / 15 | 221 / 1.1 | 43.2 / 2.7 / 2.5 / 1.5 |
| cap 10 | 0 of 20 | 9.9 / 10 | 135 | 36 / 52 / 6 | 5 / 8 / 10 | 204 / 16.1 | 3.2 / 1.6 / 6.2 / 0.6 |
| cap 10, adults not tamed | 0 of 20 | 9.9 / 10 | 100 | 37 / 59 / 7 | 5 / 7 / 8 | 196 / 14.3 | 3.5 / 1.4 / 8.2 / 0.5 |
| cap 10, litter 3 | 0 of 20 | 9.2 / 10 | 100 | 48 / 69 / 12 | 5 / 2 / 7 | 191 / 12.5 | 2.2 / 1.7 / 6.0 / 0.3 |
| cap 10, adults not tamed, litter 3 | 0 of 20 | 9.1 / 10 | 90 | 46 / 62 / 8 | 2 / 6 / 9 | 193 / 12.4 | 2.8 / 1.2 / 8.6 / 0.3 |
| cap 10, adults not tamed, founders' ages spread over 40 days | 0 of 20 | 9.8 / 10 | 130 | 25 / 36 / 7 | 7 / 10 / 12 | 206 / 8.0 | 6.0 / 2.2 / 10.2 / 0.3 |
| 2 litters a year | 0 of 20 | 11.8 / 17 | 105 | 33 / 55 / 6 | 5 / 6 / 12 | 210 / 10.7 | 5.0 / 1.2 / 6.7 / 0.7 |

The peaks above come from the harness's 10-day samples; WorldReport's daily count gives LR 16.1 / 24 on the same worlds
(Option A tables).

Screening runs on 6 worlds: caps of 6–16 and mates that follow or seek each other left no wolf alive at the end on any
world in the 12 screens that ran 240 days. Territories of 24–40 tiles and elders exempt from the cap ran 120 days only
(wolves of any kind, tamed included, alive on 2–5 of 6 worlds at day 110) and were not taken further. Spread founder ages
looked best at 120 days (4–5 of 6 worlds) and failed on 20 worlds (table).

## Findings
1. **The harness agrees with LR.** With every switch off it ends with no wild wolves anywhere, deer gone on 4 worlds and
   rabbits on 6, as the LR report found at day 240 (sheep: 2 worlds at day 230, LR 3 at day 240). On LR the wild wolves
   peak at 11–24 (16.1 on average) and every wolf, tamed ones included, is gone between day 71 and day 141; deer die
   out later on 4 worlds (days 156–218) and rabbits on 6 (days 80–192), all after the last wolf except the rabbits of
   seed 10 (day 80; its last wolf died on day 98).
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
   turn elder (elder females do not conceive; elder males can still father pups): wild adults on 20 worlds fall from 105
   to 38 and worlds with a wild breeding pair from 18 to 7. The few young adults do not rebuild before the end (median
   day 90–135 across the capped variants). Births by year on 20 worlds: LR 206, 201, 135, 25, 2; cap 10: 86, 49, 73, 43,
   20, 6.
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
- Default options, save/load, step time: unchanged by these variants, none of which was kept (option A: section
  "Acceptance (A)").

## Kept
`Tests/WorldReport/Program.cs`: the SUMMARY line gains `wildWolves`, `wildWolfPeak`, `wildAdultFemales`,
`wildAdultMales` and `wolvesTamed`. A wolf counts as tamed from its `AnimalTamed` event or when it is born to a tamed
mother (raised tame); tame status never ends, so the events are exact. Its wild count matches the harness's own on seeds
4 and 6 (8 and 7 wild wolves at days 20 and 10, both with tamed wolves alive). Option A's own SUMMARY fields
(`wolfArrivals`, `wolfArrivalDays`, `arrivedAlive`, `pupsOfArrivals`) went out with it.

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

## Option A: wolves arrive at the map edge (built 2026-12-09, then taken out)
The owner chose A after B failed. It was built in 85dd70c and reverted in e33afad when the owner chose C (section
"Decision"); `git show 85dd70c` has the code and its tests. The rule as built (`Simulation/SimulationWorld.Arrivals.cs`, `BodyConfig.ArrivalSpecies`, which
the realism preset sets to the wolf when the species table has a breeding, wild wolf):
- When: at the first tick of each year (the start of spring and of the breeding season), if no wild adult pair of the
  species is left: no live Adult female together with an Adult male, neither tamed nor in a town.
- Where: one edge tile of grass or forest on the largest connected land area, more than town radius + perception (18
  tiles) from every town centre and more than perception (8) from every live wolf. A stateless hash of (seed, year) picks
  the tile, so nothing is saved and no random stream moves. Nothing arrives without such a tile or room for two under the
  entity cap.
- Who: a female and then a male, made like God spawns (fresh adults, full vitals, wild, no parents). Each emits
  `EntityArrived` (208), critical and kept in the durable history like births; the game's event feed shows it.
- State schema 32: the option is part of the canonical options bytes.

### Results (20 worlds × 240 days, paired by seed against LR)
| | LR | A | A − LR (t) |
|---|---|---|---|
| worlds with a wild breeding pair at day 240 | 0 | 8 | |
| wild wolves at day 240, mean | 0.0 | 1.9 | +1.9 (+6.1) |
| wild wolf peak, mean / min / max | 16.1 / 11 / 24 | 16.1 / 11 / 24 | |
| deer at day 240 | 59.5 | 46.5 | −12.9 (−1.1) |
| sheep at day 240 | 131.2 | 96.2 | −35.0 (−3.9) |
| rabbits at day 240 | 19.2 | 12.1 | −7.1 (−1.8) |
| worlds without deer / sheep / rabbits | 4 / 3 / 6 | 2 / 4 / 8 | |
| starvation deaths (wolves among them) | 38.5 (19.2) | 50.3 (31.2) | +11.8 (+3.7) |
| herbivores starved | 13.7 | 14.9 | +1.2 (+0.5) |
| killed by predators | 173.9 | 221.2 | +47.3 (+10.1) |
| wolves killed in fights | 8.2 | 17.2 | |
| wolves born | 28.4 | 41.6 | |
| people at day 240 | 258.8 | 263.2 | +4.4 (+1.8) |

A pair arrived in nearly every year once the founders were gone: 3 to 7 pairs per world, the first on day 56 (3 worlds),
84 (11), 112 (5) or 140 (1); 14 worlds had an arrival in every year after their first. Each pair breeds once in its
first spring (about two pups). The mother usually starves within days of the birth (a litter of two costs her half of
her hunger range); the male and the pups follow or wander alone. On seeds 1 and 3, traced wolf by wolf, the first pair
and its pups were all dead 4 to 16 days after arriving. 7 of the 8 worlds with a pair at day 240 had a pair arrive on day
224, 16 days before the end; the eighth, seed 18, still had a wild pair at the start of the last year, so none arrived
(seed 2 also had no arrival on day 224 but had lost its pair by day 240). On 5 of those 7 worlds at most one arrived wolf
is alive at day 240 (on seed 7 none), so the pair includes wolves born on the map, most likely the arrival's pups (adult
8 days after a birth around day 227). So A keeps wolves on the map as a yearly visit, not as a population, and the
visits cost the towns' sheep (−35 per world, t −3.9); rabbits end lower (−7, t −1.8) and are gone on 2 more worlds,
deer on 2 fewer.

### Where the prey is when the arrivals come
A trace of 8 worlds counted the prey every week by place (inside or outside town grounds) and by tame state (tamed by a
townsperson, from `AnimalTamed`; their young are born wild):

| seed | day | deer: all / tamed / outside towns / wild outside | rabbits: same | sheep: all / outside |
|---|---|---|---|---|
| 1 | 7 | 30 / 12 / 20 / 18 | 82 / 20 / 62 / 62 | 36 / 4 |
| 1 | 56 | 24 / 24 / 2 / 0 | 15 / 14 / 2 / 1 | 7 / 3 |
| 1 | 84 | 22 / 21 / 1 / 1 | 2 / 2 / 0 / 0 | 1 / 1 |
| 3 | 84 | 38 / 35 / 8 / 3 | 13 / 13 / 2 / 0 | 53 / 25 |
| 6 | 84 | 30 / 27 / 11 / 3 | 35 / 26 / 18 / 9 | 98 / 71 |
| 8 | 140 | 85 / 85 / 40 / 0 | 30 / 30 / 17 / 0 | 48 / 41 |

- The towns tame deer and rabbits fast. By day 7, 4–13 of 28–35 deer and 15–38 of 58–82 rabbits are tamed. By day 56,
  77–100 % of the living deer are tamed on all 8 worlds.
- At the first arrival (day 56 or 84) the wild deer outside town grounds number 0–7 per world, the wild rabbits 0–18
  (none on five of the seven worlds). Seed 5, where the founders lasted to day 140, is the one world with 9–23 wild deer
  outside towns.
- What is left to hunt outside town grounds are the tamed herds and the sheep that graze within 18 tiles of a town (the
  town radius 10, plus LR's 8 for a hungry animal). An arrival lands more than 18 tiles from any town, at the map edge.
  Seed 1's first pair arrived 53 tiles from the nearest deer, with none within 32. Neither wolf made a hunt before
  starving, the female 4 days and the male 7 days after arriving. Pairs that reach the herds meet the towns' defenders:
  17.2 wolves per world were killed in fights, against 8.2.
- No arrival came before day 56 (the rule can first fire on day 28), so days 1–55 run exactly as on LR (days 1–83 on
  the 17 worlds whose first pair came later). On LR too, then, the wild prey is mostly gone before the wolves die out.

So the arrivals land far from most of the prey that is left: by then most surviving deer and rabbits are town herds, and
the founders have eaten much of the wild rest. Most traced pairs still made a few kills (11 of the 17 that arrived on
days 56–112), but 8 of the 17 mothers starved 4 days after arriving, a day after their litter, and 11 of the 34 arrived
wolves died in fights. Taming is not the cause on its own: without it as many wolves starve with arrivals (32 per world,
against 31 with A; screens below). The screens test whether a map without deer and rabbit taming, a prey check or a
larger map would hold wolves.

### Screens: no deer and rabbit taming, a prey check, a larger map
Scratch builds (no code kept), each paired by seed against LR, t in brackets:
- **No deer and rabbit taming**: deer and rabbits cannot be tamed (`tameTrust` 0 in a species file that differs from
  `Data/species.json` in nothing else; a 20-day run with `Data/species.json` itself matches the built-in table
  exactly), without arrivals and with A's. Wolves can still be tamed, and sheep stay town herds. Seeds 1–20.
- **Prey check**: A's rule, except that a pair arrives only while at least 8 wild deer or rabbits (untamed, outside town
  grounds) are alive. Seeds 1–20.
- **A larger map**: 256 × 256 (four times the area) with 480 animals, the opening's overall density, and the same two
  towns of 10, without and with arrivals. The opening places 29 wolves (15 females, 14 males), 4.8 times the small map's
  6 against about 4 times the prey. Seeds 1–8, a screen: the outcome was plain by then.

| | LR | A | no taming | no taming, arrivals | prey check |
|---|---|---|---|---|---|
| worlds | 20 | 20 | 20 | 20 | 20 |
| worlds with a wild breeding pair at day 240 | 0 | 8 | 0 | 6 | 3 |
| … of them with a pair that arrived on day 224 | 0 | 7 | 0 | 5 | 2 |
| wild wolves at day 240, mean | 0.0 | 1.9 | 0.0 | 2.0 | 0.7 |
| wild wolf peak, mean / max | 16.1 / 24 | 16.1 / 24 | 20.6 / 37 | 20.6 / 37 | 16.1 / 24 |
| worlds with an arrival / pairs arrived per world | 0 / 0.0 | 20 / 5.5 | 0 / 0.0 | 20 / 5.0 | 10 / 1.7 |
| deer / sheep / rabbits at day 240 | 59.5 / 131.2 / 19.2 | 46.5 / 96.2 / 12.1 | 61.0 / 145.8 / 23.1 | 25.2 / 105.2 / 6.0 | 45.7 / 120.1 / 13.1 |
| worlds without deer / sheep / rabbits | 4 / 3 / 6 | 2 / 4 / 8 | 12 / 2 / 11 | 14 / 3 / 13 | 4 / 4 / 7 |
| wolves starved | 19.2 | 31.2 | 21.2 | 32.1 | 22.7 |
| all starvation deaths | 38.5 | 50.3 | 29.8 | 40.5 | 42.9 |
| deer / sheep / rabbits killed by predators | 45.7 / 51.0 / 77.2 | 57.5 / 82.3 / 81.3 | 59.9 / 50.9 / 111.2 | 73.5 / 78.0 / 119.2 | 53.4 / 57.9 / 80.3 |
| wolves killed in fights | 8.2 | 17.2 | 8.8 | 15.9 | 10.9 |
| wolves born | 28.4 | 41.6 | 31.8 | 43.8 | 32.6 |
| people at day 240 | 258.8 | 263.2 | 266.5 | 266.2 | 262.3 |

On the 256 map (per world; four times the animals of the table above):

| | 256 map | 256 map, arrivals |
|---|---|---|
| worlds | 8 | 8 |
| worlds with a wild breeding pair at day 240 | 0 | 0 |
| … of them with a pair that arrived on day 224 | 0 | 0 |
| wild wolves at day 240, mean | 0.0 | 0.9 |
| wild wolf peak, mean / max | 85.6 / 110 | 85.6 / 110 |
| worlds with an arrival / pairs arrived per world | 0 / 0.0 | 8 / 5.8 |
| deer / sheep / rabbits at day 240 | 31.8 / 120.4 / 7.4 | 25.0 / 109.0 / 4.0 |
| worlds without deer / sheep / rabbits | 3 / 2 / 4 | 3 / 2 / 5 |
| wolves starved | 125.6 | 144.9 |
| all starvation deaths | 160.6 | 179.2 |
| deer / sheep / rabbits killed by predators | 166.8 / 105.6 / 344.8 | 167.9 / 115.5 / 344.8 |
| wolves killed in fights | 13.0 | 14.2 |
| wolves born | 124.6 | 135.8 |
| people at day 240 | 212.4 | 222.0 |

The course of the wolves and their prey, mean of the living animals on seeds 1–8 (all wolves, tamed ones included):

| day | 1 | 10 | 20 | 30 | 40 | 50 | 60 | 80 | 100 | 120 | 160 | 200 | 240 |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| wolves, 128 map | 6 | 11 | 11 | 9 | 10 | 10 | 8 | 4 | 2 | 1 | 0 | 0 | 0 |
| wolves, 256 map | 29 | 58 | 66 | 57 | 76 | 58 | 35 | 6 | 1 | 0 | 0 | 0 | 0 |
| deer, 128 map | 27 | 30 | 34 | 28 | 36 | 40 | 35 | 33 | 36 | 34 | 40 | 50 | 60 |
| deer, 256 map | 106 | 116 | 106 | 60 | 50 | 41 | 26 | 23 | 29 | 29 | 28 | 32 | 32 |
| rabbits, 128 map | 57 | 78 | 79 | 68 | 77 | 46 | 29 | 25 | 26 | 19 | 21 | 18 | 22 |
| rabbits, 256 map | 225 | 274 | 229 | 132 | 101 | 45 | 20 | 12 | 11 | 8 | 8 | 7 | 7 |

1. **Taming shelters the prey; it is not what starves the wolves.** Without taming the founders peak higher (20.6 against
   16.1 wild wolves), eat more deer and rabbits (+14 and +34 per world, t +2.5 and +5.0) and still die out on every
   world. Deer are then gone on 12 worlds and rabbits on 11 (LR 4 and 6). On LR most of the deer that survive are tamed
   herds near the towns (77–100 % of the living deer by day 56 on the 8 traced worlds), where wolves meet the towns'
   defenders.
2. **With wild prey left, the arrivals eat much of it.** Against no taming alone, deer end 36 lower per world (t −2.4),
   sheep 41 (t −4.7) and rabbits 17 (t −2.0), and deer and rabbits are each gone on 2 more worlds (14 and 13, against 12
   and 11); as many wolves starve as with A (32 per world). Of the 6 worlds with a pair at day 240, 5 owe it to a pair
   that arrived on day 224.
3. **A prey check removes most of A's sheep cost and starved wolves, but not its deer or rabbit cost.** Pairs arrive on
   10 of 20 worlds (34 pairs, 3.4 on each of them, against 5.5 on every world with A); on the other 10 the towns had
   tamed or the founders had eaten nearly all the wild deer and rabbits. Against A it keeps 24 more sheep per world
   (t +3.2) and starves 9 fewer wolves (t −6.1); deer and rabbits end as with A (45.7 deer against A's 46.5; rabbits
   gone on 7 worlds, LR 6). Against LR, deer, sheep and rabbits end lower but not clearly so (−14, −11 and −6 per
   world, t −1.3 to −1.9), starvation is still higher (+4.4 per world, t +2.6, most of it wolves), and a pair is alive
   at day 240 on 3 worlds, 2 of them owing it to that year's arrival.
4. **A larger map with the same two towns also loses its wolves.** On the 256 map the 29 founders reach 66–110 wild
   wolves (86 on average) between days 34 and 45, eat the rabbits from about 270 to 20 by day 60, and every wolf is
   dead between days 70 and 133; arrivals bring a pair back each year and no world has a pair at day 240 (8 seeds). The
   wolves follow the small map's course (6 founders reach 16 wild wolves on average, 11 to 24, and every wolf is gone
   between days 71 and 141) at about five times the scale, but the prey crash deeper (deer end at 30 % of the opening, against
   224 % on the 128 map). It does not test size alone: the towns, the 120 sheep on the farm rings around them and the
   wolf share (29 founders, one per 16 prey against one per 19) did not scale.

So none of the variants tried lets wolves last. On most worlds the founders and their first litters eat the wild prey
down within one or two breeding seasons and then starve; on the rest they never pass 13 and die out with prey still
alive but out of their reach. Deer and rabbit taming does not decide whether wolves last; it decides where the surviving
prey lives and on how many worlds deer survive (gone on 4 worlds with taming, 12 without), though not how many deer
there are at day 240 (59.5 and 61.0 per world). The two arrival rules tried bring wolves back but do not keep them. For
scale: a wild wolf pack holds a territory of tens to hundreds of square kilometres, while at the art's scale (a cell is
about 6 m) the 128 × 128 map is about 0.6 km² and the 256 map about 2.4 km². On land this size real wolves would be
passing visitors, not residents.

### Acceptance (A)
- Wild pair at day 240 on at least 15 of 20 worlds: **not met**, 8 (7 of them with a pair arriving on day 224).
- Peak bounded: **not met**, as on LR (mean 16.1, max 24 against the opening's 6, followed by the founders' crash);
  arrivals do not raise it.
- Deer and rabbits extinct on no more worlds than LR (4 and 6): deer met (2); **rabbits not met** (8).
- Sheep alive and starvation not worse: **not met**. Sheep −35 per world (t −3.9); starvation +11.8 (t +3.7), all of it
  wolves.
- No animals from nothing: the exception the owner agreed to.
- Default options unchanged: met. The golden hash moved only with the schema (32). Save and load across an arrival
  continue identically (tested).
- Step time: met; the rule costs nothing measurable. It runs once per in-game year (a scan of the animals and, when it
  fires, of the map). Timed one run at a time on seed 1, whose worlds stay identical until the first arrival on day 84:
  one build with the rule switched off and on, four rounds each in alternating order, took 0.0778 and 0.0760 ms per step
  over days 1–83 (−2.4 %, t −1.8). Between separate builds, three rounds each: LR's ran at 0.0772 over those days and
  A's at 0.0802 (+3.9 %), and at 0.147 and 0.156 over 120 days (+6 %, with A's extra wolves after day 84); A's code
  built a second time ran at 0.076–0.079, so a few per cent between builds is noise here.

### Code review
A review in three lenses (determinism, behaviour, tests), with one skeptic per finding, confirmed these, all fixed:
- the validation test used an empty species table, so two of its cases never reached the checks they named;
- the preset made world construction fail for a species table without a breeding wolf;
- a domestic species passed as an arrival;
- the test spawn helper took the first command outcome of the tick, the town's, not the wolf's;
- missing tests: the grass or forest rule apart from passability, a lone male, a juvenile pair, a second year, the seed
  and the year as hash inputs, and the entity cap beside a live wolf.

Each of 10 mutations of the rule makes a PP test fail. The mutations: the terrain check, the cap, the pair rule, the
stage rule, the two hash inputs, three of the four validation reasons (domestic, not breeding, a people; not the
missing species) and the preset's table check. Rejected as intended
behaviour: elders do not count toward a pair, although an elder male can still father pups; arrivals on maps that never
had wolves; no prey check (the approved rule has none; the screens above try one).

## Decision
**The owner chose C (2026-12-09)**, answering "เอาที่นายแนะนำอะ" (go with what you recommend). Option A was reverted
on this branch (e33afad): Simulation, Game and Simulation.Tests are again identical to LR (`feat/LR-longrun` 498eb2a),
the state schema is LR's 30 and the golden hash LR's `BE7EB41E…`. K36 (below) goes to KNOWN_ISSUES at integration.

The question as it was put: option A was built on this branch (85dd70c) and does not meet the acceptance, and neither
does the one variant screened, A with a prey check. With or without deer and rabbit taming and on one larger map with
the same towns, the founders have no breeding pair left by the first arrival, and the arrivals starve or are killed
within weeks. Rules that land the pair nearer the prey, at another time of year or in larger groups were not tried. The
choices:
- **C. Close PP and take A out (recommended; chosen).** Revert A on this branch; keep the WorldReport wild-wolf measures
  and this report; at integration K36 goes to KNOWN_ISSUES as known behaviour (the founding wild wolves peak at 11–24
  and every wolf, tamed ones included, is gone between about day 70 and day 140; the prey that remain are mostly the
  towns' tamed herds, which on some worlds still die out later: on LR deer on 4 and rabbits on 6 of 20 worlds, all but
  one of them after the last wolf). Cost: one revert commit,
  which also returns the state schema and the golden hash to LR's. Wolves stay an early threat that hunger and the towns
  wear down, and no animal appears from nothing (the acceptance's rule; GAME_DESIGN §8 says the same of prey).
- **Keep A with the prey check.** Wolves come back only to maps that still have wild prey (10 of 20 worlds, 34 pairs in
  240 days, 3.4 on each of them) and are gone again within weeks: a pair at day 240 on 3 worlds. It keeps 24 more sheep
  per world than A and starves 9 fewer wolves, but against LR it still misses two more acceptance bars: starvation +4.4
  per world (t +2.6, mostly wolves) and rabbits gone on 7 worlds (LR 6). Deer and rabbits end about as low as with A
  (−14 and −6 per world against LR, t −1.3 and −1.7), sheep 11 lower (t −1.9), and predators kill 18 more prey per
  world (t +3.2). Keeping it means rewording the first bullet to "wolves return while wild prey remains" and waiving the
  rabbit and starvation bars. Cost: the check in the rule, its tests and a 20-world run.
- **Keep A as built.** Not recommended: sheep −35 per world (t −3.9), rabbits gone on 8 worlds (LR 6), 12 more starved
  wolves per world, and the pair at day 240 is nearly always that year's arrival or its pups (on 5 of those 7 worlds at
  most one arrived wolf is still alive; on seed 7 none).
- **A new task: wolves in packs that hold territories.** Real wolves keep their own numbers down: a pack defends a
  territory and usually only its leading pair breeds, so a region holds a few packs, not a boom. A model of packs, home
  ranges and dispersing young (GAME_DESIGN §8 gives animals a habitat) might hold wolves on a large enough map. It is a
  design task of its own, not a tuning of this one, and untested: the first screens here tried territories of 24–40
  tiles for 120 days only. Capping numbers alone did not work here (a cap of 10 or 2 wild litters a year kept no wild
  pair on any of 20 worlds), so a pack model would also have to keep renewing its breeders.
- **D. Feed the wolves from the prey side** (offered last round, not chosen, still untested). Deer and rabbits breed on
  more days or in larger litters, or have refuges, so the map carries a few wolves. It changes every herbivore's
  numbers. Cost: a `--species` screen like option B's, then a realism change. A caution from the screens: with more
  wild prey within reach (no taming) the founders only peaked higher (20.6 against 16.1) and still died out on all 20
  worlds.

K36 for `docs/KNOWN_ISSUES.md`, section "Gameplay / simulation", at integration (one table row):
```
| K36 | M | Wild wolves die out on long runs (realism preset): the founding wild wolves peak at 11–24, and every wolf, tamed ones included, is gone between about day 70 and day 140 on all 20 measured worlds; the prey that remain are mostly the towns' tamed herds, which on some worlds still die out later (by day 240 deer on 4 and rabbits on 6 of 20 worlds, all but one of them after the last wolf). Wolves stay an early threat that hunger and the towns wear down; no animal appears from nothing. | PP closed without meeting its acceptance (owner decision C, 2026-12-09): behaviour options, caps, about 20 wolf life histories (B) and edge arrivals (A, reverted) all failed; `docs/reports/PP-predator-prey.md`. Untried: packs that hold territories; feeding the wolves from the prey side (D). |
```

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
After the revert (e33afad): Simulation.Tests 248/248, as on LR; the golden hash is LR's (schema 30, `BE7EB41E…`, and
`Headless 42 100` prints the pinned line); the Game solution builds with 0 warnings; the 7 Godot acceptance scenes pass;
WorldReport builds with 0 errors (its one warning, `WolfTrace.huntsVsPeople` unused, predates this branch).
With option A in (85dd70c): Simulation.Tests 259/259, 11 of them PP groups; schema 32, golden `03C13369…`; each of 10
mutations of the arrival rule failed a PP test (section "Option A"); the 7 Godot acceptance scenes passed.
