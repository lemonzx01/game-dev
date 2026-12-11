# K40 — Goods on the road count as bought

Need-driven trade (MKT, the realism preset) let two sellers each send a load to the same buyer before the first arrived,
so the buyer bought one load more than it lacked. This branch counts the goods already on the road to a buyer. Measured
with the K40 unit tests (two- to four-town markets) and with `Tests/WorldReport` (the two-town opening, realism preset, seeds
1–20 × 240 days), against main 66244f4 with the same command.

## Before
- KNOWN_ISSUES K40 (MKT, "Not done"): two sellers can each send a load to the same buyer before it arrives.
- On main, 7 of the 9 K40 tests fail:
  - A buyer short of 4 food gets two loads of 4 and buys 8 (its store ends at 44, not 40); the same for wood.
  - A buyer short of 12 gets two full loads of 8 (16 bought, not 12).
  - A second short town waits while both sellers serve the first.
  - In the two cases where the first load is lost (the trip fails, or the trader dies), main has already booked a second
    load while the first is on the road, before anything is lost.
- The two cases that pass on main pass by design: one seller alone fills a shortfall in turn, and legacy trade (the
  default) is not changed.

## Cause
- `LoadTrade` caps a load at what the buyer lacks, but reads only the buyer's stock.
- Booking a load changes only the seller's store. The buyer's store changes when the load arrives.
- So until then the buyer stays on the buyer list, and other sellers' cached deals still point at it.
- A second seller therefore computes the same shortfall and sends a second load. On arrival `SellTrade` sells whatever the
  buyer can pay for, so the buyer pays for both loads.
- With one trader out per town (the default and the preset) this needs two sellers and one buyer of the same good. That
  means three or more towns (on main only God founds a third town); the two-town opening cannot show it.

## Fix (need-driven trade only; legacy trade unchanged)
- **Goods on the road.** `Inbound(town, good)` is the cargo of the living traders whose trade partner is that town.
  - It is derived from the traders and never saved.
  - It is recounted only when the market revision moves.
- **Covered buyers are skipped.** A buyer whose stock plus goods on the road reaches its buy level is skipped in
  `FindTradeDeal`. The next-nearest buyer that still lacks the good gets the trip.
- **Loads are capped after goods on the road.** `LoadTrade` caps a load at the buyer's shortfall net of goods on the road.
- **The market revision moves with the goods.** It moves on every booking, sale and failed trip (need-driven trade only).
  The test hooks that set cargo or trade state move it too.
- **A load the player holds does not count.** A trader the player has taken over may never deliver, so its cargo is left
  out of the count, and taking a trader over or handing it back moves the market revision (found in review).
- **Cutting wood to sell follows cover.** MKT sends members of towns with trees to cut wood to sell while a town with no
  trees would buy it. A treeless buyer that wood on the road already covers no longer counts (`HasTreelessWoodBuyer`;
  found in review).
- **Cache purity.** A cached deal must depend only on what moves the market revision. Otherwise a loaded world, whose
  caches start cold, decides differently from the live one.
  - The first version skipped covered buyers in `FindTradeDeal` only. A cached deal then depended on the buyer's exact
    stock, which the buyer signature did not include.
  - The fix adds "covered" (food and wood) to `BuyerSignature`, so a change in cover moves the revision like any other
    buyer change.
  - The live-equals-loaded case failed on the first version and passes now. Mutation runs exposed the flaw.

## Tests
Group K40 has 14 cases, in two- to four-town markets with need-driven trade on (the legacy case has it off):
- A buyer short of 4 food (or 4 wood) is sent exactly 4, by one seller.
- Short of 12: loads of 8 and 4, one from each seller, exactly 12 bought.
- One seller alone sends 8, 8 and then 3. The buyer's stock changes while the first load is on the road, so the load in
  hand must stop counting at the sale.
- A second short town is served at once by the second seller instead of the covered buyer. Both trips are booked before
  the first sale.
- A covered buyer that uses food is sent the rest at once. A copy saved and loaded then lives the same life, tick for tick.
- The same for wood, and a second town short of wood is served at once by the second seller.
- While wood on the road covers a treeless buyer, no town is asked to cut wood for it; once it is short again, they are.
- A trader the player takes over no longer covers its buyer: the other seller serves it, and a copy loaded meanwhile
  decides the same. Held until the other seller has planned a load for the buyer, and handed back before that load is
  booked, it covers the buyer again: the plan is dropped, no second load is sent, and the trader delivers. A copy saved
  while it was held, and handed back at the same tick, lives the same life.
- A trip that cannot reach the buyer uncovers it, and the other seller serves it.
- A trader lost on the road uncovers the buyer, which is then served.
- A world saved with loads on the road continues identically to the live one.
- Legacy trade is unchanged: with need-driven trade off, both sellers still send.

Food in stores and cargo, and coins in treasuries, add up before and after in the cases that move them.

Each rule was broken on purpose (16 mutations). Every mutation broke at least one K40 test except XM7:

| Mutation | Fails |
|---|---|
| XM1 `FindTradeDeal` ignores goods on the road | another short town is served (food and wood); a trader handed back |
| XM2 the load cap ignores goods on the road | short of 12; uses food; uses wood; another town short of wood; save mid-trip |
| XM3 no revision move on booking | 12 cases: all but one seller alone and legacy |
| XM4 no revision move on sale | one seller (8, 8, 3) |
| XM5 no revision move on a failed trip | the trip fails |
| XM6 goods on the road counted in legacy trade too | legacy unchanged |
| XM7 the count keeps dead traders | none: equivalent (see below) |
| XM8 the buyer signature ignores cover | uses food and uses wood (the loaded copy diverges at tick 19) |
| XM9 the count is never refreshed | 12 cases: all but one seller alone and legacy |
| XM10 wood on the road is not counted | 4 cases, the wood ones |
| MB the buyer signature ignores wood cover | uses wood (the loaded copy diverges at tick 19) |
| ML the deal skip looks at food cover only | 4 cases, the wood ones |
| MP1 a held trader's load still counts | the player takes a trader over; a trader handed back |
| MP2 no revision move on taking a trader over | the player takes a trader over (the loaded copy diverges); a trader handed back |
| MP3 no revision move on handing it back | a trader handed back (2 loads; the copy saved while the trader was held differs) |
| MC1 cutting wood to sell ignores cover | cutting wood while covered |

