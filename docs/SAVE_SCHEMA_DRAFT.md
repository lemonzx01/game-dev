# T013 checkpoint field schema draft

Task: **SUB-T013-SCHEMA**. Status: **draft for implementation review**. This
document specifies a proposed private persistence DTO format and mock fixtures;
it does not implement save/load or change the frozen A007 interface. T013 itself
remains TODO. Authority: [ARCHITECTURE.md](../ARCHITECTURE.md) §3–4 and §9,
[TASKS.md](../TASKS.md) N1/N2/N4, and [TESTING.md](TESTING.md) H3/save, H4, M2/M3,
M5. The GDD invariants were read from `FantasyWorldSimulator_AI_Kit.zip` because
`GAME_DESIGN.md` is absent from this checkout.

## Scope and implementation boundary

The inspected T002 implementation has `WorldId`, `EntityId`, seed, tick,
`EntityIds.Next`, initialized world RNG streams and an event ring. Its
`GameCommand` has only WorldId/IssuerId/Mode; no command kind is enabled.
`WorldEvent` currently has only sequence/tick/kind. Entities, calendar, grants,
gameplay queues, history and persistence DTOs below are **proposals**, not claims
about existing code. See `Simulation/Contracts.cs`, `SimulationWorld.cs`,
`Determinism.cs`, `EventLog.cs` and the existing T002 console acceptance suite.

The proposed initial profile covers T003–T011, with an optional T012 environment
profile. It fixes storage shapes, not species rosters, balance or new behavior.
Definitions and rates remain in identified data/configuration. Skills, society,
GOAP, possession and later gameplay require their owning task to extend this
schema before enabling them. Do not save such a world by dropping its fields.
Long-term GDD requirements remain unchanged. T003's final command registry and
N1 policy, and T004–T012's actual state, must be reconciled before T013 code.
Any change to A007 needs a new ADR; this draft approves no API change.

## Encoding, order and common types

Every record below lists fields in **canonical field order**. Names are exact and
case-sensitive in the fixture projection. All fields are required; `T?` means
an explicit nullable value, never an omitted field. No defaulting, unknown fields,
duplicate keys, unknown tags, coercion, floats, NaN or infinity are accepted.

| Notation | Exact encoding and constraints |
|---|---|
| `u8`, `u32`, `u64`, `i32`, `i64` | Fixed-width little-endian integers; range checked before allocation/conversion. |
| `bool` | One byte, exactly 0 or 1. |
| `Id`, `Seq`, `Ordinal` | `i64`, positive. `EntityId` is scoped by the root WorldId. IDs/counters never wrap. |
| `Tick` | `i64`; completed ticks are nonnegative. Birth ticks may be negative to represent initial adults. Other past timestamps are in `[0, LastCompletedTick]`. |
| `Key` | `u32 > 0`, resolved in the identified immutable data registry; zero is never an unknown/default definition. |
| `Text` | `u32` UTF-8 byte count followed by strict UTF-8, no BOM or implicit Unicode normalization. Maximum 1,024 bytes per text value in this profile. |
| `Digest` | Exactly 32 raw SHA-256 bytes; fixture JSON uses 64 lowercase hexadecimal characters. |
| `Fx` | `i64` fixed-point, 1,000 units per whole unit. Quantities are nonnegative; signed traits/temperatures use explicit ranges below. Checked intermediate arithmetic. |
| `T?` | `u8` 0 for null, 1 followed by `T` for a value. No other tag. |
| `T[]` | `u32` count then records. Empty is `[]`, not null. Bound/check count and byte arithmetic before allocating. |
| tagged union | `u32` tag then exactly the fields of that variant in the stated order. Fixture projection uses `tag` followed by those fields. |
| `Cell` | `{ x:i32, y:i32 }`; `0 <= x < width`, `0 <= y < height`. |
| `Position` | `{ x:Fx, y:Fx }`; `0 <= x < width*1000`, `0 <= y < height*1000`. |

Keyed arrays are sorted by their stated numeric key; tuple keys compare each
element ascending. Text keys, if added by a later revision, compare unsigned
UTF-8 bytes. Duplicate keys fail validation. Ordered work/frontiers retain their
specified order; sorting them by entity ID on load is incorrect. There are no
untyped dictionaries, serialized CLR names, arbitrary object graphs or opaque
state blobs in this profile.

Proposed disk `SaveEnvelope`, in order: `magic:byte[8]` = ASCII `FWS-SAVE`,
`fileFormatVersion:u32` = 1, `payloadByteLength:u64`, `payloadSha256:Digest`,
`payload:Checkpoint`. The digest covers the exact canonical payload bytes;
length must equal all remaining bytes (no trailing data). No compression in v1.
This framing is a proposal; JSON examples are review projections of the payload,
not a claim that `System.Text.Json` output is the canonical binary format.

Proposed host import ceilings: payload 256 MiB, any array 1,000,000 records, grid
1,048,576 cells, nested union depth 16. Effective limits are the smaller of these
host ceilings and supported saved configuration. Exceeding a limit rejects the
checkpoint explicitly; never silently truncate history, entities or work. These
are defensive import limits, not measured population claims or retention rules.

`Checkpoint` fields, matching the five ordered items in Architecture §9:

```text
Checkpoint {
  metadata:Metadata,                       // §9 item 1
  admission:AdmissionState,                // §9 item 2
  world:WorldState,                        // §9 item 3
  execution:ExecutionState,                // §9 item 4
  continuation:ContinuationState           // §9 item 5
}
```

StateHash for this proposed expanded format is **version 2**, SHA-256 over the
canonical Checkpoint bytes, including retained records/history as the foundation
already does. Envelope framing/checksum is excluded. EventHash separately hashes
`EventRecord[]` with count prefix in sequence order. The T002 foundation hash
schema 1 and its golden tick-1 value remain unchanged; they are not an existing
disk save format and must not be relabelled as this expanded format. Future
migration must identify the input schema/hash versions explicitly and test both.

