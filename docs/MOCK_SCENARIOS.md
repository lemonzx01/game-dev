# Mock scenarios and benchmark harness spec

## Status

Specification only. No `Simulation/` or `Tests/` files are added or changed by this
document, and nothing here has been executed — status is **NOT RUN** for every
scenario below, matching the "definition of done" rule in docs/TESTING.md. This is
**SUB-T006-MOCK**, an independent docs subtask; it does not claim any T003–T012
acceptance criterion is met.

As of this writing `Simulation/` contains only the T002 foundation
(`Contracts.cs`, `Determinism.cs`, `EventLog.cs`, `SimulationWorld.cs`): a fixed
tick, the frozen `ISimulation` contract, SplitMix64 RNG, canonical `StateHash`,
and the bounded event log. There are no entities, components, species, grid,
pathfinding, AI, resources or seasons yet (T003–T006, T009, T012 are all TODO in
TASKS.md). Every scenario below is therefore a **forward-looking input spec**: it
fixes what a future fixture must seed, populate and script so that T006
(bounded spatial/movement budget), T009–T012 (ecology/society/seasons) and T014
(profiling) have one shared, reproducible target instead of ad hoc numbers
invented per task. Nothing here overrides ARCHITECTURE.md §3–4/§8–9 (A007
revision 2, frozen) or docs/TESTING.md; where a detail is not yet decided by an
accepted contract, it is marked **pending <task>** rather than asserted.

Scope: the four scenarios named in docs/TESTING.md "Benchmark scenarios" that
this subtask was asked to cover — **Idle, Dense, Ecology, Burst**. Observer and
Long-run (items 5–6 of that list) are out of scope here; Observer belongs with
T007/T008 (Antigravity, render/host loop), and Long-run (season/year soak) is a
later-milestone extension of the Ecology scenario below, not a separate spec.

## Why this document exists

TASKS.md T006 depends on T003 and T005 and is not startable yet. PROGRESS.md
(Antigravity, 2026-11-24) explicitly lists "T006 (Mock/Benchmark specs)" as
independent parallel work that does not touch Simulation/Tests. This document is
that spec: a single reference so that whoever implements T003 (world/clock/
commands), T005 (utility AI), T006 (spatial grid), T009 (species/ecology), T012
(seasons) and T014 (profiling) builds fixtures that are comparable — same seed
convention, same population stages, same recorded fields — instead of each task
inventing its own mock world.

## Common conventions (apply to all four scenarios)

### Reproducibility inputs

Every scenario run must be fully determined by these inputs, per ARCHITECTURE.md
§4 (RNG v1, StateHash v1) and §9 (replay scope):

- `WorldId` — one `ISimulation` instance per world (§3 L1); use `WorldId(1)`
  unless a scenario explicitly tests multi-world rejection.
- `seed: uint64` — the FWS-RNG-v1 seed. Record it; do not derive it from wall
  clock or machine state.
- System tags actually initialized for the run, from the versioned registry in
  §4 (`1` = world generation, `2` = AI, `3` = ecology). The existing
  `Tests/Headless` harness already takes a tag set this way
  (`SimulationWorld(WorldId, seed, tags)`); scenario fixtures should extend that
  pattern rather than invent a parallel one.
- Build/config identity: schema and algorithm versions, data/config identity
  (§9 item 1). Two runs with different data content are not comparable even at
  the same seed.
- Command script: the exact sequence of `GameCommand`s submitted and at which
  `TargetTick`, since StateHash and events depend on accepted input, not on
  wall-clock timing (§4 "Host sleep, frame time... never determine eligibility").

A scenario definition is a *recipe* (seed + tags + population stage + command
script + duration), not a save file. Two independent processes given the same
recipe must reach identical `StateHash` per tick — this is the determinism
check every scenario below reuses from the T002 acceptance suite (TASKS.md
item 6; docs/TESTING.md M2/M3 row), extended to nonempty worlds once T003+
exist.

### Population stages

Reuse the progression already agreed in ARCHITECTURE.md §10 / docs/TESTING.md:
100 → 1,000 → 5,000 → 10,000 entities, run progressively and only continue
upward if the previous stage is stable. 50k/100k remain future research targets,
not a guarantee. Do not report a stage that was not actually run.

