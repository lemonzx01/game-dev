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
- After Antigravity's review (db9f539; see Review):
  - A threat pick used after it won is used only while it still matters as much: its rank now, at the distance it was
    seen at, is no higher than when it won (`StillRanks`). Otherwise the scan runs again. This covers a neighbour's
    shared pick taken later in the tick (a dragon that stopped fighting in its own Think in between), a scan finished
    over several ticks (a strong dragon wounded meanwhile), and a scan paused in a save. A save from before K19 holds a
    bare distance there, read as rank 0, so its paused pick is checked the same way. In a scan finished within the tick
    the rank is the one just counted, and in the opening ranks follow distance alone, so nothing changes there.
  - When a sleeper's reach is its own (`AwareDistance` beyond flee range), lying down drops a threat scan begun awake,
    and the scan starts again within the sleeper's reach.
  - A creature whose target is dead is busy with nobody (rank 2).
  - Loading rejects a paused threat scan whose best is not a rank 0–2 above a distance (or nothing yet). Main does not
    check this field at all. The check is of the format only: a well-formed but wrong best still loads, as on main.
- After the review of db9f539 (a8a676d; see Review):
  - A threat scan runs again once at most. The scan that ran again uses its pick as it is, so a pick whose rank keeps
    changing cannot keep a person from deciding. That a scan has run again is kept in the paused scan (the cursor's
    extra count, which only the mate scan used), so it is saved, and the save format is unchanged.
  - The new scan on lying down is now a rule of `SetResting`: a paused threat scan starts again whenever falling asleep
    or waking changes the actor's reach. That also covers a sleeper woken into a fight (`StartFight`), which keeps its
    paused scan. Other wakings drop the scan anyway (`StartIdle`) or follow a finished one. `Sleep.cs` is main's again.
  - A pick used later must also have been seen within the actor's reach. A sleeper's scan paused in a save from before
    these fixes can hold a creature the sleeper cannot notice. It used to be dropped in silence, hiding a nearer one;
    now the scan runs again.
- After the fourth review and Antigravity's follow-up (4904f36; see Review):
  - A neighbour's shared pick that counts for less by now is refused before anything of the reader's own is touched:
    a scan of the reader's own that is paused goes on where it was, with its mark that it has run again. Before, the
    reader's paused scan was dropped first, so after a refused pick the reader started over and could run again once
    more.
  - When falling asleep or waking changes the reach, all of the paused threat scan goes, picks pending beside it
    included, as when an action ends (`StartIdle`). No build writes such picks beside a threat scan, which is a
    think's first scan. A hand-made save may hold them, and left behind they made the world differ for two ticks
    from one saved and loaded right then.

## Tests
Group K19 (30 cases):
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