## 1. Versions, world identity, configuration and time

```text
Metadata {
  schemaVersion:u32, hashVersion:u32, algorithms:AlgorithmVersion[],
  worldId:Id, seed:u64, buildId:Text, dataDigest:Digest, configDigest:Digest,
  features:u32[], settings:Settings, lastCompletedTick:Tick, calendar:Calendar
}
AlgorithmVersion { tag:u32, version:u32 }
Settings {
  tickDurationMicros:u32, ticksPerDay:i64, daysPerYear:u32,
  commandCapacity:u32, eventCapacity:u32, maxEventsPerTick:u32,
  decisionBudget:u32, pathExpansionBudget:u32, planningExpansionBudget:u32,
  memoryCapacity:u32, relationshipCapacity:u32, historyPageCacheCapacity:u32
}
Calendar { elapsedTicks:i64, day:i64, tickOfDay:i64 }
```

- `schemaVersion=1`, `hashVersion=2`; algorithm list sorted by tag. Required
  registry: 1 RNG, 2 scheduler, 3 action lifecycle, 4 pathfinding, 5 AI, 6 calendar,
  7 memory eviction; each version is 1 in this proposal. Unknown versions reject.
- Feature IDs, sorted unique: 1 map/resources, 2 life/needs, 3 actions/utility AI,
  4 pathfinding, 5 ecology, 6 memory/relationships, 7 birth/ageing, 8 seasons.
  Dependencies: 2 requires 1; 3 requires 2; 4–7 require 3; 8 requires 1. Empty is
  the foundation mock profile. Only fields allowed by enabled features may be
  populated. A feature with required state missing is corrupt, not a fallback.
- `buildId` names a supported deterministic build, not a timestamp. Both digests
  identify the exact data and full deterministic config, including the settings
  above, definitions, rates, capacities, tie-break rules and profile. Validate
  against the resolved local build/data/config; matching digests alone do not
  make unknown content executable. Host import ceilings cannot be raised by a save.
- `tickDurationMicros`, `ticksPerDay`, `daysPerYear`, capacities are positive;
  work budgets may be zero. Proposed defaults: 100,000 microseconds/tick,
  command capacity 1,024, event capacity 4,096, memory 64, relationships 32,
  history page cache 256. Calendar length and gameplay rates remain configuration.
  Memory/relationship capacities cannot exceed the supported profile caps;
  page cache capacity cannot exceed 256.
- `elapsedTicks=lastCompletedTick`, `day=elapsedTicks/ticksPerDay`,
  `tickOfDay=elapsedTicks%ticksPerDay`; day is zero-based. Persist and validate
  the redundant calendar fields rather than accepting contradictory time.
- **N1 gate:** this profile proposes the capped/aggregated event option:
  `0 < maxEventsPerTick <= eventCapacity`. T003 must demonstrate that every
  admitted command outcome survives its tick, and that capping never discards
  authoritative causal events or skips gameplay. If T003 chooses a separate
  bounded outcome store, revise this schema to specify that store before T013;
  do not silently omit it. The mock burst case uses capacity/cap 8,192.

Feature gating is exact for this profile:

| Feature | State allowed/required when enabled |
|---|---|
| 1 | Map required, resources allowed; absent feature means map null/resources empty. |
| 2 | Entities, vitals, needs and stock; absent feature means no entity or life events. |
| 3 | Living minds, actions and their work; absent feature means minds null/actions empty. |
| 4 | Paths, Move continuations and Path work; absent feature means none of these. |
| 5 | Hunt continuations and predator/prey rules; absent feature means no Hunt. |
| 6 | Traits, emotions, beliefs, memories and relationships; absent feature means these arrays empty. |
| 7 | Reproduction state and Birth/LifeStage work; absent feature means reproduction null/no such work. Spawn Birth events remain legal with feature 2. |
| 8 | Season fields and Season work/events; absent feature means no seasonal state. Nonseasonal climate overrides may exist with feature 1. |

Enabled features may have empty populations/queues, but required fields for every
present entity follow its species definitions. Timed rest and Consume require
feature 3. Vital/Growth work require features 2/1 respectively. Required life
transitions apply regardless of a feature's discretionary work budget.

## 2. Counters, accepted commands and trusted authority

```text
AdmissionState { counters:Counters, commands:AcceptedCommand[], grants:Grant[] }
Counters {
  nextEntityId:Id, nextCommandSequence:Seq, nextEventSequence:Seq,
  nextSchedulerOrdinal:Ordinal, nextActionId:Id, nextPathRequestId:Id,
  nextMemoryId:Id
}
AcceptedCommand {
  worldId:Id, issuerId:Id, mode:u32, commandSequence:Seq, targetTick:Tick,
  payload:CommandPayload
}
Grant { issuerId:Id, mode:u32, actorId:Id? }
CommandPayload =
  1 Spawn { speciesKey:Key, position:Position, count:u32 }
```

- Counters start at 1. Each is greater than every allocated value in its domain,
  including retired IDs present only in durable records, causal references or
  outcomes. Restore them verbatim; `max(living IDs)+1` is not restoration. A
  counter at `i64.MaxValue` is a valid exhausted sentinel; the next allocation
  fails before mutation. No ID equal to that sentinel can have been allocated.
- Commands are strictly ascending `commandSequence`; all are `< nextCommandSequence`,
  for this WorldId, and target exactly checked `lastCompletedTick+1`. Queue
  length is at most `commandCapacity`. Capture includes commands admitted after
  the last Step. There is no receipt/completion for an unaccepted host message.
- Mode tags: 1 Observer, 2 God. Grants are unique/sorted by `(issuerId, mode)`;
  `actorId` is null in these two modes. Observer has no mutating payload. Spawn
  requires a trusted God grant on original admission, `count>0` within the species/config spawn limit,
  a defined species and an in-bounds position. Its eventual entity IDs have not
  been allocated by admission. Grants originate in trusted construction options
  (N4), never in the command payload. No passwords/tokens in the checkpoint.