XM7 is equivalent. A dying trader drops its cargo (`DropCarry`) and leaves its town, which clears its trade partner, before
the count can see it. So a dead trader never has both cargo and a partner.

The table is from a run of all 16 on the final tests (2026-12-11). Its first ten rows name more cases than they did:
they were last filled in when the group had 9 cases, before the wood, held-trader and cut-for-sale cases were added.

MP3 used to survive, and the reason this report gave for it was wrong (the second review found both). The count is read
a tick after the release; what the old case lacked was a read while the trader was held. It held the trader for a
single tick, in which nothing reads the count, so the move made by taking the trader over was enough for the next read
to count the load again. The case now holds the trader until a member of the other seller has planned a load for the
buyer, and hands it back before that load is booked. With the move on release the plan is dropped: one load, and a copy
saved while the trader was held and handed back at the same tick stays identical. Without it the other seller books a
second load from its stale deal and count while the copy books none, and the case fails (`tick 20: handed back, so the
other seller's plan is dropped (2 loads; the copy saved while held differs)`). The move is kept so that the live world
never holds a stale count that a loaded copy would not have.

Two more mutations, of the wood path, passed all 14 cases before the second review: MW1 (a wood buyer with wood on the
road is passed over until it arrives) and MW2 (no wood load is booked while wood is on the road to the buyer). Both
delay the second wood load until the first sale. The uses-wood case now checks what the uses-food case did, that the
other seller's load of 1 is booked before the first sale, and both fail it.

- Full suite: 282/282 (main 268 + 14).
- Game build: 0 warnings.
- Godot acceptance scenes: 7/7 pass. Each scene printed its pass marker; Effects printed `EFFECTS_ACCEPTANCE_PASS`
  after engine stack lines it always logs.

## After
The two-town opening, realism preset, seeds 1–20 × 240 days: all 20 worlds are identical to main in every daily CSV column
and every end-of-run SUMMARY field except step time (no event dropped on any day). With one buyer and one seller of each
good, a town has one trader out at a time, so when a load is booked nothing else is on the road to that buyer, and no
deal or load changed (383 sales on both).

These worlds first ran on d3bca79, before the review fixes, and were run again on the final code (afd75fa): again all
20 are identical to main except step time, with 383 sales. The possession change cannot act there (WorldReport has no
player), and the cut-for-sale change acts only when a treeless town buys wood while wood on the road covers it.

Acceptance:

| Criterion | Result |
|---|---|
| 1. Short of 4: exactly 4 bought; short of 12: 8 and 4 from both sellers | Met (tests) |
| 2. A second short town is served by the second seller | Met (test) |
| 3. Food and coins add up | Met (tests) |
| 4. Saved mid-trip, continues identically | Met (test) |
| 5. Legacy trade unchanged, golden hash unchanged, no schema change, every test passes | Met (282/282) |
| 6. The two-town opening identical to main except step time | Met (20 of 20 worlds, on d3bca79 and on afd75fa) |

## Review
An independent review (2026-12-10) found no fault in the code that was measured. Its four findings and what was done:
- The wood half of the cover rule had no test (the buyer signature's wood bit, and the deal skip for wood). Fixed: wood
  versions of the "uses food" and "second town" cases; the two mutations the reviewer used (MB, ML) now break them.
- A trader the player took over kept its buyer covered for as long as the player held it, so no one else served the
  buyer. Fixed: such a load no longer counts, and taking a trader over or handing it back moves the market revision.
  Two new cases.
- Cutting wood to sell still answered a treeless buyer that wood on the road already covered. Fixed, with a new case.
- Wording: the lost-load cases on main, "two- to four-town markets", and colonies (not on main) are corrected.

A second review, by another agent (Antigravity, 2026-12-10; branch `review/K40-antigravity`, 0514016, of 3868adb):
approved, no fault in the code, and two low findings on the strength of the tests. It ran the suite (282/282); it did
not run the game build, the Godot scenes or the 20 worlds. Both findings were checked here by a verifier, which ran the
mutations on the tests as they were and as they are now, and the 16 and the wood ones were then run once more on the
final tests (2026-12-11):
- The handed-back case passed without the revision move on release (MP3). True, and this report's reason for it was
  wrong. The case is rewritten in place (above); MP3 now fails it, and so do XM1, XM3, MP1 and MP2.
- The uses-wood case did not check that the second load is sent before the first sale, as the uses-food case does.
  True: MW1 and MW2 passed all 14 cases. The check is added.
Only `K40Tests.cs` changed: still 14 cases, and no file of the simulation differs from 3868adb, so the worlds are the
same.

## Still open
- **Owner: a town trades only with its nearest buyer** (K40-nearest). A seller now passes a covered buyer and serves the
  next-nearest one that still lacks the good, but the wider question of choosing buyers is a design decision.
- **Owner: return cargo, barter, and coins that move between treasuries by themselves.** These are design questions and
  are not touched.
- **Small loads.** A load is capped at the remaining shortfall, so a seller may walk the whole way for 1 unit (MKT's cap
  already allowed small loads). A minimum load size would be a balance choice.
