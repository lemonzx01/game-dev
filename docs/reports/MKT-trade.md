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
- **Cutting for sale.** While a town with no trees in reach wants wood, one member in three a day (`CutForSaleEvery`) of a
  town with trees cuts wood up to one load above what it keeps. A buyer that has trees of its own gets no extra cutting: in a
  30-world test that version added no trade or wood in the opening but about half of the deer drop below.
- **No timber (K13).** Once a day a town with no tree within reach of its centre is marked `NoTimber` (saved); its members
  stop going out for wood that is not there, so the town still exports food, and it buys its wood like anyone else. Before,
  such a town kept its members on failing wood trips while below WoodTarget and could not send a trader until bought wood
  lifted it there.
- Starting coins are 250 in the preset (was 100), enough for a treeless town to buy a house's wood at the 300% price ceiling.
- Prices, events and the Default options are unchanged. State schema 30 on the branch, 31 on main (`Settlement.NoTimber`; older saves are rejected,
  as before).

## Measured (Tests/WorldReport, realism preset, 60 days)

100 worlds (seeds 1–100), each run on main and on this branch; WorldReport's `sold_*_units` columns were added to both.

| | main | MKT |
|---|---|---|
| Sales | 282 | **613** |
| Worlds with at least one sale | 88 | 93 |
| Sales per world, median (max) | 3 (8) | 5 (19) |
| Units sold: food / wood | 481 / 1,753 | 827 / 3,324 |
| Townsfolk at day 60 / houses | 6,699 / 3,042 | 6,715 / 3,050 |
| Starvation share of deaths, average / seeds under 25% | 13.2% / 91 | 13.0% / 95 |
| Wolves alive / worlds without wolves | 626 / 6 | 634 / 3 |
| Deer / sheep / rabbits alive | 3,279 / 5,044 / 2,853 | 3,149 / 5,168 / 2,959 |

Paired per world, no animal count moves beyond noise (deer −1.3 a world, t ≈ −1.0; wolves +0.1; sheep +1.2; rabbits +1.1);
sales rise by 3.3 a world (t ≈ +10).

Step time, quiet side-by-side runs (seeds 5–7, 30 days, one at a time): mean 0.135 / 0.122 / 0.105 ms on main against
0.133 / 0.124 / 0.118 ms; average daily p99 0.53 / 0.42 / 0.43 against 0.52 / 0.40 / 0.51 ms. No regression beyond run-to-run
noise.

**An earlier version cost deer.** Cutting for sale for any wood buyer, as first written, ended with 13% fewer deer over the same
100 worlds (t ≈ −2.9): fewer were born, predation did not change. A same-build ablation over 30 worlds (need-driven trade off
reproduces main exactly, seed for seed) ruled out total wood cut, people's wild-food eating and starting coins, and showed
cutting for sale added no trade or wood in the opening while causing about half of the drop. It now serves only towns with no
trees in reach; the rest of the drop went with it (no mechanism was found for it, like K30).

**Long runs.** Seeds 1–4 × 240 days on main and on this branch: both lose every wolf (main days 63–80, MKT 63–80) and every
rabbit (main 111–177, MKT 139–202), and deer on 3 (main) and 2 (MKT) of 4 worlds, while towns grow to 77–175 people until
their grounds are full. MKT does not cause or worsen this; it is a separate, older problem (the long-run tail of K10).

## Verification

- 244/244 test groups; `Tests/Simulation.Tests/MKTTests.cs` has 6 scenarios: a treeless town buys a house's wood and builds
  (saved and reloaded while a load is on the road: identical continuation); a town that cannot pay gets none; a town with
  trees cuts its own and still builds; a lean town buys exactly its shortfall (8, 8, 4) from a treeless seller; a seller keeps
  7 a member; full stores do not trade and the deal cache stays idle; cutting for sale supplies wood a treeless buyer
  needs, while with no buyer, or a buyer that has trees, the seller sells and peaks exactly as with cutting off; preset and
  validation. The treeless-seller fix and the treeless-buyer check were each removed on purpose and the tests caught it.
- A final review (code and report, findings checked) found no code defect; its one report correction is applied.
- An independent review (3 reviewers, each finding checked by a skeptic) confirmed two defects, both fixed: members of a
  treeless town kept choosing a failing wood trip (so it never exported), and the no-buyer control of the cutting test could
  not fail.
- Save/load sweep (temporary harness, not kept): 4 opening worlds × 40 days, save and reload every 50 ticks and carry on
  from the copy: 7,680 round trips, every one identical to the uninterrupted run. It ran one commit before the final
  cutting-for-sale restriction, which adds no state.
- All 7 Godot acceptances pass on the final commit (Effects, Possession, Presentation, Observer, GodTools, Settlement, Mood).
- `git diff main -- Game` is empty. WorldReport gains two columns, `sold_food_units` and `sold_wood_units`.
- The test runner takes an optional group-name prefix (`dotnet run --project Tests/Simulation.Tests -c Release -- MKT`).

## Not done

- K13 is only partly fixed: a treeless town buys wood until its coins run out (250 pay for one or two houses' wood at the
  price ceiling). After that it earns only by selling food to a lean neighbour, which is rare.
- Return cargo (a trader buying wood with the money from food) and barter. Coins still move by themselves between treasuries.
- Two sellers can each send a load to the same buyer before it arrives, so a buyer can receive a load more than it lacked.
- A town only ever trades with its nearest buyer; there is no comparison of prices across towns.