- Only Spawn is proposed as a production command in this revision. Possession,
  Move/Interact and actor-bound grants require exact new variants and a schema
  revision when their owner enables them; no stringly typed extension payloads.
- Load validates admission shape/world and the saved grant set. It must preserve an
  admitted command even if current stock/target conditions will reject it at
  execution. Do not execute, readmit, assign a new sequence or discard the queue
  during load. If saved grants have since changed in that timeline, execution
  rechecks them and emits the normal Rejected outcome exactly once.
- Saves are local gameplay state, not a cryptographic authority boundary. A hash
  detects damage, not malicious re-signing. Any future restricted host must
  authorize saved grants before swap rather than trusting a payload's assertion.

## 3. Entities, world resources, environment and causal knowledge

```text
WorldState {
  map:MapState?, entities:EntityState[], resources:ResourceNode[],
  environment:EnvironmentState?, relationships:Relationship[], memories:Memory[]
}
MapState { width:u32, height:u32, terrainRevision:i64, tiles:Tile[] }
Tile { terrainKey:Key, biomeKey:Key, walkCost:u32 }
ResourceNode {
  cellIndex:u32, resourceKey:Key, amount:Fx, capacity:Fx,
  lastUpdatedTick:Tick, growthRemainder:i64
}
EnvironmentState {
  lastUpdatedTick:Tick, seasonKey:Key?, nextSeasonTick:Tick?, cells:CellClimate[]
}
CellClimate { cellIndex:u32, temperature:Fx, moisture:Fx, lastUpdatedTick:Tick }
EntityState {
  id:Id, speciesKey:Key, name:Text, birthTick:Tick, parentIds:Id[],
  lifeState:u32, deathSequence:Seq?, position:Position, lifeStageKey:Key,
  vitals:Vitals, needs:Need[], traits:Trait[], emotions:Emotion[],
  inventory:Stock[], mind:Mind?, reproduction:ReproductionState?
}
Vitals { health:Fx, energy:Fx, lastUpdatedTick:Tick, metabolicRemainder:i64 }
Need { needKey:Key, level:Fx, lastUpdatedTick:Tick, rateRemainder:i64 }
Trait { traitKey:Key, value:Fx }
Emotion { emotionKey:Key, value:Fx, lastUpdatedTick:Tick, decayRemainder:i64 }
Stock { resourceKey:Key, amount:Fx }
ReproductionState { lastBirthTick:Tick?, nextEligibleTick:Tick, gestation:Gestation? }
Gestation { conceivedTick:Tick, dueTick:Tick, parentIds:Id[], offspringCount:u32 }
Mind {
  lastDecisionTick:Tick, goal:Goal?, activeActionId:Id?,
  commitmentUntilTick:Tick, cooldowns:Cooldown[], beliefs:Belief[], knownCells:u32[]
}
Goal { goalKey:Key, target:Target, importance:Fx }
Cooldown { actionKey:Key, readyTick:Tick }
Belief {
  factKey:Key, subject:Target, believedValue:i64, confidence:Fx,
  learnedTick:Tick, sourceSequence:Seq?
}
Relationship {
  ownerId:Id, targetId:Id, trust:Fx, affection:Fx, fear:Fx, rivalry:Fx,
  importance:Fx, lastRelevantTick:Tick, sourceSequence:Seq?
}
Memory {
  id:Id, ownerId:Id, memoryKey:Key, sourceSequence:Seq?, occurredTick:Tick,
  location:Cell?, participants:Id[], impact:Fx, confidence:Fx,
  importance:Fx, lastRelevantTick:Tick
}
Target = 0 None {} | 1 Entity { entityId:Id } |
         2 Cell { cell:Cell } | 3 Resource { cellIndex:u32, resourceKey:Key }
```

- Arrays: entities by `id`; resource nodes by `(cellIndex, resourceKey)`;
  relationships by `(ownerId, targetId)`; memories by `id`; climate by `cellIndex`;
  needs/traits/emotions/stock/cooldowns by their definition key; known cells and
  parent/participant IDs numerically. Beliefs by `(factKey, canonical subject)`.
  Parents are at most two distinct prior identities, never self; parent IDs need
  not still be living. Validate ancestry for cycles; birth ordering must agree.
- Map is null iff feature 1 is off; tiles have exactly `width*height` entries in
  row-major order (`cellIndex=y*width+x`). Positive dimensions, checked product,
  `terrainRevision>=0`; terrain/biome/walk-cost semantics come from identified
  data. All spatial references need the map and a valid cell, including dead
  summaries and remembered places. No reseeding terrain to replace saved changes.
- `amount<=capacity`, all stock/vitals nonnegative; health/energy max and required
  need/trait/emotion keys come from species/config. Need/positive normalized
  values lie in `[0,1000]`; signed traits, emotions, impact, trust, affection and
  rivalry in `[-1000,1000]`; fear, importance and confidence in `[0,1000]`.
  Moisture is `[0,1000]`; temperature bounds come from supported config.
  Stored rate/decay/growth/metabolic remainders are nonnegative and below the
  exact denominator in the matching algorithm/config; retaining them prevents
  rounding drift. Never clamp invalid fields into range at load.
- Environment is null when no enabled system uses it. With seasons enabled it
  is required, season key and next season tick are non-null and consistent with
  the saved calendar/config; otherwise both season fields are null. Cells contain
  every authoritative per-cell override; omitted cells use the identified
  deterministic baseline, never fresh random weather. Future weather state
  requires a schema extension, not an ignored field.
- Life tags: 1 Alive, 2 Dead. Alive requires positive health and null
  `deathSequence`. Dead requires health 0, a matching durable death summary,
  no active action/mind, and death tick exactly `lastCompletedTick`. Older dead
  entities exist only in durable history. A newborn's birth may be the current
  tick; stage and needs must still be consistent with species/config.
