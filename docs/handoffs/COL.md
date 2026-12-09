# Handoff COL — towns found daughter towns (Claude Code)

State: IN_PROGRESS (resumed 2026-12-10 on main 66244f4; the owner said to continue). Branch `feat/COL-colonies`, worktree
`worktrees/COL-claude`.

Goal: K21 (migration and ruins never happen in the opening, one town per faction; towns stop growing once their grounds
hold no more house sites, days 90–150). Design: `docs/design/COL-colonies.md`.

Files and areas: new `Simulation/SimulationWorld.Colonies.cs` (`ColonyConfig`, the daily colony pass); `Settlement`
(`ParentId`, `LastColonyTick`), `SettlementView.ParentId`, events `ColonyFounded` (265) and `ColonySupplied` (266),
`SimulationOptions.Colonies`, the realism preset, save/load and state schema 33; `Tests/Simulation.Tests/COLTests.cs`;
`Tests/WorldReport` (colony counts); `Game/Presentation/EventFeed.cs` (two lines); `docs/DECISIONS.md` A020.

History: paused 2026-12-08 because the 240-day baseline collapsed (K36). On 2026-12-09 LR, MKT, RG and PP were merged to
main; PP closed without a fix, so K36 (wolves die out on long runs) stays known behaviour and is not a COL criterion.

## Acceptance (fixed 2026-12-10, before the code)
Measured with `Tests/WorldReport`, realism preset, seeds 1–20 × 240 days, this branch against main 66244f4 (same command).
1. **Colonies happen when the grounds are full:** at least one colony on ≥ 15 of 20 worlds. A tested rule: a town founds a
   colony only while it has unsettled adults and no house site left (no unfinished house either).
2. **Colonies live:** at least half of the colonies founded by day 200 are still lived in on day 240.
3. **Nothing from nothing:** tests show the parent's food, wood and coins fall by exactly what the colony receives (the
   amounts are in the events), the colony's crops start at 0, and the T015 food and wood ledger holds with colonies on.
4. **Not worse than main:** worlds where deer, sheep or rabbits are gone on day 240 — each at most main + 2 (of 20); the
   starvation share of all deaths at most main + 5 points; both opening towns lived in on day 240 on at least as many
   worlds as main. Wolves (K36) are reported, not judged.
5. **Default options unchanged:** Default options never found a colony; the realism preset with colonies off gives
   day-by-day state digests identical to main; the golden hash moves only with state schema 33.
6. **Save/load:** a world saved while settlers walk to their new town continues with identical state hashes, and a
   full-preset sweep that reloads every 97 ticks over colony foundings matches the uninterrupted run.
7. **Bounded cost:** a town's daily colony pass does a bounded amount of work (cell visits and path checks counted in a
   test); step time is reported against main.

## Next step
Implement per the design, then tests, measurements, review, report.
