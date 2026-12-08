# MKT — need-driven trade

Fixes the "trade is rare" part of K10. The opening's two towns made the same goods and nobody was ever short by the old rules:
food stayed at 3–6× the fixed FoodTarget (60) in both towns, and a town needed **twice** WoodTarget (60) to sell wood while its
own woodcutters stop at WoodTarget (30). Wood only reached 60 by accident, so sales were rare (45 in 20 worlds × 60 days, almost
all wood: 312 wood units against 48 food).

## Rules (`TradeConfig.NeedTrade`; off by default, on in the realism preset)

- **Food follows the town's size.** A town buys food while it holds less than 4 a member (`FoodBuyPerMember`) and sells only
  what it has above 7 a member (`FoodKeepPerMember`, at least FoodTarget), one load (`LoadUnits`, 8) at a time. A big town keeps
  more; a lean town in a hard winter buys from a richer neighbour. A town can never be buyer and seller of the same good.
- **Wood is restocked.** A town buys wood below WoodTarget, as before. A seller keeps max(WoodTarget, HouseCost) and sells
  once it has a load above that (38 in the preset), instead of at twice the target (60).
- **A load never exceeds the buyer's shortfall** at loading time (one seller fills a 20-unit gap with 8 + 8 + 4).
- **Cutting for sale.** While another town would buy wood, one member in three a day (`CutForSaleEvery`) of a town with trees
  in reach cuts wood up to one load above what it keeps. With no buyer nothing changes.
- **No timber (K13).** Once a day a town with no tree within reach of its centre is marked `NoTimber` (saved); its members
  stop going out for wood that is not there, so the town still exports food, and it buys its wood like anyone else. Before,
  such a town kept its members on failing wood trips while below WoodTarget and could not send a trader until bought wood
  lifted it there.
- Starting coins are 250 in the preset (was 100), enough for a treeless town to buy a house's wood at the 300% price ceiling.
- Prices, events and the Default options are unchanged. State schema 30 (`Settlement.NoTimber`; older saves are rejected,
  as before).

## Measured (Tests/WorldReport, realism preset, 60 days)

100 worlds (seeds 1–100), each run on main and on this branch; WorldReport's `sold_*_units` columns were added to both.

| | main | MKT |
|---|---|---|
| Sales | 282 | **643** |
| Worlds with at least one sale | 88 | 93 |
| Sales per world, median (max) | 3 (8) | 6 (20) |
| Units sold: food / wood | 481 / 1,753 | 916 / 3,332 |
| Townsfolk at day 60 / houses | 6,699 / 3,042 | 6,671 / 3,037 |
| Starvation share of deaths, average / seeds under 25% | 13.2% / 91 | 13.5% / 94 |
| Wolves alive / worlds without wolves | 626 / 6 | 574 / 6 (other worlds; all had 8 or fewer) |
| Sheep / rabbits alive | 5,044 / 2,853 | 5,150 / 2,832 |
| **Deer alive** | 3,279 | **2,838 (−13%)** |
| Step time: mean / average of each world's worst daily p99 (10 runs in parallel) | 0.199 / 3.41 ms | 0.195 / 3.52 ms |

**Deer (new known issue).** Deer end 4.4 a world fewer (paired over 100 worlds, t ≈ −2.9) because fewer are born; their
deaths by predation do not change. A same-build ablation over 30 worlds (need-driven trade off reproduces main exactly, seed
for seed) rules out the obvious causes: total wood cut does not change, people's wild-food eating rises by 22 units a world out
of about 1,800, and starting coins make no difference. Turning cutting-for-sale off halves the drop (−3.2 instead of −6.2 a
world). No mechanism was found; like K30 (wolves with R7), a small change in town behaviour shifts a fragile population.

## Verification

- 244/244 test groups; `Tests/Simulation.Tests/MKTTests.cs` has 6 scenarios: a treeless town buys a house's wood and builds
  (saved and reloaded while a load is on the road: identical continuation); a town that cannot pay gets none; a town with
  trees cuts its own and still builds; a lean town buys exactly its shortfall (8, 8, 4) from a treeless seller; a seller keeps
  7 a member; full stores do not trade and the deal cache stays idle; cutting for sale supplies wood a buyer needs, and
  without a buyer sells nothing and peaks at the same wood as with cutting off; preset and validation. The treeless-seller fix was reverted on purpose and the test caught it.
- An independent review (3 reviewers, each finding checked by a skeptic) confirmed two defects, both fixed: members of a
  treeless town kept choosing a failing wood trip (so it never exported), and the no-buyer control of the cutting test could
  not fail.
- Save/load sweep (temporary harness, not kept): 4 opening worlds × 40 days, save and reload every 50 ticks and carry on
  from the copy: 7,680 round trips, every one identical to the uninterrupted run.
- All 7 Godot acceptances pass (Effects, Possession, Presentation, Observer, GodTools, Settlement, Mood).
- `git diff main -- Game` is empty. WorldReport gains two columns, `sold_food_units` and `sold_wood_units`.
- The test runner takes an optional group-name prefix (`dotnet run --project Tests/Simulation.Tests -c Release -- MKT`).

## Not done

- Return cargo (a trader buying wood with the money from food) and barter. Coins still move by themselves between treasuries.
- Two sellers can each send a load to the same buyer before it arrives, so a buyer can receive a load more than it lacked.
- A town only ever trades with its nearest buyer; there is no comparison of prices across towns.
