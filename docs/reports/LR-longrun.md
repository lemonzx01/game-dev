# LR — long-run collapse: leashed herds starving (Claude Code, 2026-12-08)

## Problem
Realism preset, WorldReport opening (128 × 128, 120 animals, two towns of 10), seeds 1–4 × 240 days, on main and on MKT alike:
every world loses all its wolves (days 63–80) and rabbits (days 111–202); deer die out in 2–3 of 4. Towns grow from 10 to
77–175 people and stop only when their grounds hold no more house sites (days 90–150). One hour of play at x1 is 15 days
(x8: 120 days).

## Method
A scratch harness (not kept) runs the same opening and reads the event stream: births and deaths by species, cause and
killer; food eaten from the wild; the wild food stock; at each herbivore starvation the food within 8 tiles, season, last
action and the last day's actions; each spring/summer day whether a breeding female has a male in range. Ablations change
one thing at a time (4 seeds × 120–240 days each).

## Findings
1. **Wild food is never short at map level** (85–100% of capacity all run), yet herbivores starve in winter.
2. **Without wolves and towns the herbivores thrive** (deer 55 → 262–341 by day 150; rabbits 118–190; almost no
   starvation). Breeding works; mates are in range for 79–84% of breeding-female days.
3. **Without towns, wolves eat every herbivore by days 60–90, then starve** (predation 747 of 1,105 herbivore deaths).
   Predator–prey on its own has no stable balance. (Without towns the sheep also start away from the farm ring.)
4. **With towns, every starving deer and rabbit is a tamed animal.** Towns without wolves, 4 seeds × 120 days: 516 deer and
   609 rabbits tamed; starvation: tamed deer 256, tamed rabbits 308, wild deer and rabbits 0. 96–98% of starved herbivores
   die within 10 tiles of a town centre. On their last day they start to eat about 34 times, fail to find food 23 times,
   wander 90 times and eat nothing.
5. **Why:** a tamed animal is leashed to its town's grounds (radius 10): its food search and its moves stay inside, and it
   does not roam for food (`RoamsForNeeds` excludes tamed animals). In winter the grounds are grazed bare by the herd and
   the townsfolk, so the herd starves. Domestic sheep (leashed the same way, never tamed) starve the same way (96).
6. **Taming volume:** about 100 animals per world in 60 days on main (100 worlds: median 95, max 157), close to the number of
   herbivores at the start. Only wolves are born tamed (RaiseTame); deer and rabbit young of tamed mothers are wild.
7. **Two separate causes.** Wolves overhunting (finding 3) is a predator–prey balance problem of its own and is not fixed
   here (proposed as the next task). This branch fixes the second: leashed herds starving on bare grounds (findings 4–5).

## Fix (realism preset only; Default options unchanged)
`BodyConfig.HungryLeashExtra` (0 by default, 8 in `Realism.Apply`, canonical-hashed, 0–64). While a tamed or farm animal is
hungry (hunger at or above `EatStartNeed`), its leash is 8 tiles longer, so it can graze beyond grounds the herd has grazed
bare. Details:
- The longer leash also holds while the animal is still outside its usual leash, even when fed, so it can drink, flee and
  walk home without being pinned at the edge; a fed animal outside its usual leash heads home (`WanderStep`).
- Tamed animals now roam for food like wild ones (`RoamsForNeeds`) when the extra is on; the roam is bounded by the longer
  leash. With the extra at 0 they keep the old rule.
- A tamed animal's moves go through the animal leash (`WithinLeash` used the town radius for them before, ignoring the extra).
- Nothing new is saved (derived from position and vitals). State schema 29 → 30 because the canonical options changed.
  **MKT also uses 30: whichever branch merges second goes to 31 and regenerates the golden hash.**

## Results (WorldReport, realism preset, main vs this branch)
**60 days, seeds 1–100** (paired by seed; t = paired t statistic):

| | main | LR | t |
|---|---|---|---|
| starvation deaths | 3,354 | 1,253 | −11.8 |
| starvation share of all deaths | 13.3% | 5.1% | |
| wolves alive at day 60 | 626 | 857 | +4.4 |
| worlds without wolves | 6 | 2 | |
| predation deaths | 11,978 | 12,965 | +3.7 |
| sheep / rabbits / deer alive | 5,044 / 2,853 / 3,279 | 5,615 / 3,186 / 3,430 | +2.5 / +1.9 / +1.0 |
| people / houses / animals tamed | 6,699 / 3,042 / 9,980 | 6,741 / 3,070 / 10,286 | +1.3 / +1.1 / +1.6 |

