# ISO: effects that fit the isometric map (Claude Code, 2026-12-08)

The owner asked to use the installed pixelfx effects in the game, then judged that they did not fit. The decision was
to keep only what fits and remove the rest, the pixelfx skill included.

## What was tried and dropped
I tried eight more pixelfx sheets: a puff on death, a heart on birth, a flower on recovery, a "!" on an alarm,
confetti for a finished house, a coin for a paid trader, dragon fire breath and wolf claw marks. On the daylight
isometric map they looked out of place:
- pixelfx bakes a wide additive glow into each sheet, which shows as a grey box over grass;
- the puff, heart, "!", confetti and coin, and the existing taming sparkle, are arcade pickups and labels, not things
  that happen in the world;
- the dragon's fire breath was dropped after review:
  - Antigravity's new dragon attack frame (`12-dragon.png`) already draws its own flame;
  - the effect started at the dragon's chest rather than its mouth, whichever way the dragon faced.

The status and level-up effects were never used: their sheets paint pixelfx's own stock character into every frame.

## What is in the game now
- A Firebolt is a fireball flying from the caster to the target, landing as a scorching impact.
- A Heal is a green ring.
- Melee hits depend on the attacker:
  - a wolf's bite leaves claw marks (new);
  - the dragon's attack is a scorching, orange-tinted hit on its target;
  - any other attacker lands a blunt hit.
- Taming, births, deaths, finished houses, payments and alarms show no effect; the event feed reports them.

The four sheets (`fireball`, `blunt-hit`, `heal-aoe`, `claw-swipe`) were re-exported from pixelfx commit 5294518 with
glow strength 0.3. Then `tools/art/trim_fx_glow.py` clears every pixel under alpha 40, removing the faint halo while
keeping the pixel shapes and translucent smoke.

## pixelfx removed
At the owner's request I moved the following to the Recycle Bin:
- the checkout `F:\Code\pixelfx`;
- the skill link `~/.claude/skills/pixelfx`.

I deleted the now-dangling links for Codex (`~/.agents/skills/pixelfx`) and Antigravity
(`~/.gemini/antigravity/skills/pixelfx`).

`AGENTS.md` and `docs/DEVELOPMENT_TOOLS.md` no longer point agents at it. The exported sheets, their `Assets/CREDITS.md`
rows and the MIT notice (`Game/Assets/Effects/LICENSE-pixelfx.txt`) stay.

## Tests
- `EffectsAcceptance` checks the following:
  - every sheet loads;
  - a Firebolt and a Heal play their effects, and taming plays nothing;
  - the dragon's attack plays at once, and a Firebolt still lands as exactly one impact;
  - a wolf's bite plays only claw marks;
  - birth, death, house, trade, alarm and taming events play nothing.
- All 7 Godot acceptances pass. The simulation is unchanged.
