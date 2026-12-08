# Handoff LR — long-run collapse (Claude Code, 2026-12-08)

State: **READY FOR OWNER REVIEW.** Branch `feat/LR-longrun`, worktree `worktrees/LR-claude`, from main 27a4664 (independent
of MKT). Not merged, not pushed.

Problem (new, K36 at integration): over 240 days every world loses all its wolves and most lose rabbits and deer, on main
and on MKT alike. Diagnosis and numbers: `docs/reports/LR-longrun.md`.

Two causes found: (1) wolves eat every herbivore and then starve (predator–prey has no stable balance; not fixed here,
proposed next); (2) tamed animals and sheep are leashed to grounds the herd has grazed bare and starve in winter (fixed).

Fix: `BodyConfig.HungryLeashExtra` (0 by default, 8 in the realism preset): a hungry tamed or farm animal may graze up to
8 tiles beyond its leash, keeps that leash while still outside, and a fed one outside heads home; tamed animals roam for
food when the extra is on. Starvation deaths −63% at 60 days (100 worlds) and −67% at 240 days (20 worlds); worlds without
rabbits at day 240: 17 → 6 of 20; without deer: 8 → 4. Wolves still die out everywhere. No measurable change in step time (single runs vary 20%+ on the same build).

Checks: Simulation.Tests 248/248 (new `LRTests.cs`, 10 cases, mutation-checked); Game build 0 warnings; 7 Godot
acceptances pass.

**Merge notes**
- State schema 29 → 30 here. MKT also takes 30: whichever merges second bumps to 31 and regenerates the golden hash
  (`dotnet <Tests bin>/Headless.dll 42 100 | head -1`).
- Not edited in this branch (integration): TASKS, PROGRESS, KNOWN_ISSUES. Add K36 (wolves die out on long runs, predator–
  prey balance), the taming volume question (about 100 tamed per world in 60 days), seed 1 human exposure deaths, and the
  sheep trade-off (more sheep eaten while grazing outside; flocks lost in 3 of 20 worlds vs 1; wolves live longer and eat more of a hungry flock grazing outside; seed 1 is borderline on both builds).