**240 days, seeds 1–20:**

| | main | LR | t |
|---|---|---|---|
| starvation deaths | 2,303 | 769 | −6.5 |
| starvation share of all deaths | 15.6% | 5.0% | |
| rabbits alive / worlds without rabbits | 50 / 17 | 384 / 6 | +3.1 |
| deer alive / worlds without deer | 682 / 8 | 1,190 / 4 | +1.6 |
| sheep alive / worlds without sheep | 2,753 / 1 | 2,623 / 3 | −0.3 |
| wolves alive / worlds without wolves | 0 / 20 | 0 / 20 | |
| predation deaths | 2,854 | 3,478 | +4.6 |
| people / houses | 5,249 / 1,612 | 5,176 / 1,612 | −0.9 / 0 |

**Sheep: a trade-off to watch.** Sheep totals do not move (t −0.3), but flocks die out in 3 worlds on LR (seeds 1, 5, 13)
and 1 on main (seed 17, which survives on LR). Rerun of those seeds with causes and the wolf count over time:
- Seeds 5 and 13: on LR more wolves survive the summer (days 71–91: 11 and 10–18 wolves, against 0–2 and 5–11 on
  main; seed 5's last wolf dies about day 140 against day 90) and they keep eating the flock while it shrinks (sheep eaten 104 vs 68 and 79 vs 58; sheep starving 1 and 0 vs 20 and 10). Sheep births fall
  with the flock (160 vs 396, 80 vs 373). A hungry sheep that grazes outside its pen is easier for a wolf to reach, and
  the better-fed wolves last longer.
- Seed 1 is near extinction on both builds: main falls to 3–6 sheep from day 61 on and recovers only late; LR falls to
  1 by day 81 (fewer sheep eaten than on main, 34 vs 41, and fewer born, 22 vs 93).
This belongs with the predator–prey balance task; it is not a reason to keep herds starving.

**Step time.** The batch runs above ran ten at a time and their timings are not comparable. Timed one run at a time,
twice (seeds 5–7 × 30 days, mean of the daily figures): mean step on main 0.083 / 0.081 / 0.066 ms and 0.093 / 0.082 /
0.173 ms; on LR 0.081 / 0.080 / 0.066 ms and 0.087 / 0.352 / 0.071 ms. Daily p99 on main 0.31 / 0.27 / 0.27 ms and
0.38 / 0.26 / 1.37 ms; on LR 0.37 / 0.32 / 0.26 ms and 0.41 / 4.66 / 0.28 ms. The same build varies by 20% and more from
run to run (and one run in each build was disturbed by something else on the machine), so no change in step time can be
seen at this size; the clean first pass shows the same mean.

## Tests
`Tests/Simulation.Tests/LRTests.cs`, 10 cases on a small map whose only food lies 14 tiles from home: a hungry sheep and a
hungry tamed deer graze beyond the leash (never past leash + 8) and come back; with the extra off they stay; a fed animal
outside its usual leash keeps the longer leash and walks home step by step; a fed tamed animal at the far edge never leaves;
tamed animals roam for food only with the extra on; Body off gives no extra; save/load while outside continues identically;
preset and validation. Mutations caught: extra always on, extra always off, `RoamsForNeeds` reverted, no `Enabled` gate,
no hysteresis (the fed-outside case). Simulation.Tests 248/248; Game build 0 warnings; all 7 Godot acceptances pass.

## Review
A review workflow (correctness, determinism and save, tests) found: schema not bumped; `WithinLeash` ignoring the extra for
tamed animals; a fed animal outside its usual leash pinned at the edge (drink loop, flee only inward); missing tests for
the tamed hunger gate, `RoamsForNeeds` and the `Enabled` gate. All fixed in eea8138. Rejected after checking: tamed animals
roaming for thirst (bounded by the same leash, intended), lambs' homes drifting (unchanged by this branch).

## Not done here (for KNOWN_ISSUES at integration)
- **Wolves still die out on every long run** (finding 3): predator–prey has no stable balance. With this fix every wolf
  is gone between day 71 and day 141 on 20 worlds. PP took this up and was closed without a fix (owner decision C,
  2026-12-09); K36 in KNOWN_ISSUES, from `docs/reports/PP-predator-prey.md`.
- **Taming volume** (finding 6): about 100 animals tamed per world in 60 days. Owner's call whether that is intended (K37).
- Seed 1: 71–96 human exposure deaths over 240 days (seen on main and MKT; not investigated; K38).
- Towns grow until their grounds are full (COL, paused; noted on K21).
