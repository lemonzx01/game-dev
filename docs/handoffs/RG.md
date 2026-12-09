# RG handoff — Guards with bows and crossbows

| Field | Value |
|---|---|
| Task | RG |
| Agent | Claude Code (side session of the main Claude Code session); reviewed by a separate reviewer agent |
| Branch | `feat/RG-ranged-guards` (worktree `F:\Code\game-dev\.claude\worktrees\upbeat-taussig-506f77`), from `27a4664` |
| State | DONE: merged to main 2026-12-09 (4a49b73), not pushed |
| Schema | 30 on the branch; 32 on main after LR (30) and MKT (31) merged first, golden re-pinned (`C33CC8E1…`). PP (stacked on LR) and COL (stacked on MKT) add no schema change of their own. No other branch uses event 226 or touches the RG lines (checked 2026-12-09). |

## Result
About a third of guards shoot a bow and a third a crossbow in the realism preset; the rest keep the spear. Design,
measurements and limits: `docs/reports/RG-ranged-guards.md`.

## Changes
- `SimulationWorld.Ranged.cs` (new): `Weapon`, `RangedConfig`, talent roll, `Shoot`, `ShootStep`.
- `SimulationWorld.Combat.cs`: `AttackPower` counts the weapon; melee uses the blade for shooters.
- `SimulationWorld.Ecology.cs`: the Defend step casts Firebolt first, then shoots in range; a shooter in range neither
  paths nor gives up (K18).
- `SimulationWorld.Entities.cs`, `SimulationWorld.Save.cs`: `ReloadReadyTick` per person, hashed and saved; schema 30.
- `SimulationWorld.Possession.cs`: `PlayerVerb.Shoot`, which waits for the reload.
- `Contracts.cs` (`EntityDetails.Weapon`), `Core/Commands.cs` (`EventKinds.Shot` = 226), `SimulationOptions.cs`,
  `SimulationWorld.cs` (hash), `SimulationWorld.Sleep.cs` (realism preset).
- `Tests/Simulation.Tests/RGTests.cs` (new, 14 cases), `Program.cs` (registration, golden), `FixR1Tests.cs` (the
  save-corruption offset moves by the 8 new bytes, as every per-person field has done).
- `Tests/WorldReport/WolfCensus.cs` (new) and `Program.cs`: wild and tamed wolves by day, who kills wolves and dragons,
  shots by weapon, in the SUMMARY line.
- `docs/DECISIONS.md`: A019, the additive contract change (A018 is taken on the ISO branch).

## Review findings
- Fixed (self-review): starting a new action reset the cooldown, so a crossbowman shot its next foe at once.
- Fixed (reviewer, medium): a shooter whose foe stepped up waited the whole reload before its blade, and blade blows let
  the next bolt come sooner. The weapon now has its own reload.
- Fixed (found while measuring): a guard who knew magic stopped casting once it had a bow. Firebolt now comes first.
- Not changed (reviewer, low): strength counts one blow, not the pace (a crossbowman counts more than a spearman,
  and three bowmen now fall back from a dragon where three spearmen would stand). Listed in the report's limits.
- Each fix has a test that failed before it.

## Tests
- `dotnet build Tests/Simulation.Tests -c Release`, then `dotnet Tests/Simulation.Tests/bin/Release/net8.0/Simulation.Tests.dll`:
  252/252 test groups.
- WorldReport, realism preset, `--days 240 --seed 1..20`, a main build against the RG build: wolves and prey in the
  report. Ranged off (`--no-body --days 40 --seed 1..3`): same output as main apart from timing.
- Save/load sweep (scratch harness over `Tests/WorldReport/Opening.cs`): seeds 2, 9, 14, 17 x 55 days, reload every
  29 ticks, 4,551 round trips each: identical.
- `dotnet build Game/Game.csproj -c Debug`: 0 warnings, 0 errors. Godot headless (`--import`, then each scene): Effects,
  GodTools, Mood, Observer (T008), Possession, Presentation (T007) and Settlement acceptances pass; `.import` noise reverted.
- `Tests/Benchmarks ... 1000 --ticks 3000 --body`, in turn with main: p50 1.68-1.76 ms against 1.70-1.82 ms.

## Next steps
- Merged to main 2026-12-09 (owner's approval); push awaits the owner. Limits are K41 and P5 in KNOWN_ISSUES.
- ISO / presentation: archer and crossbow sprites from `EntityDetails.Weapon` (sheets 26–27, prompts on `feat/ISO-isometric`; the images are untracked in the main checkout's `Assets/Source/iso-art-2026-12-08/`, not yet committed); draw an
  arrow or bolt for `Shot`; a possession key for `Shoot` in `PossessionController.cs`; a line for `Shot` in the event feed.
- Later design: arrows as a resource, misses and line of sight, wolves fleeing archers.
