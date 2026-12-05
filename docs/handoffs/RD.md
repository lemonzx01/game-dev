# RD handoff — Townsfolk dying of thirst

| Field | Value |
|---|---|
| Task | RD |
| Agent | Claude Code (A009); reviewed by an adversarial agent workflow and the advisor model |
| Branch | `fix/RD-town-water` (worktree `F:\Code\game-dev\worktrees\RD-claude`) |
| State | DONE, merged to main |
| Schema | 21 (golden re-pinned) |

## Result
No townsfolk died of thirst in 20 runs (10 seeds at 30 and at 60 days). Details and open points: `docs/reports/RD-town-water.md`.

## Changes
- `SimulationWorld.Settlements.cs`: `HomeForNeedsScore`; arrival clears water/food cooldowns.
- `SimulationWorld.Mind.cs`: the homeward candidate; other work in progress restarts as the walk home.
- `SimulationWorld.Save.cs`: schema 21; a guard may hold Work only with `ReturnHome`.
- `Species.cs`, `Data/species.json`: wolf thirst 60%.
- `SimulationBridge.cs`, `WorldReport/Opening.cs`: town sites near water.

## Review findings
- Fixed: a save taken while a guard walked home failed to load (reproduced by test first).
- Fixed: the cooldown stayed active after arriving home.
- Not changed (low): shared work cooldown delays the walk by up to 60 ticks.

## Tests
- `RDTests`: member far outside, and inside the grounds out of sight of water, walks home and drinks; save/load at every 4th tick of the walk.
- Removing the walk-home candidate fails both walk tests.
- Save/load sweep over six real 60-day games (about 9,000 round trips): no rejects, no hash differences.
- 144/144 test groups; all six Godot acceptances pass.
