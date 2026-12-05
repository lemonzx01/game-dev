# R4 — Weather, cold and shelter

## Rules (on in the game's realism preset; `WeatherConfig.Enabled = false` keeps them off)

- **Weather:** one per day (clear, rain, snow, drought), a pure function of world seed and day; nothing is saved. Rain or snow
  on 20–40% of days by season (snow when the season is below 2 °C); drought in 3-day summer blocks (15%).
- **Temperature:** season + daily swing + terrain, then rain −2, snow −4, drought +4. The HUD shows the weather beside the
  temperature and the event feed announces changes.
- **Cold:** every 100 ticks (one game hour) a creature below its species limit and not sheltered loses 0.8% health per degree
  below (at most 15), half that while fed (hunger under 50%), and burns 0.5% more food. Death is recorded as `Exposure`.
- **Limits (°C):** Human 0, Demon 0, Rabbit −10, Deer −12, Sheep −14, Wolf −16, Dragon −40 (`coldLimit` in species data).
- **Shelter:** townsfolk standing on their own built house; animals on forest tiles. Forest does not shelter people.
- **Heat:** above 28 °C thirst rises 0.8% per game hour.
- **Plants and crops:** rain 130% growth, drought 40%. Snow cover chills creatures but does not lower the temperature used for
  the growth threshold.

## Measured (Tests/WorldReport, seeds 1–10, same machine)

| | before, 30 d | R4, 30 d | before, 60 d | R4, 60 d |
|---|---|---|---|---|
| Starvation share of all deaths (average) | 18.8% | 18.4% | 16.0% | 16.6% |
| Seeds under 25% starvation | 6/10 | 6/10 | 8/10 | 8/10 |
| All species alive | 10/10 | 10/10 | 10/10 | 10/10 |
| Townsfolk thirst deaths | 0 | 0 | 0 | 0 |

- 60 days: towns 31–40 people. Exposure deaths over 10 worlds: 8 rabbits and 2 humans.
- Both humans (seed 6) were traced: a wolf stayed between them and their town for about three days, 18 tiles out; they kept
  fleeing without going round it and froze. Neither was a guard.
- First version lowered the growth threshold temperature on snowy days too: starvation share rose to 22.4% (5/10 seeds
  under 25%). Variants without cold hunger (22.1%) or drought (21.6%) barely moved it; without the snowfall offset it was
  16.5%. Hence the snow-cover rule.
- Step time over 30 days, seeds 1 and 5: mean 0.074 / 0.090 ms against 0.073 / 0.096 ms before.

## Verification

- 165/165 test groups, 8 of them new (`Tests/Simulation.Tests/R4Tests.cs`). Eight deliberate code breakages were each caught
  (one only after adding a temperature assertion).
- Six Godot acceptances pass.
- Save/load: lockstep copies reloaded every 29 ticks over 4 worlds × 30 days (9,600 round trips), no divergence.
- Adversarial review (two reviewers: state/determinism, behaviour): no findings.

## Limits

- Nobody seeks shelter on purpose. Townsfolk are sheltered only when they happen to be at home (sleeping, resting, refuge);
  members more than 8 tiles away sleep outside (K12), and a town without timber has no roofs.
- Animals do not move to forest because of cold.
- Guards on night watch and injured people resting where they stand are outdoors. On a winter night a fed person loses health
  faster than waking regeneration restores it (not measured as a cause of death).
- A villager cut off from home by a predator stays out in the cold.
- Weather has no visuals (no rain or snow drawn), and does not change water sources or movement.
- Values are provisional balance numbers.