### Deterministic population/placement (proposed, pending T003/T009 ownership)

Scenario fixtures need a rule for *which* entities exist and *where*, derived
only from the seed (never from iteration order of a `Dictionary`/`HashSet`,
per §4 M3). Proposed convention for scenario authors — the task that implements
world generation (T003) or species placement (T009) owns the final scheme and
may supersede this:

- Draw a dedicated RNG stream per concern using the existing seeding scheme,
  e.g. `systemTag = 1` (world generation) for initial placement/terrain,
  `systemTag = 3` (ecology) for species/resource seeding, `systemTag = 2` (AI)
  reserved for in-run decisions, not placement.
- Use `scopeId` to separate independent sub-streams so population size can
  change without reshuffling existing entities' draws, e.g. `scopeId = 0` for
  global/world-level draws and `scopeId = <spawn index>` for per-entity
  variation (exact slot allocation is an implementation detail owned by T003).
- Assign `EntityId` in ascending spawn order (per §3 H4, IDs are monotonic and
  never reused); a scenario's entity list is therefore just "the first N spawns
  of this recipe," which keeps smaller population stages a strict prefix of
  larger ones for the same seed.

### Required recorded fields (every run)

Matches docs/TESTING.md "Benchmark scenarios": machine/CPU/RAM, build type
(Release preferred — §10), SDK/Godot version (see PROGRESS.md for the pinned
versions), scenario id and population stage, tick rate configuration, warmup
ticks discarded before measuring, measured duration (ticks and/or simulated
time), seed(s), number of repeated runs. Never fill these with invented or
estimated numbers — record NOT RUN if a stage was not actually executed.

### Metrics to capture

- Tick/step duration: p50/p95/p99 (ARCHITECTURE.md §10).
- Throughput: ticks/sec actually sustained vs. the configured target (§4: 10
  ticks/sec at 1× is the initial prototype default).
- Managed allocations/GC count and peak live bytes, including the at-most-two
  retained snapshots from §3 M1.
- Command queue depth vs. the default capacity 1024 (§3) and rejection count.
- Event log pressure: entries written vs. default capacity 4096 (§3 H2),
  eviction count, any `Gap` observed by a reader that drains every tick.
- Path request queue depth/backlog once T006 exists (§6 "per-step budget").
- Rendered frame time/FPS only when run through Game/Integration (headless
  runs omit this field rather than estimate it).

### What this spec intentionally does not do

It does not assert a pass/fail performance threshold. ARCHITECTURE.md §10 and
docs/TESTING.md are explicit that a regression threshold (e.g. >10% p95) is
only meaningful after a real baseline exists; this document defines the
scenario inputs that will produce that baseline, not the baseline itself.

---

## Scenario 1 — Idle

**Reference:** docs/TESTING.md Benchmark scenarios item 1.

**Stresses:** per-tick cost of vital-needs upkeep (T004) at increasing
population with minimal AI and no movement contention — the cheapest scenario,
used as the scaling baseline the other three are compared against.

**Recipe**

- Population stages: 100 / 1,000 / 5,000 / 10,000 (progressively).
- Placement: uniform-ish spread across the map (wide enough that agents rarely
  contend for the same food/water source), deterministic per the placement
  convention above.
