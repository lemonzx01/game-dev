# RG: guards with bows and crossbows (2026-12-09, Claude Code)

## Owner's decisions
- Who: each person has a fixed talent for the spear, the bow or the crossbow, about a third each; as a guard they carry it.
  A town may by chance get only archers.
- Range 6 tiles (about 36 m) for both. Bow 200,000 every 8 ticks (a wolf dies in 5 arrows); crossbow 450,000 every 24 ticks
  (3 bolts). Spear stays 350,000.
- No ammunition yet. Same targets as spear guards (wolves and dragons in the town grounds). At arm's length a shooter
  draws a short blade (150,000, the unarmed blow).

## Rules
- `RangedConfig` (`SimulationWorld.Ranged.cs`): off by default, so scenario tests keep spear guards; on in the realism
  preset (game, WorldReport).
- The talent is a stable hash of the world seed and the person's id (like the magic aptitude), not stored.
  `EntityDetails.Weapon` reports it (None for anyone who is not a guard).
- A shooter defending: within 6 tiles (Chebyshev) and not on one of the four tiles beside the foe, it shoots when
  loaded and holds its ground; out of range it closes in like any guard; beside the foe it uses the blade. A foe it
  cannot walk to (K18) is still shot while in range. A guard who also knows magic casts Firebolt while its mana lasts,
  then shoots. Shots always hit and need no line of sight, like Firebolt; they tire the guard and train Combat
  like a blow. Event `Shot` (226): Actor shooter, Target, X/Y target tile, Reason weapon, Amount distance; `Attacked`
  follows and kills are credited to the shooter.
- The bow or crossbow has its own reload, saved per person (`ReloadReadyTick`). It carries over to the next foe and
  past a player's hand-back, so switching targets does not shoot sooner. The blade keeps the usual pace (4 ticks): a
  foe that steps up meets the blade without waiting for the load, and blade blows do not load the weapon sooner.
- Strength (R2): a guard is reckoned by one blow of its weapon (bow 200,000, crossbow 450,000, spear 350,000). A lone
  archer still takes on a wolf; every lone guard still falls back from a dragon and raises the alarm (see Limits).
- Possession: new verb `Shoot` (8), only for a bow or crossbow guard, at the weapon's reload pace; `Attack` is the blade.
- Schema 30 on the branch (32 on main, after LR and MKT): the new config and the reload are in the state hash, the reload is saved, and the golden hash is re-pinned.
  Options are saved as JSON, so saves carry the setting.

## Evidence
- 252/252 test groups, 14 of them RG. The three fixes (reload carried over, blade between bolts, Firebolt first) each
  have a test shown failing first.
- Ranged off: 3 worlds x 40 days (`--no-body`) on main and RG give the same report, daily table and summary apart from
  timing; guards fought in each.
- Save/load sweep, realism preset: 4 worlds x 55 days, reloaded every 29 ticks (4,551 round trips each, 47 shots in
  all): no divergence.
- Game builds; 7 Godot acceptances pass.
- Speed (1,000 entities, 3,000 ticks, `--body`, run in turn with main while the machine was busy): p50 1.68-1.76 ms
  against 1.70-1.82 ms on main; the save grows by 8 bytes a person.

### Wolves and prey (WorldReport, realism preset, 240 days, seeds 1-20, main against RG)

| per world, mean of 20 | main | RG | paired diff (SE) |
|---|---|---|---|
| wolves at their peak | 16.1 | 15.3 | -0.7 (0.7) |
| wild wolves, day 60 | 4.8 | 4.0 | -0.8 (1.0) |
| last day with a wild wolf | 85.0 | 82.5 | -2.5 (5.0) |
| wolves born | 21.1 | 20.8 | -0.3 (1.5) |
| wolves killed in town grounds | 3.0 | 3.7 | +0.7 (0.7) |
| deer, day 60 / day 240 | 33.8 / 34.1 | 32.5 / 47.1 | -1.3 (3.0) / +13.1 (15.3) |
| sheep, day 60 / day 240 | 49.5 / 137.7 | 47.0 / 134.2 | -2.5 (3.6) / -3.5 (14.3) |
| rabbits, day 60 / day 120 | 23.0 / 8.6 | 29.8 / 15.8 | +6.8 (2.1) / +7.2 (2.1) |
| people, day 240 | 262.4 | 263.2 | +0.8 (3.0) |

- Wolves die out in all 20 worlds either way, at about the same time, and most of them starve (310 of 542 wolf deaths
  on main, 311 of 536 with RG). Guards kill a few more: 127 against 116. With RG the bow took 25, the crossbow 37,
  Firebolt 53 (100 on main) and spear or blade 12 (16). Shots: 174 arrows and 167 bolts, about 17 a world.
- Rabbits gain: more of them at day 60 in 16 of the 18 worlds that differ, and 35% more rabbit births over the run.
  Deer and sheep show no change beyond the noise.
- People end level. Deaths from cold and hunger differ in only 3 worlds (+26, +32, -32 from cold), the same in the
  other 17: one hard winter going differently, not a trend. Defend actions start 11% less often (866 against 974).

Why the rabbits gain (same RG build, ranged off against on, 20 worlds x 45 days): people, nearly all guards, hit 34%
more wolves (142 against 106) and kill 45% more of them (77 against 53); an arrow reaches a wolf that a guard on foot,
at half a wolf's speed, rarely catches. Wolves then start about 8% fewer hunts and eat 6% fewer rabbits (fewer in 15
of the 18 worlds that differ). Rabbits breed fast, so the early saving grows: 17% more rabbits at day 45. Wounded
wolves do not rest more (rest starts are level), so the likely cause is the extra kills near towns.

## Limits
- Arrows never miss and pass over rock and trees, as Firebolt does. Ammunition is unlimited (owner's choice for now).
- Wolves neither flee nor fight back when shot (they never fear or attack people in this world); dragons do fight back.
- Strength counts one blow, not the pace: a crossbowman counts 450,000, above a spearman's 350,000, though it shoots
  six times slower, and a bowman 200,000. Against a dragon (reckoned 2.8 million; defenders are outmatched below a
  third of that) one or two guards fall back whatever they carry, but three unhurt bowmen now fall back where three
  spearmen would stand. Wolves are never reckoned strong, so this does not touch wolf fights. No dragon died in any
  measured world, on main or with RG.
- Not watched on screen: no archer sprites yet (ISO task), no arrow drawn for `Shot`, and the possession controls have no
  key for `Shoot` yet.
