# LR — long-run collapse (diagnosis in progress)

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

## Findings so far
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