Added after Antigravity's review (the busy-wolf case also gained two parts: the neighbour takes the pick from the shared
scan, and in real ticks the one the wolf fights flees it from the shared pick while the other does not):
- a sleeper's reach includes its edge: a wolf fighting it from exactly `AwareDistance` (6) is found;
- someone walking home to bed is awake, so the reach is not theirs: the dragon is seen first;
- a strong creature fighting a neighbour is still not overlooked by a bystander (FIX-R4's rule comes before "busy");
- a wolf whose target is dead is busy with nobody, so it no longer hides the one fighting this person;
- a neighbour's shared pick that matters less by the time it is taken (the dragon stopped fighting) is scanned again,
  with the test hooks and in real ticks (one-tick commitment, so the dragon's Think falls between the two townsmen's);
- a scan over several ticks whose pick, a strong dragon, is wounded before the scan ends runs again and finds the
  dragon fighting this person, where the old pick would have been overlooked and left no threat at all;
- lying down at night with a threat scan paused on a dragon the sleeper cannot notice (`AwareDistance` 6) starts the
  scan again, and the wolf fighting the sleeper is fled within 10 ticks; with the default reach the paused scan is kept;
- a scan paused holding an idle wolf, from a save from before K19 (the bare distance), ends on the dragon as from K19's
  own save; a paused best at −5, 2^31 + 5, rank 3 or `long.MaxValue` does not load.

Added after the review of db9f539 (five new cases, and four of the cases above made stricter):
- a scan over several ticks whose pick comes to matter more by its end (an idle wolf that turns on this person) is
  kept: the scan is not run again, and the wolf is fled;
- a pick is ranked again at the distance it was seen at: a wolf seen 4 tiles off that is farther away by the scan's
  end is not scanned for again, and the person reacts to it;
- a pick whose rank changes every tick (a dragon forced strong and weak in turn) does not keep the scan from ending:
  it runs again once, the person reacts to the dragon within 16 ticks, and a world saved just after the scan ran again
  loads;
- a sleeper woken into a fight with a scan begun asleep (`AwareDistance` 6): the scan is dropped; with the default
  reach it is kept (what the woken one then does is checked since the fourth review, below);
- a sleeper's paused scan as an old save holds it, with a dragon beyond the sleeper's reach as its best: the scan runs
  again, and the first thing the sleeper starts is the reaction to the wolf fighting it;
- stricter: the reach is counted in steps and ends at its edge (an unhurt dragon one tile past it, and one 5 tiles
  across but 9 steps away, are not picked); someone resting awake is not asleep; the two cases on a scan over several
  ticks (the wounded dragon, the save from before K19) run at night and by day, and need the reaction to be the first
  thing the person starts (a person who overlooks the pick starts Sleep at night and Read by day, and the old checks
  caught a missing recheck only at night); the load check takes a best at metric 0 and at rank 2 with the largest
  distance, and rejects a metric where there is no best yet.

Added after the fourth review and Antigravity's follow-up (nine new cases, and six of the cases above made stricter):
- with `AwareDistance` within flee range (2, the default, and 4, flee range itself) a sleeper's scan is everyone's: it
  ends within the tick on the unhurt dragon 8 tiles off, as the awake neighbour's does, alone and after the
  neighbour's shared pick;
- a sleeper's reach is asked at the distance its pick was seen at: a wolf fighting the sleeper, seen exactly 6 steps
  off and 7 steps off by the scan's end, is kept; the scan does not run again, and the sleeper reacts to the wolf;
- a scan started again because its pick died has not used up its one run-again: the new scan's pick, a strong dragon,
  is then wounded, and the scan runs again and finds the dragon fighting this person;
- a pick that dies during the second run starts the scan again with the mark kept: the third run's pick is used as it
  is, and the scan starts again twice in all, not three times;
- the mark goes with its scan: three looks in a row each run again exactly once;
- a neighbour's shared pick that counts for less is not taken, and the reader's own paused scan goes on where it was,
  still marked: it ends two ticks later, and the reader flees the dragon then;
- a neighbour's shared pick that counts as much as when it was taken is used at once, whatever its rank: an idle wolf
  5 tiles off (rank 2) that one townsman's scan ends on is taken by the other on that tick, who scans nothing itself;
- picks pending beside a paused threat scan, as a hand-made save could hold them, go with the scan when lying down or
  being woken into a fight changes the reach, and a world saved and loaded right after stays equal to the live one
  for the 6 ticks checked;
- a think paused in a later scan (a guard's look over the town's grounds) is kept as it is when its owner lies down,
  where a sleeper's reach is its own;
- stricter:
  - the two cases on a scan over several ticks (the wounded dragon, the save from before K19) also check the way to
    the reaction: the scan is seen to have run again (from K19's own save, not to have), and the wounded dragon's case
    reacts within 8 ticks of the wound;
  - lying down keeps the paused scan at `AwareDistance` 4 as well as 2;
  - the case on being woken into a fight also checks what the woken one does: drawn into a fight with the dragon it
    could not notice asleep, while the wolf goes on fighting it, the first thing it starts is the reaction to the
    dragon, within 10 ticks;
  - in the sleeper's old save the dragon is kept awake, so the reach asked is the sleeper's and not the pick's;
  - the case on a rank that keeps changing checks that the restart is marked, and that a world saved just after the
    scan ran again and then loaded stays equal to the live one tick for tick.

Each rule was checked by breaking it on purpose: 69 mutations, each applied alone to a copy of 4904f36's code. The
table lists the cases that then fail at a check that is not a setup check (a case that only fails to set up is not
counted). 66 mutations break at least one case:

| Mutation | Fails | Since |
|---|---|---|
| No rank in the scan (main's ranking) | dragon behind wolf, shared cell, busy wolf, sleeper, default sleeper, reach edge, walking to bed, dead target, shared pick, rank keeps changing, dead pick in the second run, save and load | first version |
| Rank 1 dropped | busy wolf, dead target, shared pick, rank keeps changing | first version |
| Rank applied with Body off | Body off | first version |
| Strength not ranked | dragon behind wolf, shared cell, sleeper, default sleeper, walking to bed, strong and busy, look after look, save from before K19 | first version |
| Per-person check dropped | busy wolf, sleeper, reach edge, dead target, shared pick, pick matters less, pick matters more, reach at the distance seen, rank keeps changing, dead pick, then a lesser one, dead pick in the second run, lying down, sleeper's old save | first version |
| Rank 1 for a creature busy with anything | busy wolf | first version |
| Four tiles is not close | wolf at 4 tiles | first review |
| No reach for sleepers | sleeper, reach edge, lying down, woken into a fight, pending picks, sleeper's old save | first review |
| The scan ignores the reach | sleeper, reach edge, lying down, sleeper's old save | first review |
| The sleeper's own scan shared | sleeper | first review |
| The reach for the awake too | sleeper, walking to bed | first review |
| The rank of a paused best lost on load | save from before K19, save and load | first review |
| A used pick is not checked again | shared pick, pick matters less, dead pick, then a lesser one, look after look, sleeper's old save, save from before K19 | second review |
| Not checked when a scan over several ticks ends | pick matters less, dead pick, then a lesser one, look after look, sleeper's old save, save from before K19 | second review |
| A neighbour's shared pick not checked | shared pick, lesser shared pick | second review |
| No new scan when the reach changes | lying down, woken into a fight, pending picks | second review |
| A new scan at every falling asleep or waking | lying down, woken into a fight | second review |
| The reach's edge left out | reach edge | second review |
| The reach applied to someone walking to bed | walking to bed, lying down, woken into a fight, pending picks | second review |
| A dead target still makes the creature busy | dead target | second review |
| Busy checked before strong | strong and busy | second review |
| A rank per person, not per kind | busy wolf, dead target | second review |
| No load check of a paused best | save from before K19 | second review |
| A pick kept only at the same rank | pick matters more | third review |
| No check of a rank-0 pick | pick matters less, dead pick, then a lesser one, look after look, sleeper's old save, save from before K19 | third review |
| Checked at the distance now | distance seen | third review |
| A pick that counts for less ends the scan with nothing | pick matters less, rank keeps changing, dead pick, then a lesser one, look after look, sleeper's old save, save from before K19 | third review |
| The reach it was seen in not checked | sleeper's old save | third review |
| Run again without limit | pick matters less, rank keeps changing, look after look, save from before K19 | third review |
| The run-again mark lost when the scan pauses | rank keeps changing, dead pick in the second run, look after look | third review |
| The second pick also checked (no limit in effect) | rank keeps changing, dead pick in the second run, look after look | third review |
| A new scan only on falling asleep | woken into a fight, pending picks | third review |
| A new scan only on waking | lying down, pending picks | third review |
| The reach one tile longer | reach edge | third review |
| The reach counted across, not in steps | reach edge | third review |
| The reach applied to anyone resting | walking to bed | third review |
| The load check passes any metric without a best | save from before K19 | third review |
| The load check rejects a best at metric 0 | save from before K19 | third review |
| The load check passes a rank above 2 | save from before K19 | third review |
| The load check passes a distance above an int | save from before K19 | third review |
| The run-again mark lost on load | rank keeps changing | third review |
| Lying down or waking drops only the cursor, the pending picks are left | pending picks | fourth review |
| A refused shared pick still drops the reader's own scan | lesser shared pick | fourth review |
| A reader whose scan has run again takes a shared pick unchecked | lesser shared pick | fourth review |
| A refused shared pick ends the reader's look with no threat | shared pick, lesser shared pick | fourth review |
| A shared pick is checked without its rank | shared pick kept | fourth review |
| Any restart uses up the run-again, a dead pick's too | dead pick, then a lesser one | fourth review |
| A restart for a dead pick drops the mark | dead pick in the second run | fourth review |
| The run-again starts from the pick that counts for less | pick matters less, dead pick, then a lesser one, look after look, sleeper's old save, save from before K19 | fourth review |
| The mark not cleared with the paused scan and read from whatever the cursor holds (it outlives its scan) | look after look | fourth review |
| A second pick that counts for less ends the scan with no threat | rank keeps changing, dead pick in the second run | fourth review |
| Two run-agains allowed | rank keeps changing, dead pick in the second run, look after look | fourth review |
| The run-again waits for the usual think interval | pick matters less, rank keeps changing, sleeper's old save, save from before K19 | fourth review |
| A paused threat scan that has run again does not load | rank keeps changing | fourth review |
| The mark kept outside the save and the hash | rank keeps changing | fourth review |
| StillRanks: a sleeper's reach is AwareDistance whatever it is | default sleeper | fourth review |
| StillRanks asks the pick's reach, not the actor's | sleeper's old save | fourth review |
| StillRanks asks the reach at the distance now | reach at the distance seen | fourth review |
| StillRanks leaves out the reach's edge | reach edge, reach at the distance seen | fourth review |
| A sleeper's own reach from flee range itself | default sleeper, lying down | fourth review |
| A sleeper's own reach whatever AwareDistance is | default sleeper, lying down, woken into a fight | fourth review |
| Lying down or waking starts again a scan of any phase | later scan | fourth review |
| Waking into a fight loses the think that was due | woken into a fight | fourth review |
| Waking into a fight puts the next think off | woken into a fight | fourth review |
| StartFight sets the action before waking | woken into a fight, pending picks | fourth review |
| The reach is read after waking or falling asleep | lying down, woken into a fight, pending picks | fourth review |

- Three mutations change nothing a case could see, and none can:
  - One drops the run-again mark where a scan is put off because the tick's visits have run out (the 42nd of the
    earlier list). Decisions run only while the tick has visits left, and the threat scan is a decision's first scan,
    so a threat scan never takes that branch. The mark is carried there so the branch keeps the paused scan whole.
  - One leaves the mark behind when the paused scan is cleared, and one reads the mark from whatever the cursor holds.
    Either alone changes nothing: the mark is read only from a paused threat scan and is cleared with it, so each
    guard covers for the other. With both, the mark outlives its scan; that mutation is in the table.
- The two cases on a scan over several ticks run at night and then by day, and a case stops at its first failed check.
  With their night runs taken out, the day runs alone still fail for each of the four mutations of the recheck (a used
  pick not checked again, not checked when a scan over several ticks ends, no check of a rank-0 pick, a pick that
  counts for less ends the scan with nothing). Repeated on 4904f36's code.
- "Since" is the review the mutation was written for: 6 for the first version, 6 after the first review, 11 after
  Antigravity's (the message of commit db9f539 says 12; there were 11), 19 after the third (the 42nd included) and 27
  after the fourth and Antigravity's follow-up. Earlier runs were on the code of their time; this run repeats them all
  on 4904f36's code.

Full suite: 298/298 (main 268 + 30), the pinned golden hash included, on 4904f36. Game build: 0 warnings. Godot
acceptance scenes: 7/7 pass, on 3e62b18, on 1b2aea7 (28b51a0's code, rebuilt), on db9f539, on a8a676d's code (18ab8e5
changes one test only) and on 4904f36.

## After
Realism preset, seeds 1–20 × 240 days, main 66244f4 → this branch (run on 3e62b18, on 28b51a0 after the first review,
on db9f539 after Antigravity's, on a8a676d after the third and on 4904f36's code after the fourth, with the same worlds
each time):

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
| 6. Mean step time, seeds 1–3, one run at a time | 0.6457 ms | 0.5915 ms (−8.4%) on 4904f36; −2.2% on 28b51a0 (below) | at most +10% | yes |

- **The 20 worlds are identical to main.** Every daily CSV row (all columns except step time) and every end-of-run
  summary match, including flee starts (3,477,167) and deaths by cause. The same on 28b51a0, on db9f539, on a8a676d and
  on 4904f36's code (20 of 20 each time; 18ab8e5 changes one test only). The last run's build was made from the working
  tree shortly before the commit: its `Simulation` source is 4904f36's without the test reader `PausedScanForTest`,
  three lines that no world run calls.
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
- Step time (criterion 6) was measured on 28b51a0: seeds 1–3 × 240 days, one run at a time with no other simulation
  or test running, alternating with main within each seed. Mean step time 0.3785 ms against main's 0.3869 ms (−2.2%);
  per seed −1.2%, +4.6% and −8.8%. The worlds being identical to main's, that spread is run-to-run noise on this
  machine. Each timed run produced the same world as the 20-world runs. The later commits produce the
  same worlds. Antigravity's follow-up asked for it on the final code, because `StillRanks`
  and the second run were added after 28b51a0. Measured on 4904f36's code on 2026-12-12 the same way: 0.5915 ms
  against main's 0.6457 ms (−8.4%; per seed −15.1%, −2.3%, −9.9%), each timed world the same as main's. The machine ran
  main slower that night than in the first measurement, so only the ratio compares; the worlds being identical, the
  gap is again noise. Criterion 6 is met on the final code.

**Recheck by Antigravity** (2026-12-16; branch `review/K19c-antigravity`, a3d1db4, of 8b7fb30): approved, no code or
test finding. Two Low findings on these documents, both corrected: step-time notes from before the last measurement,
and the last bullet of "Still open".

## Still open
- The guards' town-threat scan is also nearest-only: a wolf in the grounds still hides a dragon from a guard's outmatch
  check and alarm. Ranking it by strength changes how guards pick fights, so it is left for the owner.
- When a creature that ranks higher wins the scan, a nearer harmless one is not remembered in that think, so a walk home
  may not detour round it. That includes a winner busy with a neighbour on the same cell: the bystander overlooks it,
  so gains nothing over main, but loses main's detour round the nearer one and may flee it later on passing within 4
  tiles (a probe in the review of db9f539: one flight, where main had none). Remembering more than the winner would
  change the shared scan's single pick, so it is left.
- Two creatures each busy with a person: the nearer one, busy with a neighbour, still hides the farther one fighting this
  person until that one comes within 4 tiles (then it ranks 0).
- By design, a strong creature in sight ranks above one fighting this person from 5 to 8 tiles away. So the person
  flees the strong one, possibly towards the attacker, until the attacker comes within 4 tiles (then it ranks 0 and,
  being nearer, wins).
- A scan over several ticks decides on the distance it saw at the visit, not the distance when it ends; main does the
  same. It needs a crowded town on a tick that runs out of visits (in seed 1, from about day 95) and a creature near the
  4-tile line or `AwareDistance`; the next look comes within 10 ticks. If wanted, it is a task of its own, for main too.
- A pick is checked again only for mattering less. A creature it beat earlier in a scan over several ticks that has
  since come to matter more is not looked at again until the next scan (main does not rank at all). Antigravity's
  follow-up adds a case of the same kind within one tick: with a modded species that townsfolk fear and that lives
  among them, one of it that starts fighting a neighbour on the same cell after the pick was shared is not looked at
  again either. It cannot happen with the built-in species.
- A scan runs again once only. If the second pick also counts for less by the time that scan ends, it is used as it
  is, and FIX-R4's check may then overlook it for that think, where main, which does not rank, would have taken the
  nearest. It needs a scan over several ticks and a creature whose strength or fight changes twice, each time in step
  with it. Only test hooks have produced that.
  - The fourth review built the worst case: one candidate a slice, a dragon's health set before every tick so that
    its rank falls twice in step with the scan, and a penned wolf fighting the person. The person reacted to neither
    in 300 ticks, where main flees the wolf on the third tick. With a wolf free to come on, the flight came on tick 6
    in place of main's tick 3.
  - How rare: the whole suite on 18ab8e5 made 554,266 threat scans, with 6 run-agains and 1 second pick that no
    longer ranked. One seed × 60 days of the opening made 2,966,722 threat scans, and none of them was paused.
  - Running again without limit, as db9f539 did, could keep a person from ever deciding.
  - The reviewer's rule, tried in its own copy (289/289 there): the scan that runs again takes what is left of the
    tick's visits, so it nearly always ends in the tick it starts and its pick cannot be out of date. It is not taken
    in this round. It changes how a tick's visits are shared (one actor may use up what is left, once per look), and
    four of the cases above rely on a second run that spans ticks and would have to be rebuilt on a tight budget. It
    is left as a follow-up for the owner to decide.
- A save written by 1b2aea7 or db9f539 (neither is merged) just after a sleeper was woken into a fight keeps a scan
  that was counted under the sleeper's reach. Loaded here, that scan is finished as it is: in the fourth review's probe
  the woken one first fled 12 ticks after the hit, where the same moment played on this build takes 2 and main 1. The
  restart on waking covers this build's own play and saves. A check at load cannot tell such a scan apart (it holds no
  best and no record of the reach), and storing the reach would change the save format.
- The load check of a paused scan's best is of the format only. A best that is well formed but wrong (the wrong
  creature, or a distance it was never seen at) loads and may win that one scan, as on main.
- A shared pick that is no longer valid for the reader (its creature dead or out of the reader's range), as against
  one that only counts for less, still clears the reader's paused scan and its mark before the entry is dropped, as on
  main. Found by a reading of 4904f36 on 2026-12-11 (a Claude Code agent; nothing was run). For
  people no way to it was found in a real tick: thinking comes after all moves and deaths, and a death or a taming
  empties the shared picks. For livestock and tamed animals there is one (Antigravity's recheck): a tamed wolf or
  dragon threatens them only while it fights (K34), and can stop between two readers' thoughts in one tick. They never
  carry K19's mark, so it is main's behaviour with K34. Not changed, so that worlds with Body off stay main's.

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

### Second review: Antigravity (2026-12-10)
Antigravity reviewed 1b2aea7 on its own branch `review/K19-antigravity` (commit 5166c9b,
`docs/reviews/2026-12-antigravity-review-K19.md`): six findings, four rated Medium and two Low. It ran 276/276 in its own
copy, with probes outside the repo. Separate Claude Code agents then checked each finding against the code and main,
with probes in their own copies (one agent per finding, and a critic). All six are real. All were rated Low: none can
happen in the opening (no dragons, no creature hunts or fights people, none is strong, `AwareDistance` 2), and each needs
dragons the player spawns, non-default options or a save from before K19. Fixed in db9f539:
1. A neighbour can take the shared pick as it was: a creature that starts or stops hunting or fighting in its own Think
   does not clear the scan cache. It needs at least two wounded dragons fighting townsfolk of one town and an exact id
   order, and the old pick gives main's choice for that think. Fixed by `StillRanks`. Antigravity's fix, clearing the
   cache on every start, stop or change of a hunt or fight, was not taken: such changes happen all the time in the
   opening (wolves' hunts, guards' fights), and on a crowded test world with the default options it changed the end
   state.
2. A scan over several ticks decides on the distance seen at the visit. That part is main's (Still open). K19's own part
   is the rank seen at the visit (a strong dragon wounded before the scan ends): fixed by `StillRanks`. Antigravity's
   fix, the distance at the end, brings back K19's own fault in one case (a sleeper overlooks an unhurt dragon 7 tiles
   away where main and K19 flee the wolf).
3. With `AwareDistance` beyond flee range only, lying down during a scan begun awake kept counting what the sleeper
   cannot notice: a K19 regression, never in the opening. Fixed: a new scan on lying down, only where the reach differs.
   Dropping the scan on every lying down, as proposed, changes behaviour with the default options; a reach check when the
   scan ends, its second part, still fails when the winner moves into reach.
4. A paused scan's best changed meaning (a rank above a distance) while the save schema stayed 32, and loading does not
   check it. From a save made before K19 with a scan paused holding a harmless creature, that creature kept the lead and
   was then overlooked. Fixed by `StillRanks` (the old pick is checked when the scan ends) and a load check of the stored
   best (main has none). The schema bump proposed was not taken: it changes every state hash, the pinned golden hash
   included, and makes every existing save fail to load (acceptance 3).
5. A creature whose target died earlier in the tick still ranked as busy with it; main is no better. Fixed as proposed:
   the target must be alive.
6. The busy-wolf case neither stepped the world nor read the shared pick. Both parts added.

The critic found two more gaps in the tests (nothing pinned the reach's edge, or "strong" before "busy"); both have
cases now. It found no other fault.

### Third review: Claude Code agents, of db9f539 (2026-12-10)
Four reviewers, each from its own angle and in its own copy, and a skeptic on the one finding rated above Low. They
re-ran the K19 group (16/16) and the full suite (284/284) on clean copies of db9f539, and confirmed the opening
unchanged (seed 1 × 60 days: the rank recheck was asked 553,539 times and never failed; hash, daily rows and summary
equal main's). They found no fault with the default options or in the opening. The three faults in the rules are
Low: each needs non-default options, a modded species, a test hook or a save from before the fix. The rest are gaps in
the tests. What was done (a8a676d, 18ab8e5):
- A pick whose rank changes in step with a scan over several ticks restarted the scan every time, so the person never
  decided (forced with a test hook; main and 1b2aea7 decide). Fixed: the scan runs again once.
- A sleeper woken into a fight kept the scan it began asleep, which had passed over what a sleeper cannot notice. It
  needs `AwareDistance` beyond flee range, no noise, and a creature that fights back when hit yet fears something:
  only dragons fight back, and by default they fear nothing. The comment in `BeginSleep` said this could not happen.
  Fixed: the rule moved into `SetResting`.
- A sleeper's paused scan in a save from main or 1b2aea7 can hold a best beyond its reach. That best was then dropped,
  hiding a nearer creature fighting the sleeper for one more look. Fixed: a pick must have been seen within reach.
- Tests: the two cases on a scan over several ticks caught a missing recheck only because they ran at night (the
  skeptic confirmed it, and rated it Low as a fault of the tests alone). Nothing pinned one tile past the reach, a
  reach counted across instead of in steps, a reach for anyone resting, `<=` against `==` in the recheck, the distance
  the recheck uses, or the load check's branch for no best yet. All have cases now (Tests).
- Left as they are, and listed under Still open: the bystander's lost detour, and the load check being of the format
  only (the test's name no longer says "damaged").

### Antigravity's follow-up review, of 3f11d32 (2026-12-10)
Antigravity reviewed 3f11d32 on its own branch `review/K19b-antigravity` (commit ccb44e9,
`docs/reviews/2026-12-antigravity-review-K19-followup.md`): approved, with two Low follow-ups. It found the six findings
of its first review fixed or declined for sound reasons, the default options and the opening unchanged, and the 13
cases added since 1b2aea7 proving what their names say. It ran 21/21 and 289/289 in its own copy, with probes outside
the repo. It did not run the game build, the Godot scenes or the 20 worlds. The two follow-ups:
1. A second pick that counts for less was still shared, and a neighbour that tried it lost its own paused scan and its
   mark before refusing it, so that neighbour started over and could run again once more. Its probe: two townsfolk on
   one cell, the second's flight 3 ticks late. The fourth review below found the same; in its probes the look took
   3R − 2 ticks in place of 2R − 1, R being the ticks one run takes (not a bound: the wipe also cleared the mark, so
   a third run that again counted for less, or another stale entry, could start the scan once more). Fixed in 4904f36 on the reader's side, the second
   half of Antigravity's fix: a pick that counts for less is refused before the reader's scan is touched. The first
   half, not sharing such a pick, was written and dropped as redundant: a reader's check is the writer's, so every
   reader refuses the entry for as long as it counts for less.
2. Criterion 6 (step time) was marked met from a measurement on 28b51a0, before `StillRanks` was added. See After,
   criterion 6.

It also noted, for the bullet under Still open on a pick being checked only for mattering less, a case within one tick
with a modded species. Added there.

### Fourth review: Claude Code agents, of 18ab8e5 (2026-12-10)
Four reviewers, each from its own angle and in its own copy (lying down and waking; the tests; the run-again; old
saves), and a skeptic on the one finding first rated above Low. 18ab8e5 is 3f11d32's code and tests. They re-ran the
K19 group (21/21) and the full suite (289/289) on clean copies, and one of them the 42 mutations (41 caught, as
reported). They confirmed the opening unchanged (one seed × 60 days: 2,966,722 threat scans, none paused and none
failing the recheck, and the world equal to main's). No finding is High or Medium: each needs non-default options,
test hooks, a hand-made save or a save from an unmerged commit. What was done (4904f36):
- A neighbour's shared pick that counts for less dropped the reader's own paused scan and its mark (Antigravity's
  first follow-up). Fixed, with a case.
- Picks pending beside a paused threat scan were left behind when the reach changed (a hand-made save only: the live
  world and one saved and loaded right then differed in hash for two ticks). Fixed, with a case.
- The second pick, used as it is, can hide a creature fighting the person. Not changed: Still open, with the
  measurements and the reviewer's rule.
- A save from 1b2aea7 or db9f539 made just after a sleeper was woken into a fight. Not changed: Still open.
- Tests. Nothing pinned the default sleeper's scan (first rated Medium; the skeptic confirmed the gap, rated it Low as
  no behaviour is wrong, and asked for `AwareDistance` 4 as well as 2). Nor what a sleeper woken into a fight then
  does, the way to the reaction in the two cases on a scan over several ticks, a restart for a dead pick with and
  without the mark, a reader whose scan has run again, the mark once its scan has ended, the reach at the distance
  seen, or a scan of a later phase on lying down. All have cases now (Tests), and the mutations written for them are
  in the table.