- Feature 3 requires `mind` for each living agent; otherwise mind is null.
  `activeActionId` links one-to-one to §4's action for that owner. Future
  `commitmentUntilTick` and cooldown `readyTick` values are legal. Learned/last
  updated timestamps cannot exceed the completed tick. Known cells, beliefs,
  cooldowns and participants are bounded by the resolved config and import limits.
- Feature 7 requires reproduction state for a living species capable of breeding;
  it is null otherwise, including on death. Past last-birth/conception ticks and
  future eligibility/gestation ticks must agree with species/config and the
  matching Birth work; offspring count is positive and bounded by that species.
  Parent IDs resolve to actual identities. Ageing uses saved birth/stage plus
  LifeStage work; it does not grant new age/life on reload. Genetics and more
  complex breeding require an explicit later schema extension.
- Memory/relationship owners must be living. A relationship target or memory
  participant may be dead and resolved by durable identity. Relationship direction
  is preserved; no reciprocal entry is synthesized. Each owner has at most the
  saved 64/32 defaults (or lower configured caps). Eviction order is ascending
  `(importance,lastRelevantTick,stableRecordId)`: memory uses `id`, relationship
  uses `targetId` within an owner. Loading never performs new eviction.
- `sourceSequence` is nullable for directly perceived beliefs without a committed
  event; when present it refers to a durable milestone in §5. Any event needed
  by future reasoning must be promoted to durable history before ring eviction.
  Reading History never populates beliefs, memories or known cells. Provenance
  records facts believed by an NPC without granting global truth/knowledge.
- Derive spatial grids, dense slots, history lookup tables and render chunks
  after validation. They are not checkpoint fields. If an implementation keeps
  any additional value that influences a future decision, extend/version the
  relevant record; a derived-cache label cannot hide continuation state.

## 4. Active actions, timers, pending work and partial searches

```text
ExecutionState {
  actions:ActiveAction[], work:ScheduledWork[], pendingEvents:PendingEvent[],
  paths:PathRequest[], aiContinuations:AiContinuation[], budgets:BudgetCarry
}
ActiveAction {
  id:Id, ownerId:Id, actionKey:Key, target:Target, phase:u32,
  startedTick:Tick, lastProgressTick:Tick, dueTick:Tick,
  progress:Fx, settledProgress:Fx, commitmentUntilTick:Tick,
  interruptPolicyKey:Key, reservations:Reservation[], continuation:ActionContinuation
}
Reservation { resource:StockLocation, amount:Fx, consumed:Fx }
StockLocation = 1 Inventory { entityId:Id, resourceKey:Key } |
                2 Node { cellIndex:u32, resourceKey:Key }
ActionContinuation =
  0 Timed {} |
  1 Move { route:Cell[], nextCellIndex:u32, distanceRemainder:i64, pathRequestId:Id? } |
  2 Consume { source:StockLocation, requested:Fx, transferred:Fx } |
  3 Hunt { preyId:Id, nextAttemptTick:Tick }
ScheduledWork {
  dueTick:Tick, priority:i32, entityId:Id?, enqueueOrdinal:Ordinal, payload:WorkPayload
}
WorkPayload =
  1 Vital { needKey:Key? } | 2 Decision {} |
  3 ActionTimer { actionId:Id } | 4 Path { requestId:Id } |
  5 Growth { cellIndex:u32, resourceKey:Key } | 6 Season {} |
  7 LifeStage { stageKey:Key } | 8 Birth {}
PendingEvent {
  dueTick:Tick, priority:i32, entityId:Id?, enqueueOrdinal:Ordinal,
  commandSequence:Seq?, causeSequence:Seq?, payload:EventPayload
}
PathRequest {
  id:Id, ownerId:Id, actionId:Id, start:Cell, goal:Cell, terrainRevision:i64,
  status:u32, expansionsUsed:u32, expansionLimit:u32, nextInsertionOrdinal:u32,
  open:SearchNode[],
  closed:ClosedNode[], result:Cell[]
}
SearchNode { cellIndex:u32, g:i64, h:i64, parentCellIndex:u32?, insertionOrdinal:u32 }
ClosedNode { cellIndex:u32, g:i64, parentCellIndex:u32? }
AiContinuation {
  ownerId:Id, workOrdinal:Ordinal, observedTick:Tick,
  candidates:Candidate[], nextCandidateIndex:u32, bestCandidateIndex:u32?
}
Candidate { actionKey:Key, target:Target, score:Fx?, feasible:bool? }
BudgetCarry { decisionCredits:u32, pathExpansionCredits:u32, planningCredits:u32 }
```

- Actions sorted by `id`, paths by `id`, AI continuations by `ownerId`.
  Work and pending events sorted by `(dueTick,priority,entityId-or-0,enqueueOrdinal)`;
  null entity means world-level and compares as zero, not a fictitious entity.
  Enqueue ordinals are unique across work and pending events; AI `workOrdinal`
  references its Decision work. Scheduler may carry overdue work
  (`dueTick<=lastCompletedTick`) without rewriting its original due tick/ordinal.
- Nonnegative priorities, lower first. All actor work references a living entity;
  growth/season work has null entity and uses its typed payload. LifeStage and
  Birth work use a living entity. All vital work
  due by the completed tick must have run before capture. A dead entity has no
  action, AI continuation, path request, reservation or actor work. Timers and
  pending events scheduled for the future have no committed EventSequence yet.
- Phase tags: 1 Running, 2 WaitingForPath. Completed/interrupted actions have
  already settled their effects and are absent. `startedTick<=lastProgressTick
  <=lastCompletedTick`, `dueTick>=startedTick`, and `settledProgress<=progress`.
  Progress bounds/phase-continuation compatibility come from action definitions.
  A due action may await budgeted completion; do not reset its duration on load.
  `consumed<=amount`, `transferred<=requested`; reservations lock stock but do not
  subtract it twice. Sum unconsumed reservations per source cannot exceed source
  stock. The ledger, progress and source state must describe the same transfers.
  Reading/XP is intentionally unsupported until a versioned continuation defines
  its settlement ledger; it cannot be approximated by Timed.