- Needs: default hunger/thirst decay rates (owner-tunable per AGENTS.md "all
  gameplay values configurable"); no predators, no seasons, no commands beyond
  whatever `SpawnEntity` calls populate the world at tick 0.
- Command script: none during the run — this isolates needs/AI upkeep cost
  from command-processing cost (§3 H3 path).
- Duration: long enough to observe at least one full hunger/thirst cycle
  (several in-game "days" once T003 defines the clock), plus enough ticks past
  that for stable p95/p99.

**What to check**

- Correctness (docs/TESTING.md "Vital needs" bullet): consumption/decay happens
  at the documented rate, exactly once per elapsed interval, no action from a
  dead agent.
- Cost scaling: tick duration should scale sub-linearly-to-linearly with
  population if the elapsed-time/scheduled-action LOD path (§7) is used for
  idle agents rather than a full per-tick AI evaluation of every entity (§4
  "no all-agent decision spike at one tick").
- M1 snapshot memory: allocations/tick should stay bounded per entity even as
  population grows (§3 M1 budget, <85,000 B per chunk).

---

## Scenario 2 — Dense

**Reference:** docs/TESTING.md Benchmark scenarios item 2.

**Stresses:** spatial queries, path-request budget and same-tick resource
contention — this is the scenario that exercises T006 directly.

**Recipe**

- Population stages: same progression as Idle, but concentrated in a small
  area (e.g. one settlement-sized region) instead of spread across the map, so
  spatial-grid cell occupancy and path-request volume are high relative to
  population.
- A small number of shared resource nodes (food/water/storage) deliberately
  undersized relative to population, to force contention.
- Command script: submit multiple commands targeting the same finite stock
  within a single tick at least once per run (reuses the H3 pattern from
  docs/TESTING.md: "stock=1, two commands before one Step" — first `Applied`,
  second `Rejected`, deterministically by `CommandSequence`).
- Movement: agents actively path toward resources/each other rather than
  standing still, so the per-step path-request budget (§6) is actually
  exercised rather than idle.

**What to check**

- Request budget enforced: path queue never exceeds its configured per-tick
  budget (TASKS.md T006 acceptance: "request budget enforced"); backlog is
  carried forward in stable order (§4 "due tick, priority, EntityId, enqueue
  ordinal"), never dropped silently.
- Blocked/unreachable destinations are handled without infinite retries (§6).
- Resource conservation under contention: no double-spend, exactly one winner
  per contested unit, deterministic across repeated runs with the same seed
  (docs/TESTING.md "Resource and economy" bullet).
- M2: cost is bounded by *job count* (path expansions, decisions), not by
  wall-clock time, verified by replaying the same recipe on an artificially
  slowed host and comparing `StateHash` (§4 M2 test pattern).

---

## Scenario 3 — Ecology

**Reference:** docs/TESTING.md Benchmark scenarios item 3.

**Stresses:** predator/prey population dynamics and seasonal food availability
under a **fixed seed**, per the explicit wording in docs/TESTING.md. This
scenario depends on T009 (species/predator-prey/resources) and benefits from
T012 (seasons) once available; before T009 lands it can only be specified, not
run.

**Recipe**

- Fixed seed, recorded and never changed between comparison runs — the point
  of this scenario is reproducible population trajectories, not variety.
- A mixed population of at least one prey species and one predator species
  (TASKS.md T009: "3–5 species including farm/wild animal and predator"),
  plus a food resource that regenerates on a schedule.
- If T012 is available: run across at least one full season cycle so seasonal
  growth differences are observable (TASKS.md T012 acceptance: "seasonal
  growth differs"); if not yet available, note the run as needs-only ecology
  (no seasonal variation) rather than implying seasons were exercised.
- No player/God commands beyond initial world setup — this scenario is
  about emergent dynamics, not scripted intervention (AGENTS.md: "No
  player-dependent simulation").

**What to check**

- A successful hunt consumes or transfers *actual* food/resource units, not a
  symbolic "kill" — verify via resource event accounting, not just a death
  event (docs/TESTING.md "Ecology" bullet).
- Reproduction assigns a genuinely unique `EntityId` per the monotonic,
  never-reused identity rule (§3 H4); parent/age bookkeeping matches TASKS.md
  T011 acceptance once that task lands.
- Scarcity, winter and predator-growth pressure are allowed to reduce
  population, including to extinction. If extinction occurs, record seed,
  population curve and probable cause (e.g. predator overshoot, resource
  regen too low) — **do not** add artificial protection or respawn logic to
  prevent it; docs/TESTING.md is explicit that extinction "may be legitimate."
- RNG stream discipline: ecology draws use `systemTag = 3` (the registered
  ecology tag), so ecology outcomes are reproducible independent of how many
  AI (`tag 2`) draws happen to occur in the same tick.
- Determinism under this scenario specifically matters for T014's "no
  regressions" requirement: comparing an ecology run before/after an
  optimization must reproduce the same extinction/survival outcome for the
  same seed, not just similar aggregate counts.

---

## Scenario 4 — Burst

**Reference:** docs/TESTING.md Benchmark scenarios item 4.

**Stresses:** many agents reacting to one event in the same tick — this is the
scenario that doubles as the fixture for **N1** (TASKS.md T003): "a tick
emitting more events than log capacity must not evict that tick's command
outcomes," tested as "one tick with 5,000 events plus one command, host reading
every tick, always sees the command outcome."

**Recipe**

- Population stage large enough that a single shared disaster event produces
  more events in one tick than the default event-log capacity (4096, §3 H2) —
  e.g. the population stages that make "5,000 events in one tick" realistic
  (docs/TESTING.md N1 test), so the overflow/eviction path is actually
  exercised, not just the happy path.
- Trigger mechanism: a single deterministic event scheduled for a fixed
  `TargetTick` that a large fraction of the population can perceive at once
  (e.g. a predator/hazard appearing near a dense cluster, or a sudden resource
  depletion). The exact `GameCommand` kind used to introduce the hazard is
  **pending whichever task implements it** (T009 ecology danger source, or a
  later god-command for scripted environmental events per DECISIONS.md D007);
  this spec only fixes *that* one shared event must land in a single tick and
  must be observed by many agents simultaneously, not the concrete API.
- Submit exactly one ordinary player/God command in the same tick as the
  disaster, so its `Applied`/`Rejected` outcome is the thing N1 checks for —
  the reader must drain `ReadEvents` every tick (never skip a tick) for this
  check to be meaningful, since a skipped read is a separate failure mode from
  eviction.

**What to check**

- N1 directly: the one submitted command's outcome event must be retrievable
  by a reader that reads every tick, even though the same tick emitted far
  more events than the log capacity. If this fails, it is a T003 architecture
  bug (ARCHITECTURE.md §3 H2), not a benchmark-tuning issue.
- Bounded queue: command queue capacity (1024, §3) is not exceeded or, if it
  is, admissions beyond capacity are `Rejected` cleanly without consuming a
  sequence number (§3 "consume no sequence and enter no queue").
- Timely emergency response (docs/TESTING.md "danger interrupt works";
  ARCHITECTURE.md §4 "Critical danger and active combat use bounded higher
  frequency"): affected agents' flee/respond decisions should not be starved
  by the normal AI staggering budget — measure ticks-to-first-reaction across
  the affected population, not just aggregate throughput.
- No silent event loss elsewhere: any reader that *does* fall behind must see
  an explicit `Gap` with the correct missing range (§3 H2), never a silently
  truncated or reordered event stream.

---

## Cross-scenario invariants

These apply to every scenario above and should be checked once the harness
exists, not re-derived per scenario:

- Same seed + same command script + same build/config ⇒ identical `StateHash`
  per tick, in two independent processes (§4; reuses the T002 acceptance
  pattern).
- Camera/render mode never changes simulation outcome (ARCHITECTURE.md §7, §10
  "Camera invariant" in docs/TESTING.md) — headless and rendered runs of the
  same recipe must match.
- Dead entities take no further action in any scenario; resource counts never
  go negative; no command self-grants authority (§3).
- No scenario should require more than the configured per-tick work budgets
  (§4 M2) to reach its documented outcome — if a scenario only "works" by
  exceeding the budget, that is a scenario-design bug, not a reason to raise
  the budget silently.

## Consumers / next steps

- **T003** can use the Idle/Dense/Burst recipes once commands, clock and grid
  exist, and owns the N1 fixture referenced by Burst.
- **T005/T006** validate against Dense (path/movement budget) and the danger
  interrupt check in Burst.
- **T009/T011/T012** validate against Ecology once species/reproduction/seasons
  exist.
- **T014** reuses all four recipes as the profiling baseline across the 100 →
  1,000 → 5,000 → 10,000 progression, and should diff against the fields
  recorded here rather than re-defining scenario inputs.
- This document does not itself need updating as those tasks land, except to
  correct anything that turns out to conflict with an accepted contract; prefer
  recording resulting fixtures/results in PROGRESS.md's "Performance baseline"
  section and docs/TESTING.md, per AGENTS.md's workflow rules.
