# FIX-R4 — The way home

Follows the R4 trace: two villagers froze 18 tiles from home with an idle wolf in between.

## Rules (only with Body on)

- **Sleep walks home from any distance** (long path search when home is beyond perception or there is remembered danger).
- **A predator that is not after you pins nobody:** one that does not hunt people, is not targeting this person, is not a strong
  threat and is more than 4 tiles off is remembered but not fled. A dragon is still feared at any distance.
- **Walks home go round remembered danger** (bed, return to the centre, going indoors): cells within 5 tiles of it and closer
  to it than both ends of the walk are avoided; with no such way, the plain route. A new sighting on the way plans again.
- **Badly hurt and cold goes indoors** (health under 50%, below the species cold limit, own built house, no pressing need),
  then rests there.
- **A worn-out defender drops a fight not yet joined** (badly hurt, or hunger/thirst past 65%, and not adjacent to the foe). It takes refuge instead during an alarm,
  and others no longer count it as help when judging whether the town can win.

Nothing new is saved and the state schema stays 23; a game saved before this change loads and then behaves by these rules.

## Measured (Tests/WorldReport, 60 days, same machine)

| | before (R4), seeds 1–20 | after, seeds 1–20 |
|---|---|---|
| Townsfolk exposure deaths | 2 | 0 |
| Townsfolk dehydration deaths | 1 | 0 |
| Starvation share of all deaths, average | 14.5% | 14.2% |
| Seeds under 25% starvation | 18/20 | 17/20 |
| All species alive | 20/20 | 20/20 |

- An intermediate version without the last rule killed three townsfolk on seed 14: guards held on to a wolf across water,
  about 14 tiles from their town, until they died of thirst or cold. Their defence code is older than this task.
- Step time, seed 5, 30 days, three runs (before the last two small fixes): mean 0.106 ms against 0.093–0.102 before; worst daily p99 under 1 ms in both.

## Verification

- 173/173 test groups; `Tests/Simulation.Tests/FixR4Tests.cs` has 8 scenarios. The rules and the two review fixes were broken
  on purpose and caught.
- Six Godot acceptances pass. Save/load: copies reloaded every 29 ticks, 4 worlds × 55 days (17,872 round trips), no divergence.
- Two adversarial review rounds, one real defect each, both fixed: the plain-route fallback could be left with too few path
  nodes (a detour now only uses what the tick has beyond one full plain search); a worn fighter wandered during an alarm.
- Not changed: only the nearest feared creature is considered, so a harmless one can hide a farther dangerous one; a worn
  lone guard raises no alarm for a foe it would otherwise fight; a worn caster stops casting at range.

## Limits

- Day work outdoors in winter is unchanged: there is no general "too cold, go inside".
- The long search is limited to 2,000 nodes (and with a per-tick path budget of 2,000 or less there is no detour at all); a very winding way home can still fail and the villager sleeps in place.
- A harmless predator can be walked up to within 4 tiles between two decisions (every 10 ticks).
- A brave villager can still stand "defending" against a foe behind an obstacle until worn out.