- A target may resolve to a durable deceased identity for invalidation on resume
  (e.g. Hunt prey died); it need not remain executable. An active actor and an
  inventory reservation source must be living. Resource sources must exist even
  when their stock is zero. Revalidate action feasibility through the normal
  lifecycle at its next scheduled boundary; do not rechoose an action during load.
- Move route is traversal order, `nextCellIndex<=route.Length`; remainder bounds
  follow movement config. WaitingForPath requires its matching pending request.
  Path status: 1 Searching, 2 Found, 3 Unreachable. `expansionsUsed<=expansionLimit`;
  searching requests retain the entire A* frontier, visited costs and parents.
  Open order is ascending `(g+h,h,cellIndex,insertionOrdinal)`; ordinals are unique
  within open, with no duplicate open cells. `nextInsertionOrdinal` starts at 1,
  is restored verbatim above all assigned ordinals, and fails before `u32` wrap.
  Node expansions (including neighbor insertions) are atomic units; no unsaved
  half-expanded node/cursor exists at a save boundary. Closed sorted by cell index; open
  and closed disjoint. Costs are nonnegative with checked `g+h`. Parents must
  resolve within the search/start and form an acyclic chain to start.
  Found has a valid start-to-goal result, Unreachable an empty result. Terrain
  revisions cannot be in the future; stale requests retain their revision and
  follow normal deterministic invalidation on the next tick. Do not restart a
  partial search at load. A changed algorithm/order needs a version change.
- Candidate order is enumeration order; partial scoring stores every candidate
  considered plus the next index and best-so-far. `nextCandidateIndex<=length`,
  best index is null or below next index. Scored candidates have both values
  non-null; unscored candidates have both null. Equal score selects the earlier
  candidate. V1 utility decisions are atomic per decision budget unit, so
  `aiContinuations` must be empty in schema 1. These proposed record shapes
  identify minimum extra state for a later partial-scoring version; that version
  must also specify perception inputs and invalidation before admitting nonempty
  continuations. The mock uses queued Decision work. GOAP frontiers require a new typed
  variant before enabling GOAP; an empty array is no substitute for lost work.
- V1 resets budgets each Step: all three carry fields are exactly zero at a save
  boundary. Any later credit-carry algorithm must version and bound these fields.
  Eligibility, scores, queue order and tie breaks never use host elapsed time.

## 5. RNG streams, retained events and durable history

```text
ContinuationState { rng:RngStream[], eventLog:EventLogState, history:HistoryState }
RngStream { systemTag:u32, scopeId:u64, algorithmVersion:u32, state:u64 }
EventLogState { oldestAvailable:Seq, latestSequence:i64, records:EventRecord[] }
EventRecord {
  eventSequence:Seq, tick:Tick, commandSequence:Seq?, causeSequence:Seq?, payload:EventPayload
}
EventPayload =
  1 CommandOutcome { issuerId:Id, actorId:Id?, target:Target,
                     applied:bool, rejectionKey:Key? } |
  2 Birth { entityId:Id, parentIds:Id[], location:Cell } |
  3 Death { entityId:Id, causeKey:Key, causedByEntityId:Id?, location:Cell } |
  4 ResourceTransfer { source:StockLocation?, destination:StockLocation?,
                       resourceKey:Key, amount:Fx, causeKey:Key, actionId:Id? } |
  5 ActionEnded { entityId:Id, actionId:Id, interrupted:bool, causeKey:Key? } |
  6 SeasonChanged { seasonKey:Key } |
  7 CausalObservation { observationKey:Key, participants:Id[], location:Cell? }
HistoryState { milestones:EventRecord[], deathSummaries:DeathSummary[], links:HistoryLink[] }
DeathSummary {
  entityId:Id, speciesKey:Key, name:Text, birthTick:Tick, parentIds:Id[],
  deathSequence:Seq, deathTick:Tick, causeKey:Key, causedByEntityId:Id?, location:Cell
}
HistoryLink { entityId:Id, eventSequence:Seq }
```

- RNG keys are sorted unique `(systemTag,scopeId)`. Version 1 uses Architecture
  §4's SHA-256 seed derivation and SplitMix64 **running internal state**, not the
  last draw or a reseed. Include prewarmed, unused, and retired-entity streams if
  initialized. Tags 1 world generation, 2 AI, 3 ecology; scope 0 world, nonzero
  entity scopes must resolve to living or durable identity as that tag requires.
  No implicit initialization or draws at load. Any `u64` state including zero is
  valid; algorithm version must match Metadata. New tags need a registry revision.
- Event `latestSequence=nextEventSequence-1` and
  `oldestAvailable=nextEventSequence-records.Length`. Nonempty records form exactly
  the contiguous suffix `[oldestAvailable,latestSequence]`, length <= capacity,
  sorted by sequence, with nondecreasing ticks <= completed tick. For no events
  ever emitted: next=1, oldest=1, latest=0, records empty. Since the ring evicts
  only when full, length is `min(latestSequence,eventCapacity)` in this profile.
  Physical ring slots/head and subscriber cursors are derived/host state.
  At most `maxEventsPerTick` records share any retained tick. Under N1 the last
  completed tick's full event batch fits in the ring; validate its outcomes
  against the completed command sequences known at capture.
- Outcome sequences are unique in retained records and `< nextCommandSequence`;
  they cannot also be in the accepted queue. Applied has null rejection key;
  Rejected has a defined rejection key. Every command completed in the last
  tick must have its outcome retained under N1. No outcome is synthesized at load.
- Every CommandOutcome has a non-null `commandSequence`. Other events may carry
  that sequence to correlate a commanded birth/transfer. `causeSequence`, when
  present, resolves to a prior durable event (strictly lower than this record's
  sequence); pending events reference only already committed causes.
  CommandOutcome cannot be deferred as a PendingEvent. Common optional fields
  are present even when null, including in durable copies of a ring event.
