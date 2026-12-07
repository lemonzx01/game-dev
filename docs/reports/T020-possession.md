# T020 possession

## What the player can do
- Click a creature, press P. WASD walks, E eats or drinks, R attacks, T casts Firebolt, H heals, Y feeds an animal, Z rests, X leaves.
- Any living creature, animals and the dragon included (owner, 2026-11-25). Only what its species can do works.
- While played, the creature takes no decision of its own and does not fight back by itself. Its needs, wounds, fever, age and death go on. After X the same creature (same id, memories, skills) goes back to its AI.
- God tools are off while playing. The camera follows.

## Rules
- Commands `Possess`, `Release`, `Move`, `Interact` need Player mode and the `Possess` grant; actions reuse the AI's own functions and costs.
- Walking follows the species' speed. Actions have a delay that stays with the body, so leaving and retaking skips nothing.
- A possessed member does not migrate, is not counted as a defender, and is not pulled out of a rest by a town alarm.
- Schema 26: older saves are rejected.

## Verification
- 202/202 test groups (9 T020 scenarios: taking over a sleeper, reader, builder, carrier and a feverish creature, including save/load on every tick for 400 ticks with commands queued, a switch of body and a death).
- 7 Godot acceptances, including a new one that plays the dragon; save/load sweep 4 x 4,468 round trips (the sweep sends no player commands). Both ran before the last one-line cooldown guard; tests and the possession acceptance were re-run after it.
- Review agents (self-run, A009): release/retake skipping delays, feeding without the taming delay, no self-heal, eating without a delay, and a second hit right after the AI's own. All fixed.
- Not seen on screen or tried with a real keyboard by a person.

## Known limits
- Children can attack when played, although their AI would not.
- Feeding can be refused briefly if the creature's AI had just failed to reach work (shared delay).
- A guard or trader taken over keeps the job; a trader walks home after release.
- No talking, items or click-to-move.
