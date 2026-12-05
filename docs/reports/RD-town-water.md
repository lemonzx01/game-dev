# RD — Townsfolk dying of thirst

Measured with `Tests/WorldReport` (game opening, realism preset, 128×128 map, two towns, built-in species values).

## Before
- 30 days, seeds 1–10: 12 townsfolk died of thirst (seeds 8, 9, 10).
- 60 days, seeds 6–10: 29 townsfolk died of thirst.
- The problem predates RP: on the pre-RP build (8181cb2), seed 9 over 30 days already had 7 demon thirst deaths. The RP report said this had not been compared.

## Causes
1. **Stranded members did not walk back.** Water is searched only within 8 tiles. Farmers chased about 27 tiles out by wolves kept fleeing and resting. The only way home (Work, score 150) loses to resting and is not offered at all while a threat is visible; guards never had it.
2. **Inside the grounds was not safe either.** The grounds reach 10 tiles, water search 8. Remaining deaths happened 7–10 tiles from a town centre with the nearest water 10–12 away.
3. **A town could be founded dry** (seed 9: 12 tiles to water).

## Fixes (the walk home and the cooldown reset need Body on)
- **Walk home:** a town member more than 1 tile from the centre whose water or food search failed walks to the centre, scored like the need itself. Guards and juveniles included; traders on a trip excluded.
- **Arrival:** the failed-search cooldowns are cleared, so the member drinks or eats at once.
- **Town sites:** water within 6 tiles of the centre is preferred (bridge and WorldReport); a dry site is used only if the column has none.
- **Wolf thirst 90% → 60%.** Found while checking RP: moving the town changed seed 4, whose wolves then died, mostly of thirst.

Contributions were not isolated one by one. An early 30-day run with only the walk home (outside the grounds) went from 12 to 5 deaths; adding the town sites gave 0.

## After

60 days, seeds 1–10:

| Seed | Alive | Wolves | Starv % | Max share % | Townsfolk thirst deaths |
|---|---|---|---|---|---|
| 1 | 117 | 6 | 22.6 | 30.8 | 0 |
| 2 | 183 | 3 | **25.7** | 28.4 | 0 |
| 3 | 133 | 16 | 15.8 | 24.8 | 0 |
| 4 | 144 | 3 | 13.9 | 27.8 | 0 |
| 5 | 196 | 4 | 20.2 | 38.3 | 0 |
| 6 | 216 | 3 | 14.2 | 45.8 | 0 |
| 7 | 117 | 6 | 7.0 | 30.8 | 0 |
| 8 | 195 | 3 | 8.4 | 24.1 | 0 |
| 9 | 121 | 17 | 18.2 | 28.9 | 0 |
| 10 | 107 | 2 | 24.8 | 32.7 | 0 |

- Wolves and every other species alive on 10/10; no species above 50%; starvation under 25% on 9/10 (average 17.1%).
- 30 days, seeds 1–10: 0 townsfolk thirst deaths; starvation average 17.0%, under 25% on **7/10** (seeds 1, 2, 5: 29.4, 31.8, 33.3%). After RP it was 8/10, so this one figure is slightly worse.

## Still open
- Rabbits, deer and sheep still starve or die of thirst; winter die-offs where wolves are few.
- An unrelated failed Work or Read path blocks the walk home for up to 60 ticks (shared cooldown). Kept: ignoring it would retry an unreachable route every tick.
- A dry fallback town still has no water at its centre.
- A guard walking home is not interrupted by a town alarm raised by another guard until its next decision.
- Trades are still 0 (R5).