- Transfers have positive amount, matching resource keys at both locations, and
  at least one non-null endpoint. Null source/destination is permitted only for
  an explicit configured producer/sink/God cause, never for free ordinary stock.
  Action IDs may be retired but must be below their counter. All participant IDs
  resolve to the same world's living/current-dead/durable identity.
- Durable milestones include every Birth/Death and any event promoted because
  memory, belief, action or history needs it. There is exactly one
  Death milestone and DeathSummary per deceased entity; their identity/tick/cause/
  location agree. Both births and deaths can be outside the retained event suffix.
  Historical initial adults may have no Birth event, but their durable death
  summary retains parentage. Future settlement/war/peace/taming/bond milestones
  need exact union variants before those features are enabled.
- Milestones are unique/sorted by sequence, possibly sparse, all
  `< nextEventSequence`; overlap with the ring must be byte-identical. Death
  summaries sorted by entity ID; links by `(entityId,eventSequence)`. Links are
  persisted index **keys**, one per participating entity per milestone, including
  newborn/parents and deceased/killer. Validate the link set against the records,
  then rebuild lookup offsets; never trust a saved pointer or byte offset.
  Participant projection is exact: Birth = child + parents; Death = deceased +
  optional killer; Transfer = inventory endpoint entity IDs; ActionEnded = actor;
  Observation = participants; Outcome = optional actor + Entity target; Season =
  none. Deduplicate IDs within each record before constructing links.
- **N2 / inline checkpoint profile:** all milestones and minimal death summaries
  are in this checkpoint. No external archive path, mutable latest-file pointer
  or external future records are consulted. Older records may be paged from the
  immutable checkpoint using at most 256 hot milestone records; inline disk
  storage does not require all history to remain in the live page cache. Save
  boundaries may stream/verify this data; Step performs no archive file writes.
  No hard history deletion to meet an import ceiling; report the size failure.
- If a later profile introduces external archives, it must add exact immutable
  archive identity/digest/length/high-water/index schemas, verify their presence
  before swap and bind them to this checkpoint. Ignore/truncate archive records
  `>= nextEventSequence`; never merge another timeline's suffix. This external
  profile is not supported by schema 1 and cannot be implied by an empty history.

## Capture, validation, migration and atomic replacement

1. Fence the host input inbox; on the idle owner thread, admit acknowledged inputs
   before capture. Keep remaining messages explicitly unaccepted. Capture a
   consistent immutable DTO between Steps, including queued commands. Reject
   cross-thread/reentrant capture before mutation. Host pause/speed, camera,
   selected/tracked ID, wall clock, snapshot caches and event/history cursors are
   excluded. An actual gameplay grant is included even if its UI mode is hidden.
2. For save, encode to a temporary sibling, flush/close, reread framing/digest
   and validate. Replace only after verification, retaining a verified previous
   backup. Never delete the previous valid slot first. Error at create/write/
   flush/verify/replace preserves the current world and previous valid save.
   Capture does not dequeue commands or advance RNG/tick/counters.
3. For load, validate framing/limits/digest first; resolve supported schema,
   algorithm/build/data/config, then scalar bounds, uniqueness/order, counters,
   references, causal links and cross-field invariants above in a separate staged
   world. Verify history before releasing its only copy. Error leaves the live
   world, publications, receipts and current/backup files unchanged. No load-time
   gameplay effects, RNG draws, new IDs, queue processing or event emission.
4. Rebuild only derived indices; on success atomically swap the fully validated
   world at the fenced boundary. Restore counters and initialized streams
   verbatim. Drop old host publications, pending receipts and cursors; rebind
   queries to the loaded WorldId/timeline. Load A can intentionally restore older
   counters from A; no record/cache from a later branch may survive the swap.
5. Unknown/older versions are rejected as UnsupportedVersion unless an explicit
   source-to-target migration exists. This draft has no legacy disk-save migration.
   Future migrations operate on a copy, preserve the source/backup, validate the
   target, and require dedicated golden roundtrip/continuation fixtures. Never
   guess field defaults or rewrite a file just because loading was attempted.

Suggested validation categories for fixtures (private persistence errors, not new
A007 methods): `Malformed`, `ChecksumMismatch`, `LimitExceeded`,
`UnsupportedVersion`, `IdentityMismatch`, `InvalidCounter`, `InvalidReference`,
`InvalidOrder`, `InvalidState`, `StorageFailure`. Each failure reports a field path
and preserves the prior valid state. When several rules fail, any documented
first applicable category is acceptable; single-fault fixtures isolate one rule.

## Mock fixtures and expected oracles

These are **test specifications**, not implemented gameplay/save tests. Fixture
builders in the eventual T013 console suite should use the same fail-fast/exit-1
convention as `Tests/Simulation.Tests/Program.cs`; no test adapter is required.
Do not claim the existing seven T002 groups exercise these fixtures.

### F00: complete empty payload projection

This JSON is a complete field-shape mock of `Checkpoint`, without the binary
envelope. `mock-build-1` and zero digests are placeholders resolved only by a
test-only catalog with exactly these settings and empty definitions; production
resolution must reject that catalog. This is not a shipped loadable save.

