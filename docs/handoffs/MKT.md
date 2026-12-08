# Handoff MKT — need-driven trade (Claude Code, 2026-12-08)

State: READY FOR OWNER REVIEW (not merged, not pushed). Branch `feat/MKT-markets`, worktree `worktrees/MKT-claude`.

Report: `docs/reports/MKT-trade.md`. Rules in `Simulation/SimulationWorld.Trade.cs` (BuyLevel, KeepLevel, CanSell, CutForSale,
UpdateNoTimber), PlanWork in `SimulationWorld.Settlements.cs`, preset in `SimulationWorld.Sleep.cs`; tests
`Tests/Simulation.Tests/MKTTests.cs`. State schema 30.

At integration on main: update KNOWN_ISSUES K10 (trade part) and K13 (a treeless town can now buy wood), add a new issue for
the deer drop (−13% over 100 worlds, cause not found; see the report), and update TASKS and PROGRESS.

Open: return cargo and barter; two sellers can overfill one buyer by a load; trade only with the nearest buyer.
