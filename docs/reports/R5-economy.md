# R5 — Economy and migration

## Rules (`EconomyConfig`; off by default, on in the realism preset)

- **Spoilage:** 2% of stored food a day (a remainder is saved, so small stores lose it too). Event `FoodSpoiled`. Wood does not spoil.
- **Prices:** a town's price is the base price scaled by target over stock, between 50% and 300%. Trade is paid at the buyer's
  price on arrival. Prices are derived, not saved.
- **Migration:** a store holding less than one unit a member for 2 days in a row sends up to 3 hungry adults a day to a
  better-fed town of the **same faction** that they can walk to. Young children go with their mother (with their father if the
  mother is not in the town). Traders, carriers and builders finish first; with housing on a pregnant member stays until the
  birth. Tamed animals stay with the town that tamed them.
- **Ruins:** a town whose last member dies or leaves is abandoned (durable milestone). It takes no newcomers, trades nothing
  and grows no crops; houses and stores remain. A town that never had members is not a ruin.

State schema 24 (older saves are rejected, as before).

## Measured (Tests/WorldReport, 20 worlds × 60 days, realism preset)

| | before (FIX-R4) | after R5 |
|---|---|---|
| Starvation share of all deaths, average | 14.2% | 14.4% |
| Seeds under 25% starvation | 17/20 | 17/20 |
| All species alive | 20/20 | 20/20 |
| Townsfolk starvation, thirst or exposure deaths | 0 | 0 |
| Food stored per town at day 60 (seeds 1–10 before, 1–20 after) | about 2,300–4,000 | about 1,200–2,200 |

- **Migration and ruins never happen in the default game:** it has one human and one demon town.
- Trade stays rare (0–5 sales in 60 days): a town buys only when under its target, and stores are far above it.

## Verification

- 184/184 test groups; `Tests/Simulation.Tests/R5Tests.cs` has 11 scenarios. Rules and review fixes were broken on purpose
  and caught.
- Temporary fuzz (not kept): 6 worlds × 10 days, 3–4 human towns, stores emptied daily: 56 migrations, 2,358 save/load
  copies, no divergence or rejected save; every migrant older than one tick was inside the new town at the end.
- Save/load sweep: 4 worlds × 55 days (17,872 round trips), no divergence. All 6 Godot acceptances pass.
- Step time, seed 5, 30 days, four runs side by side with the build before R5: mean 0.129–0.137 ms against 0.135–0.140; no
  regression. With four lean towns (temporary harness, 4 seeds × 10 days) the day tick took at most 0.81 ms.
- The batch, sweep and acceptances ran before the daily way-check cap, which only acts during migration (never in these worlds).
- With migration on, the rule that only members inside the town grounds become guards applies to everyone.
- Adversarial review: four defects, all fixed: a migrant mid-book made a save that did not load; a migrant on the road could
  be made guard of the new town and never walk there; a pregnant migrant lost her house and the birth failed; a tamed animal
  sent along could stick behind terrain. A second review of the fixes found that a migrant's children stayed homeless until
  grown (fixed).

## Limits

- Harvest has no stock cap, so spoilage alone bounds the stores and they stay well above the targets.
- The way is checked when leaving; terrain changed afterwards can strand a migrant until the long search succeeds.
- A town checks at most 12 ways a day, outside the per-tick path budget; if its lowest-id hungry members cannot reach any
  target, others may not get checked.
- Migration happens at midnight: a young child asleep on the old house loses its shelter for the rest of that night (about a
  tenth of its health on a clear winter night). Migrants are homeless until the new town has a house for them.
- A hungry father can move away from his partner. Children left with no parent in a lean town do not move on their own.
- Ruins are never resettled, their stores cannot be taken, and they still block a new town nearby.
- Nothing has been checked on screen.
