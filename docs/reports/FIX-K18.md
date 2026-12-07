# FIX-K18: defenders and foes they cannot reach

## What was wrong
A defender stepped straight at its foe. Behind water or rock no step got closer, so it stood there; when the chase timed out the next think started the same fight again.

## Rules (with bodies on, as in the game)
- A defender still steps straight while that gets closer. Otherwise it asks for a path through the same budgeted queue as walks to food and water, and follows it.
- A town threat can be farther off than a creature sees, so this search reaches twice as far (same node budget); beyond that the defender waits as before and judges nothing. A path an animal's leash would not let it walk counts as no path. A fight already joined with another foe is not dropped when the nearer one is out of reach.
- No path: the foe is left alone for 300 ticks by the think, the guard branch and retaliation alike, unless it comes beside the defender or into spell range.
- A caster in range waits and casts instead of searching.
- Hunting animals are unchanged. Schema 28; older saves are rejected.

## Evidence
- 220/220 test groups. Three of the first six K18 tests failed before the fix (guard restarting the fight, stuck behind a U of rock, dragon retaliating at nothing); the other three guard behaviour that must stay. A review by independent agents then found three real faults (a leashed animal searching the same barred way again and again, a joined fight dropped, distant foes written off), each now covered by a test that fails without its fix.
- Save/load sweep 4 worlds x 55 days identical; 7 Godot acceptances pass.
- Benchmark, 1,000 entities with bodies, two runs each: p99 3.3 and 3.9 ms against 4.0 and 6.6 on main (no regression).

## Measured: 40 worlds x 60 days, against main
| | fix | main |
|---|---|---|
| Fights started | 2912 | 3451 |
| Foes given up as unreachable | 101 | not counted |
| Wolves alive at the end (sum) | 190 | 166 |
| Worlds without wolves | 0 | 3 |
| Starvation deaths | 1216 | 1240 |
| Townsfolk deaths other than old age | 0 | 0 |
| Towns lost | 0 | 0 |

## Limits
- One remembered foe per creature: with two unreachable foes it can alternate between them (a path search each time).
- A way round longer than the search range counts as no way.
- Allies are still counted when sizing up a foe even if they cannot reach it.
- A given-up foe stays ignored for its 300 ticks even if a way opens, unless it comes beside the defender or into spell range.
- The benchmark was run before the review fixes.
- Not watched on screen.