```json
{
  "metadata": {
    "schemaVersion": 1, "hashVersion": 2,
    "algorithms": [
      { "tag": 1, "version": 1 }, { "tag": 2, "version": 1 },
      { "tag": 3, "version": 1 }, { "tag": 4, "version": 1 },
      { "tag": 5, "version": 1 }, { "tag": 6, "version": 1 },
      { "tag": 7, "version": 1 }
    ],
    "worldId": 1, "seed": 42, "buildId": "mock-build-1",
    "dataDigest": "0000000000000000000000000000000000000000000000000000000000000000",
    "configDigest": "0000000000000000000000000000000000000000000000000000000000000000",
    "features": [],
    "settings": {
      "tickDurationMicros": 100000, "ticksPerDay": 100,
      "daysPerYear": 400, "commandCapacity": 1024,
      "eventCapacity": 4096, "maxEventsPerTick": 4096,
      "decisionBudget": 0, "pathExpansionBudget": 0,
      "planningExpansionBudget": 0, "memoryCapacity": 64,
      "relationshipCapacity": 32, "historyPageCacheCapacity": 256
    },
    "lastCompletedTick": 0,
    "calendar": { "elapsedTicks": 0, "day": 0, "tickOfDay": 0 }
  },
  "admission": {
    "counters": {
      "nextEntityId": 1, "nextCommandSequence": 1,
      "nextEventSequence": 1, "nextSchedulerOrdinal": 1,
      "nextActionId": 1, "nextPathRequestId": 1, "nextMemoryId": 1
    },
    "commands": [], "grants": []
  },
  "world": {
    "map": null, "entities": [], "resources": [],
    "environment": null, "relationships": [], "memories": []
  },
  "execution": {
    "actions": [], "work": [], "pendingEvents": [], "paths": [],
    "aiContinuations": [],
    "budgets": { "decisionCredits": 0, "pathExpansionCredits": 0, "planningCredits": 0 }
  },
  "continuation": {
    "rng": [],
    "eventLog": { "oldestAvailable": 1, "latestSequence": 0, "records": [] },
    "history": { "milestones": [], "deathSummaries": [], "links": [] }
  }
}
```

### F01: populated boundary builder recipe

Use a separate mock catalog with features 1–7, a 4×4 walkable map, species 1,
resource 1, action/need/trait/cause keys fixed in that catalog and positive work
budgets. Set completed tick 10, calendar `(10,0,10)`. Create alive entities 1 and
2 (birth tick -100), and entity 3 dead at tick 10, plus all required species
components. Put exactly 1,000 food units (one whole unit) in node `(cellIndex=5,
resourceKey=1)`. Configure rates so no unrelated death/growth occurs through tick
110. All values not varied come from an explicit valid builder baseline.

- Set counters `(nextEntityId,nextCommandSequence,nextEventSequence,
  nextSchedulerOrdinal,nextActionId,nextPathRequestId,nextMemoryId)` to
  `(4,3,4,8,3,2,2)`. Grant issuer 7 God. Queue two commands with sequences 1,2,
  target tick 11 and issuer 7. For the stock contention oracle use a **fixture-only**
  `TestConsume { cellIndex:u32, resourceKey:Key, amount:Fx }` variant with tag
  4,294,967,295, amounts 1,000 each. It belongs to a separately identified test
  schema/catalog; production schema 1 must reject it. The production variant
  instead queues two Spawn commands and checks ordered allocation/outcomes.
- Entity 1 owns action 1, a timed rest started 8, lastProgress 10, due 15,
  progress 2,000, settledProgress 0, no reservation, matched ActionTimer work
  ordinal 1. Entity 2 owns Move action 2 with pending path 1; that path has a
  nonempty valid open/closed frontier after one expansion, and Path work ordinal
  2 due 11. Minds point to the matching actions. Add Decision work ordinal 3 due
  9 (overdue discretionary backlog), required future Vital work ordinals 4,5 for
  living entities due 12, and Growth ordinal 6 due 12. Add pending observation
  ordinal 7 due 14. Every source/target/parent/frontier has explicit valid keys.
- Event ring contains sequence 1 at tick 8 (causal observation of 1 and 2),
  sequence 2 at tick 9 (observation of 2 and 3), sequence 3 at tick 10 (Death 3).
  All three are promoted durable milestones; create exact participant links and
  one DeathSummary for 3. Memory id 1 for owner 1 references sequence 1. Add one
  directional relationship 1→2, with no invented reciprocal relationship.
- Prewarm `(tag=1,scope=0)`. Initialize `(tag=2,scope=1)`, draw three times, and
  save its internal state. Also exercise the independent known-answer stream
  seed 42/tag 2/scope 17: initial `a95b939b9ebb349a`, draw values
  `5fb88fd6df7259e5`, `b8b82154685001e7`; after two draws the saved state is
  `e5ca870e9d502cc4`. Use a standalone RNG fixture for scope 17 unless identity
  17 has been explicitly added; do not add a dangling entity stream to F01.

### Roundtrip and boundary matrix

