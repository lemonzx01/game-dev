# K34: livestock do not fear a tamed hunter (2026-12-08, Claude Code)

## Cause
After K2, sheep ended 18% fewer. Measured (100 worlds x 60 days): sheep started fleeing a tamed wolf 1.98 million times
with K2 on against 0.70 million with it off. Mating starts were about the same; births fell (8451 to 7699). Sheep spent
their time running from wolves that, by the CanHunt rule, never hunt them.

## Rule
`ThreatTo`: a tamed beast is no threat to livestock (Domestic species) or to another tamed animal, except while a player
holds it or it is fighting (Defend), as those paths do not go through CanHunt. Wild animals and people of other towns still
fear it. The rule reads only the viewer's species and town key and the other's state, so the shared threat scan stays valid.
No saved fields and no config change; the golden hash is unchanged (no tamed wolf meets a sheep in that run).

## Evidence
- 238/238 test groups (6 new K34 cases, the two review cases shown failing first).
- Save/load sweep (seeds 2, 9, 14, 17, 55 days): no divergence. 7 Godot acceptances pass.
- Speed: main and K34 benchmarked alternately (1000 entities): K34 no slower (p50 2.1-2.6 ms vs 1.9-2.4 ms; the machine was busy, so absolute numbers are above the usual 1 ms).
- 100 worlds x 60 days, main vs K34 (final code gives identical totals to the first version):

| | main | K34 | paired diff per world (SE) |
|---|---|---|---|
| sheep alive | 4186 | 5044 | +8.6 (1.4) |
| sheep born | 7699 | 8463 | +7.6 (1.4) |
| sheep flights from a tamed wolf | 1,976,092 | 0 | |
| wild / tame wolves alive | 452 / 185 | 486 / 140 | +0.3 (0.3) / -0.5 (0.25) |
| worlds with no wild wolf | 9 | 7 | |
| starvation deaths | 3451 | 3354 | -1.0 (0.6) |
| townspeople alive | 6700 | 6699 | |

Sheep are back to the level before K2 (5119 with K2 switched off).

## Limits
- Real sheep do fear dogs; this follows the existing "tamed hunters spare livestock" rule and is a design choice.
- A tamed beast that starts a fight in a think does not refresh the same-tick scan cache, so for the rest of that tick
  a neighbour may miss it (cleared next tick).
- Not watched on screen.
