# Handoff MKT — demand-driven trade (Claude Code, 2026-12-08)

State: IN_PROGRESS. Branch `feat/MKT-markets`, worktree `worktrees/MKT-claude`.

Goal: fix K10's "trade is rare" part. Woodcutters stop at WoodTarget (30) while a seller needs 2x that, and food sits at
3–6x a fixed FoodTarget in every town, so towns that make the same goods never need each other. Trade should follow each
town's real need (food for its members, wood for the next house), so a town short of timber (K13) can buy it.
Measured with WorldReport over 20 worlds x 60 days, ecology included (K25/K30).
