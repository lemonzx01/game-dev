# K19 — A harmless predator hid a dangerous one

Measured with `Tests/WorldReport` (game opening, realism preset, 128×128 map, two towns, built-in species values), seeds
1–20 × 240 days, this branch against main 66244f4, the same command for both.

## Before
- KNOWN_ISSUES K19 (FIX-R4 review): only the nearest feared creature is considered, so a harmless predator can hide a
  farther dangerous one.
- The threat scan (`TryScanNearestThreat`) keeps one winner, the nearest feared creature. With Body on, FIX-R4 then drops
  that winner if it is distant and harmless: more than 4 tiles away, not of a kind that hunts people, not strong and not
  after this person. Nothing else is looked at in that think, and the next look comes after the calm 10 ticks.
- So a villager 5 tiles from an idle wolf kept working while a dragon 8 tiles away came on, though FIX-R4 says a dragon is
  feared at any distance. With main's ranking put back, the new test `K19 an idle wolf nearer than a dragon no longer
  hides the dragon` fails: the villager starts no flight in 12 ticks.

## Fix (Body on only; default options unchanged)
- The threat scan ranks each feared creature before comparing distances:
  - 0: matters to everyone of this kind here: close (4 tiles or less), strong, or of a kind that hunts this kind;
  - 1: hunting or fighting someone of this kind;
  - 2: distant and harmless.
  The lowest rank wins, then the nearest, then the lower id. The rank sits above the distance in the scan metric
  (`ThreatRankStep`, 2^32); flight uses the true distance.
- The rank uses only what the shared per-cell scan may use (the cell, the kind, the town), so townsfolk on one cell still
  share one scan. Whether a rank-1 creature is after this person is decided afterwards, per person, by FIX-R4's check, so
  the rule is unchanged: a wolf fighting a neighbour is still overlooked by everyone else.
- With Body off every rank is 0 and the scan is the old one.
- Sleepers notice only within `AwareDistance` (R1; 2 tiles by default). While that is within flee range, everything a
  sleeper can notice ranks 0, so the nearest of it wins the shared scan, as before. If `AwareDistance` is set beyond flee
  range, a sleeper counts only what it can notice, in a scan of its own that is not shared, so a farther creature it
  cannot notice no longer hides a nearer one it can (`ThreatReach`). With the default options this path is never taken.

## Tests
Group K19 (8 cases):
- the dragon behind an idle wolf;
- two townsfolk on one cell both flee it;
- a wolf fighting this person outranks a nearer idle one or one busy with a deer, while to a neighbour on the same cell it
  is still overlooked;
- FIX-R4 unchanged: an idle wolf alone at 5 tiles is left alone and remembered, and one at 4 tiles is close and fled;
- a sleeper that notices beyond flee range (`AwareDistance` 6) finds the wolf fighting it at 5 tiles, not the dragon
  at 8 that the awake neighbour on its cell sees first, and the two picks are not shared;
- Body off unchanged: the nearest is the threat;
- saved and loaded worlds stay equal to the live one, with saves made while threat scans are paused between ticks
  holding a ranked best so far (one candidate per scan slice).

Each rule was checked by breaking it on purpose; every one of these broke at least one K19 test:

| Mutation | Fails |
|---|---|
| No rank in the scan (main's ranking) | dragon behind wolf, shared cell, busy wolf |
| Rank 1 dropped (a wolf fighting a person ranks as harmless) | busy wolf |
| Rank applied with Body off | Body off |
| Strength not ranked | dragon behind wolf, shared cell |
| Per-person check dropped (a wolf fighting a neighbour feared by all) | busy wolf |
| Rank 1 for a creature busy with anything | busy wolf (the wolf busy with a deer) |
| Four tiles is not close | wolf at 4 tiles |
| No reach for sleepers | sleeper |
| The scan ignores the reach | sleeper |
| The sleeper's own scan shared | sleeper |
| The reach for the awake too | sleeper (the awake neighbour) |
| The rank of a paused scan's best lost on load | save and load |

The last six were added after the review (see Review below).

Full suite: 276/276 (main 268 + 8). Game build: 0 warnings. Godot acceptance scenes: 7/7 pass, on 3e62b18 and again on
1b2aea7 (28b51a0's code, rebuilt).

## After
Realism preset, seeds 1–20 × 240 days, main 66244f4 → this branch (run on 3e62b18, and again on the final code 28b51a0,
with the same worlds):

| Criterion | main | K19 | Needed | Met |
|---|---|---|---|---|
| 1. A dangerous creature behind a harmless one is fled; two on one cell both flee | | tests pass | tests | yes |
| 2. FIX-R4 unchanged | | its tests pass unchanged | unchanged | yes |
| 3. Golden hash, save schema, existing tests | | unchanged, all pass | unchanged | yes |
| 4. Saved and loaded worlds equal the live one across the scan | | test passes | test | yes |
| 5. Worlds without deer / sheep / rabbits on day 240 | 6 / 2 / 5 | 6 / 2 / 5 | at most 8 / 4 / 7 | yes |
| 5. Starvation share of all deaths | 5.1% | 5.1% | at most 10.1% | yes |
| 5. Both towns lived in on day 240 | 20 worlds | 20 | at least 20 | yes |
| 5. People alive on day 240 | 5,202 | 5,202 | at least 4,682 | yes |
| 6. Mean step time, seeds 1–3, one run at a time | 0.3869 ms | 0.3785 ms (−2.2%) | at most +10% | yes |

- **The 20 worlds are identical to main.** Every daily CSV row (all columns except step time) and every end-of-run
  summary match, including flee starts (3,477,167) and deaths by cause. The same on the final code 28b51a0.
- Why they are identical: with the built-in species, nothing in the opening can rank 0 beyond 4 tiles or rank 1.
  - No creature hunts people: wolves hunt deer, sheep and rabbits.
  - None fights people: only dragons fight back when hurt, and the opening has none (no dragon alive on any day of
    the 20 worlds).
  - None is strong.
  So every feared creature within 4 tiles ranks 0, every one beyond ranks 2, and the ranked pick is always main's
  nearest.
- Guards do fight wolves (1,256 Defend starts on main), but a wolf does not fight back, so it stays at rank 2.
- So the change shows in the tests. In the game it applies when a dragon or another strong creature, or a creature that
  hunts or fights people (a dragon fighting back, or a modded species), comes near a town.
- Step time (criterion 6), on the final code 28b51a0: seeds 1–3 × 240 days, one run at a time with no other simulation
  or test running, alternating with main within each seed. Mean step time 0.3785 ms against main's 0.3869 ms (−2.2%);
  per seed −1.2%, +4.6% and −8.8%. The worlds being identical to main's, that spread is run-to-run noise on this
  machine. Each timed run produced the same world as the 20-world runs.

## Still open
- The guards' town-threat scan is also nearest-only: a wolf in the grounds still hides a dragon from a guard's outmatch
  check and alarm. Ranking it by strength changes how guards pick fights, so it is left for the owner.
- When a dangerous creature wins the scan, a nearer harmless one is not remembered in that think, so a walk home may not
  detour round it.
- Two creatures each busy with a person: the nearer one, busy with a neighbour, still hides the farther one fighting this
  person until that one comes within 4 tiles (then it ranks 0).
- By design, a strong creature in sight ranks above one fighting this person from 5 to 8 tiles away. So the person
  flees the strong one, possibly towards the attacker, until the attacker comes within 4 tiles (then it ranks 0 and,
  being nearer, wins).

## Review
A review by separate Claude Code agents (2026-12-10) found no fault with the default options. Its five findings and what
was done:
- With `AwareDistance` set beyond flee range, the shared ranked pick could be a farther strong creature that a sleeper
  cannot notice. The sleeper would drop it and miss a nearer creature fighting it, which main's nearest pick would have
  found. Fixed: such a sleeper ranks only what it can notice, in a scan of its own (see Fix). There is a new test, and
  four mutations of the rule each break it.
- The report gave the wrong reason why the 20 worlds are identical (it said guards' fights with wolves). Corrected
  above: no creature in the opening hunts or fights people, and none is strong.
- The save-and-load test never saved while a threat scan was paused, so the ranked best a paused scan stores was not
  covered. It now uses one candidate per scan slice and checks that such saves happen. A mutation that drops the rank
  on load breaks it.
- No test pinned the 4-tile edge of "close". There is a new case, and changing `<=` to `<` breaks it.
- Step time (criterion 6) was not yet measured; it was measured afterwards (After, criterion 6: met).
