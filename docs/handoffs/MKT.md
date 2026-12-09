# Handoff MKT — need-driven trade (Claude Code, 2026-12-08)

State: DONE, merged to main 2026-12-09 (374adce), not pushed. At integration the state schema became 31 (LR merged
first with 30) and the golden hash was re-pinned; K10 and K13 were updated and K40 added. Branch `feat/MKT-markets`, worktree `worktrees/MKT-claude`.

Report: `docs/reports/MKT-trade.md`. Rules in `Simulation/SimulationWorld.Trade.cs` (BuyLevel, KeepLevel, CanSell, CutForSale,
UpdateNoTimber), PlanWork in `SimulationWorld.Settlements.cs`, preset in `SimulationWorld.Sleep.cs`; tests
`Tests/Simulation.Tests/MKTTests.cs`. State schema 30 on the branch, 31 on main.

At integration on main: update KNOWN_ISSUES K10 (trade part) and K13 (partly fixed: a treeless town buys wood until its coins run out), and update TASKS and PROGRESS.
An earlier version cost 13% of deer; the final one does not (see the report).

Open: return cargo and barter; two sellers can overfill one buyer by a load; trade only with the nearest buyer.