| Fixture | Procedure | Required assertion |
|---|---|---|
| R00 / §9.1–5 | Encode/decode F00, then encode again. | Canonical payload bytes identical; zero-length queues/log/history preserved; no RNG stream created and all counters remain 1. |
| R01 / H3/save | Fork F01 after admission: A runs uninterrupted; B saves/loads into a fresh staged world. Run both 100 ticks (11–110) with identical later admissions. | Compare StateHash v2, ordered emitted event bytes/EventHash, every initialized RNG state, time, next IDs/sequences/ordinals and command outcome correlation **every tick**. Mock stock case: command 1 Applied, 2 Rejected, stock exactly 0; each outcome occurs once. Production Spawn case: IDs 4 then 5, ordered outcomes, nextEntityId 6. |
| R02 / §9.4 | Capture F01 with overdue Decision work and partial path search; repeat with equal-cost frontier nodes and tied candidates in the next atomic utility decision. | Queue keys, frontier/closed costs, parent chain and next insertion ordinal survive; first resumed work, tie choice and each bounded expansion agree with uninterrupted run. No action restarts or resource credit repeats. Nonempty partial AI is rejected until its versioned perception schema exists. |
| R03 / H4 | Save exactly on 3's death tick; load, request snapshot, then Step. Also save after the following tick. | Tick D snapshot contains Dead 3 with no work; D+1 omits it; durable details/death/parentage remain in both saves; a later spawn never reuses 3. |
| R04 / H2 | Build 50 observation events, one per tick. Save/load with capacity 50, then separately capacity 4 and matching N1 cap. | Capacity 50 reads 1–50 in pages of 7; capacity 4 yields Gap [1,46], cursor 46 then 47–50; 50 empty, 51/negative/limit 257 invalid. Repeated reads are non-consuming. |
| R05 / N2 | Save A with X alive; kill X and save B; load A while B's history/cache exists. Continue A until its sequence numbers overlap B's old suffix. | ReadHistory/ReadEntityDetails expose no death of X from B; no future milestone/link/cache leaks, including reused sequence numbers. B remains a separately valid file. |
| R06 / M5 | Valid history with 300 milestones and old death summaries; save/load; page at most 7 records. Separately reach exactly 64 memories/32 links, then insert the 65th/33rd after load with tied importance/time. | Earliest milestone/death still readable, cache <=256, sparse exclusive cursors work; next eviction matches uninterrupted stable-ID tie break. History/UI reads never mutate NPC knowledge or StateHash. Oversized saved working memory is rejected, not evicted by loader. |
| R07 / M2/M3 | R01 in two processes; perturb host sleep, camera and hash-collection insertion/removal order in B; include world and entity streams drawn different counts. | Every continuation hash/event agrees; supported identical build/data/config only. Keep the existing T002 schema-1 golden test unchanged. |
| R08 / N4 | Save queued God command and trusted grants; separately deny Observer, unknown issuer and payload self-grant on admission. | Saved God command executes once; denied admissions use no sequence; forbidden grant fields fail parsing. Execution rechecks any legitimate in-timeline grant change. |
| R09 / N1 | Tick with one command plus 5,000 other events, cap/capacity 8,192; capture after admission and compare loaded/uninterrupted tick. | Host reading every tick sees the command's correlated outcome in both runs. Config capacity < cap fails validation; T003 must prove its actual cap/aggregation semantics. |
| R10 / limits | Exercise next-ID/sequence/ordinal at `i64.MaxValue`, and at MaxValue-1 in independent fixtures; resource quantities 0 and configured maximum; day/year boundary and nonzero rate remainders. | Exact restoration, checked exhaustion before mutation, no rounding drift or invented resource; counters/days/calendar agree. No mutation-based mock uses the exhausted counter. |
| R11 / storage | Inject create, short write, flush, verification, backup/replace, missing file and load validation failures; preserve byte copies of old slot/backup and live hash. | Explicit StorageFailure or validation result; old valid world/files remain byte-identical; retry can load the old slot. On successful swap, old receipts/cursors/publications are discarded. |

### Single-fault corruption fixtures

For structural/semantic mutations, rebuild the envelope length/digest so the test
reaches that validator. Checksum tests deliberately do not repair the checksum.
For **every** rejected load assert unchanged live StateHash/events/history/RNG/
counter values and unchanged valid slot/backup bytes. No partial DTO is published.

| ID | Mutation from a valid mock | Expected category / rule |
|---|---|---|
| C01 | Truncate header/payload; alter a payload byte; wrong length; append trailing byte. | Malformed or ChecksumMismatch; no recovery by guessing. |
| C02 | Unknown schema/hash/algorithm version, feature or union tag; production load of TestConsume; missing required field/null tag 2/duplicate fixture key/invalid UTF-8. | UnsupportedVersion or Malformed. |
| C03 | Different WorldId in a queued command, unsupported build/data/config digest or contradictory saved settings. | IdentityMismatch. |
| C04 | Counter 0/negative; nextEntityId equal to dead 3 or nextCommandSequence equal to queued 2; event/ordinal/action/path/memory counter not above a reference. | InvalidCounter; test each counter separately. |
| C05 | Duplicate entity/memory/RNG key/grant; duplicate command sequence; swap queued commands; wrong target tick, including past or two ticks ahead. | InvalidOrder or InvalidState. |
| C06 | Negative stock, amount>capacity, health above species max, invalid fixed-point remainder, arithmetic overflow in width*height or length. | InvalidState or LimitExceeded. |
| C07 | Unknown species/need/cause key; dangling parent/actor/action/path/stock/history source; cross-world or cyclic parentage; ID 0 instead of null. | InvalidReference. A durable deceased target is a separate valid positive-control fixture. |
| C08 | Missing/duplicate ring sequence, descending tick, latest/oldest inconsistent with counters or capacity, record tick in future. | InvalidOrder or InvalidState. |
| C09 | Duplicate/missing Death milestone or summary; contradictory cause; missing participant link; ring/history overlap differs; milestone at nextEventSequence. | InvalidReference or InvalidState; no future timeline records admitted. |
| C10 | Dead actor still has action/work; older dead entity in live entity table; health/life/death mismatch; reservation exceeding source or transferred>requested. | InvalidState; no loader repair/extra refund. |
| C11 | Reordered/duplicate frontier, parent cycle, g+h overflow, bad route cursor, future terrain revision, reused nextInsertionOrdinal, nonempty partial AI or nonzero budget carry under v1. | InvalidOrder or InvalidState. |
| C12 | More than saved command/memory/relationship caps; array/payload above host ceiling; unknown enabled subsystem with empty omitted state. | LimitExceeded or UnsupportedVersion; no truncation. |
| C13 | Rng state replaced with last output (well-formed) or one legal progress/remainder value changed. | May pass structural validation; R01/R07 continuation/hash oracle must detect divergence. Do not promise a checksum detects correctly re-signed semantic tampering. |

## Acceptance and next implementation step

SUB-T013-SCHEMA acceptance is a reviewable draft covering §9 items 1–5 and explicit
roundtrip/corruption mock outlines, with no `Simulation/` edits. F00 can be parsed
and its shapes/counts checked now; R00–R11/C01–C13 require the future T013 codec
and owning gameplay systems and are **NOT RUN** in this documentation subtask.
No benchmark is meaningful for this change.

Before T013 implementation, compare these fields with completed T003–T012 state,
settle the N1 policy and production command/action registries, and record needed
schema/algorithm revisions or ADRs. Then implement the versioned staged codec
and the fixtures above in the existing headless suite. Passing the current T002
suite alone cannot establish save/load acceptance.
