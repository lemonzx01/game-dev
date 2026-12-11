namespace FantasyWorld.Simulation;

/// <summary>When a species is asleep (R1). Values are part of the species hash schema.</summary>
public enum SleepPattern { None = 0, Diurnal = 1, Nocturnal = 2 }

/// <summary>
/// R1 body realism: per-species hunger/thirst rates, sleep/wake cycle and faster healing at rest. Off by default so worlds
/// built for earlier scenarios keep their behaviour; the game, the benchmark and R1 tests turn it on (Enabled = true).
/// Windows are per mille of the day (0 = midnight, 500 = noon): diurnal creatures sleep from 20:00 to 05:00, nocturnal ones
/// from 09:00 to 16:00. Healing (VitalsConfig.RegenPerTick) is multiplied while resting or asleep; sleep also restores
/// fatigue faster than resting.
/// </summary>
public sealed record BodyConfig(bool Enabled = false, int DiurnalStart = 833, int DiurnalEnd = 208, int NocturnalStart = 375, int NocturnalEnd = 667,
    int SleepScore = 280, int FatigueRecoveryMultiplier = 2, int RestHealPercent = 250, int SleepHealPercent = 400,
    int AwareDistance = 2, int NoiseRadius = 6, bool GuardsKeepWatch = true,
    long InjuredRestHealth = 500_000, long RecoveredHealth = 800_000, int InjuredRestScore = 220, bool SeasonalBreeding = true,
    int RoamSteps = 12, int RoamHeadingTicks = 600, bool PredatorsAvoidTowns = true, int HungryLeashExtra = 0)
{
    public static BodyConfig Default { get; } = new();

    /// <summary>The realistic setting used by the game.</summary>
    public static BodyConfig Realistic { get; } = new(Enabled: true);

    internal void Validate()
    {
        foreach (int v in new[] { DiurnalStart, DiurnalEnd, NocturnalStart, NocturnalEnd })
        {
            ArgumentOutOfRangeException.ThrowIfNegative(v);
            ArgumentOutOfRangeException.ThrowIfGreaterThan(v, 999);
        }
        foreach (int v in new[] { SleepScore, FatigueRecoveryMultiplier, RestHealPercent, SleepHealPercent })
            ArgumentOutOfRangeException.ThrowIfLessThan(v, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(FatigueRecoveryMultiplier, 100);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(RestHealPercent, 1000);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(SleepHealPercent, 1000);
        ArgumentOutOfRangeException.ThrowIfNegative(AwareDistance);
        ArgumentOutOfRangeException.ThrowIfNegative(NoiseRadius);
        if (DiurnalStart == DiurnalEnd || NocturnalStart == NocturnalEnd) throw new ArgumentException("Sleep windows must not be empty.");
        ArgumentOutOfRangeException.ThrowIfNegative(InjuredRestHealth);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(RecoveredHealth, VitalsConfig.MaxHealth);
        if (RecoveredHealth < InjuredRestHealth) throw new ArgumentException("RecoveredHealth must be at least InjuredRestHealth.");
        ArgumentOutOfRangeException.ThrowIfLessThan(InjuredRestScore, 1);
        ArgumentOutOfRangeException.ThrowIfNegative(RoamSteps);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(RoamSteps, 64);
        ArgumentOutOfRangeException.ThrowIfLessThan(RoamHeadingTicks, 1);
        ArgumentOutOfRangeException.ThrowIfNegative(HungryLeashExtra);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(HungryLeashExtra, 64);
    }

    internal void WriteCanonical(BinaryWriter w)
    {
        w.Write(Enabled);
        foreach (int v in new[] { DiurnalStart, DiurnalEnd, NocturnalStart, NocturnalEnd, SleepScore, FatigueRecoveryMultiplier,
                     RestHealPercent, SleepHealPercent, AwareDistance, NoiseRadius })
            w.Write(v);
        w.Write(GuardsKeepWatch);
        w.Write(InjuredRestHealth);
        w.Write(RecoveredHealth);
        w.Write(InjuredRestScore);
        w.Write(SeasonalBreeding);
        w.Write(RoamSteps);
        w.Write(RoamHeadingTicks);
        w.Write(PredatorsAvoidTowns);
        w.Write(HungryLeashExtra);
    }

    /// <summary>FIX-R3 #13: with Body on, a positive base rate must not scale down to zero for any species or rest state.</summary>
    internal void ValidateRates(VitalsConfig v, IEnumerable<SpeciesDef> species)
    {
        if (!Enabled) return;
        static void Positive(long baseRate, int pct, string what)
        {
            if (baseRate > 0 && baseRate * pct / 100 == 0)
                throw new ArgumentException($"{what}: base rate {baseRate} at {pct}% rounds to zero per tick; raise the base rate or the percent.");
        }
        foreach (var d in species)
        {
            Positive(v.HungerPerTick, d.HungerPercent, $"{d.Name} hunger");
            Positive(v.ThirstPerTick, d.ThirstPercent, $"{d.Name} thirst");
        }
        Positive(v.RegenPerTick, RestHealPercent, "rest healing");
        Positive(v.RegenPerTick, SleepHealPercent, "sleep healing");
    }
}

/// <summary>
/// The realistic world used by the game and by Tests/WorldReport (RB): Body on, carcasses that last two days (predators
/// return to a kill instead of killing again), some winter forage (40% growth) and berry bushes regrowing every 240 ticks. Scenario tests keep the plain defaults.
/// LR: a hungry tamed or farm animal may graze up to 8 tiles beyond its leash.
/// </summary>
public static class Realism
{
    public static SimulationOptions Apply(SimulationOptions o) => o with
    {
        Body = BodyConfig.Realistic with { HungryLeashExtra = 8 }, // LR: a hungry tamed or farm animal grazes beyond bare grounds
        Weather = WeatherConfig.Realistic, // R4 weather, cold and heat
        Settlements = o.Settlements with { HouseCost = 20, FoodStockPerMember = 10, ParentsFeedChildren = true }, // R3 houses; R7 full stores and parents
        Economy = EconomyConfig.Realistic, // R5 spoilage, prices, migration, abandoned towns
        Trade = o.Trade with { NeedTrade = true, FoodBuyPerMember = 4, FoodKeepPerMember = 7, CutForSaleEvery = 3, StartingCoins = 250 }, // MKT need-driven trade
        Disease = DiseaseConfig.Realistic, // R6 fever from wounds, carcasses and outbreaks
        Ecology = o.Ecology with { CarcassDecayTicks = 4800 },
        Climate = o.Climate with { WinterGrowthPercent = 60, MinGrowthTemperature = -3 }, // hardy winter forage grows on milder hours
        Resources = o.Resources with { Food = o.Resources.Food with { RegrowIntervalTicks = 240 } },
        Ranged = RangedConfig.Realistic, // RG: a third of guards shoot a bow, a third a crossbow
    };
}

/// <summary>
/// R1 bodies and sleep. Each species has its own hunger and thirst rates (species percent of the global VitalsConfig rates).
/// Diurnal creatures sleep at night, nocturnal ones by day: townsfolk walk home to their town centre first, animals sleep where
/// they are. Sleepers notice threats only when very close, wake when a fight happens nearby or the window ends, and heal and
/// recover faster. All rates are applied through the vitals anchor, so every existing vitals read stays correct.
/// </summary>
public sealed partial class SimulationWorld
{
    private BodyConfig BodyCfg => options.Body;

    /// <summary>Asleep (not merely walking home to sleep).</summary>
    private static bool IsAsleep(EntityState e) => e.Mind.Kind == ActionKind.Sleep && e.Mind.Resting;

    // ---- Body rates (species + rest state) through the vitals anchor --------------------------

    private void ApplyBodyRates(EntityState e)
    {
        var d = BodyCfg.Enabled ? SpeciesOf(e) : null;
        e.HungerPct = d?.HungerPercent ?? 100;
        e.ThirstPct = d?.ThirstPercent ?? 100;
        e.RegenPct = !BodyCfg.Enabled || !e.Mind.Resting ? 100 : e.Mind.Kind == ActionKind.Sleep ? BodyCfg.SleepHealPercent : BodyCfg.RestHealPercent;
        e.Vitals = e.Vitals; // re-stamp the anchor with the rates (no time change)
    }

    /// <summary>Called when the rest state changes: closes the vitals segment at `now` under the old rates, then applies the new ones.</summary>
    private void ReanchorBody(EntityState e, long now)
    {
        if (!BodyCfg.Enabled || e.LifeState != LifeStates.Alive) return; // FIX-R3 #5: Body off keeps pre-R1 anchors
        var v = e.Vitals.At(now, options.Vitals);
        e.Vitals = new VitalsAnchor(now, v.Hunger, v.Thirst, v.Health);
        ApplyBodyRates(e);
        ScheduleDeath(e);
    }

    // ---- Windows -------------------------------------------------------------------------------

    /// <summary>The sleep window in ticks of the day, or null (no sleep, Body off, or a window that collapses to nothing
    /// after rounding per mille to whole ticks; FIX-R3 #8).</summary>
    private (long Start, long End)? SleepWindow(EntityState e)
    {
        if (!BodyCfg.Enabled) return null;
        (int s, int end) = SpeciesOf(e)?.Sleep switch
        {
            SleepPattern.Diurnal => (BodyCfg.DiurnalStart, BodyCfg.DiurnalEnd),
            SleepPattern.Nocturnal => (BodyCfg.NocturnalStart, BodyCfg.NocturnalEnd),
            _ => (-1, -1),
        };
        if (s < 0) return null;
        long a = WindowTick(s), b = WindowTick(end);
        return a == b ? null : (a, b);
    }

    private long TickOfDay(long now) => now % options.Calendar.TicksPerDay;

    private long WindowTick(int perMille) => (long)options.Calendar.TicksPerDay * perMille / 1000;

    private bool InSleepWindow(EntityState e, long now)
    {
        if (SleepWindow(e) is not { } w) return false;
        long tod = TickOfDay(now);
        return w.Start < w.End ? tod >= w.Start && tod < w.End : tod >= w.Start || tod < w.End;
    }

    /// <summary>The next tick at which this creature's sleep window ends (always after `now`; long arithmetic).</summary>
    private long WakeTick(EntityState e, long now)
    {
        long day = options.Calendar.TicksPerDay;
        long end = SleepWindow(e)!.Value.End;
        long delta = ((end - TickOfDay(now)) % day + day) % day;
        return now + (delta == 0 ? day : delta);
    }

    private bool WantsToSleep(EntityState e, VitalsView v, long now) =>
        InSleepWindow(e, now) && (v.Hunger < MindCfg.EatStartNeed || NothingToEat(e, v, now)) && v.Thirst < MindCfg.DrinkStartNeed
        && !(BodyCfg.GuardsKeepWatch && e.Job == Job.Guard);

    /// <summary>
    /// K38: a town member with nothing to eat that it would go and get: its last food search found nothing in reach (the
    /// cooldown still runs), its town's store is empty, and it has no food to fetch next. Food to fetch is food of its own
    /// in hand (<see cref="HoldsOwnFood"/>), whoever holds it: the walk home takes it to the store, or the member keeps it
    /// for its work, which delivers it at the centre or feeds its hungry child, now or once a fatigue rest is over
    /// (<see cref="TakesFoodHome"/>; asking only for the walk home here put a worn-out parent to bed with its child's food
    /// in hand). For a member that would work before it rests (<see cref="WorksFirst"/>) it is also a trip's or a trade's
    /// food in hand, which its work carries on, and a ripe crop within reach that work harvests. A badly hurt, feverish or
    /// worn-out member rests rather than work, and children and guards are given no work, so for them these two do not
    /// count: they do not keep it out of bed or out of the cold.
    /// Hungry as it is, it may sleep at home and go indoors in the cold rather than stand outside. When the cooldown ends it
    /// gets up to search again once its hunger outweighs the bed it is in (SleepScore + InertiaBonus: from 430k by default).
    /// </summary>
    private bool NothingToEat(EntityState e, VitalsView v, long now) => e.Mind.NoFoodUntil > now && NothingToFetch(e, v, now);

    /// <summary>
    /// K38: the rest of <see cref="NothingToEat"/>, without the failed search: the town's store is empty and the member has
    /// no food to fetch next. Asked alone where no food search can come first: for a walk home that is already chosen
    /// (<see cref="NeedsShelter"/>, for its route).
    /// </summary>
    private bool NothingToFetch(EntityState e, VitalsView v, long now) =>
        SettlementOf(e) is { Food: <= 0 } town && !HoldsOwnFood(e)
        && !(WorksFirst(e, v, now) && (CarriesFood(e) || RipeCropInReach(e, town, now)));

    private static bool CarriesFood(EntityState e) => e.CarryKind == ResourceKind.Food && e.CarryAmount > 0;

    /// <summary>K38: food in hand that is the member's own load: not a trip's, and not goods for a trade partner.</summary>
    private static bool HoldsOwnFood(EntityState e) => CarriesFood(e) && !e.OnTrip && e.TradePartner == 0;

    /// <summary>
    /// K38: food in hand that the walk home for needs takes to the store (<see cref="HomeForNeedsScore"/>, which
    /// outranks any rest but a worn-out one; arriving at the centre puts the load in the store): its own load. A member
    /// that works before it rests (<see cref="WorksFirst"/>) takes it from beyond the town centre (at the centre its
    /// work delivers it); one that rests instead takes it from anywhere, the centre included, as its work would not
    /// deliver it. Neither while a hungry child of its own is in reach and its work would feed the child from its hands
    /// (R7) now or after a fatigue rest (<see cref="WorksOnceRested"/>): a worn-out parent rests a while, then feeds
    /// the child (if the rest, in the cold or starving, hurts it below InjuredRestHealth first, it takes the food home
    /// after all). A badly hurt or feverish one takes the food home child or not: its rest is long, its work would not
    /// feed the child meanwhile, and held, the food fed no one. The child holds back the walk as it is chosen. A parent
    /// already on its way home walks on for its 30-tick commitment, then only on the running action's bonus (300; on a
    /// walk for water, the thirst score + 150): while its food-search cooldown runs it goes on to the store; once it
    /// has ended, a food search (hunger/1000, winning ties) takes over when it reaches that score, and one that finds
    /// nothing sends the parent to feed the child.
    /// </summary>
    private bool TakesFoodHome(EntityState e, Settlement home, VitalsView v, long now) =>
        HoldsOwnFood(e)
        && (!WorksFirst(e, v, now) || Math.Max(Math.Abs(e.X - home.X), Math.Abs(e.Y - home.Y)) > AtTownCentre)
        && !(WorksOnceRested(e, v, now) && HungryChild(e, e.X, e.Y) is not null);

    /// <summary>
    /// K38: a town worker (PlanWork gives children and guards no work) that Think would send to its work before it rests: not
    /// badly hurt (Body on), not feverish, not worn out.
    /// </summary>
    private bool WorksFirst(EntityState e, VitalsView v, long now) =>
        WorksOnceRested(e, v, now) && FatigueAt(e.Mind, now) < MindCfg.RestStartFatigue;

    /// <summary>K38: a town worker that is not badly hurt (Body on) or feverish: it works now, or once a fatigue rest is over.</summary>
    private bool WorksOnceRested(EntityState e, VitalsView v, long now) =>
        StageOf(e, now) != LifeStage.Juvenile && e.Job != Job.Guard
        && (!BodyCfg.Enabled || v.Health >= BodyCfg.InjuredRestHealth) && !IsSick(e, now);

    /// <summary>
    /// K38: a ripe crop in the member's town that its work would harvest (PlanWork's harvest; an empty store has room): one
    /// within the harvest search's reach (PerceptionRadius), or any when the member is on a trip or beyond the town grounds,
    /// as PlanWork then walks it home first. A plot by a danger the member remembers does not count: the harvest search
    /// keeps clear of it (Paths). In a town that keeps no food reserve (BirthFoodReserve 0, not a preset) PlanWork puts
    /// house work that is wanted before the harvest even on an empty store: the member builds first and harvests after,
    /// which still feeds it sooner than a night's sleep, so the crop counts there too.
    /// </summary>
    private bool RipeCropInReach(EntityState e, Settlement town, long now)
    {
        bool homeFirst = e.OnTrip || Math.Max(Math.Abs(e.X - town.X), Math.Abs(e.Y - town.Y)) > TownCfg.Radius;
        bool wary = HasRecentDangerMemory(e, now);
        int width = options.MapWidth;
        foreach (var p in town.Plots)
        {
            if (p.Crop < TownCfg.HarvestMinCrop) continue;
            int px = p.Cell % width, py = p.Cell / width;
            if (wary && RemembersDangerNear(e, px, py, now)) continue;
            if (homeFirst || Math.Max(Math.Abs(px - e.X), Math.Abs(py - e.Y)) <= MindCfg.PerceptionRadius) return true;
        }
        return false;
    }

    /// <summary>
    /// K38: asleep within a tile of its town centre while the store holds food (Body on: only then does anything sleep). A
    /// hungry sleeper in its house is got up for a refilled store by the walk home (<see cref="HomeForNeedsScore"/>;
    /// arriving clears the failed food search), but that walk starts only beyond the centre, and a member with no house
    /// beds down on the centre tile: it lay beside the food until its cooldown ended, up to 100 ticks. For it Eat may
    /// start while the cooldown runs. Only where the centre can be walked to from where it lies, so that the search finds
    /// the store and does not fail into a new cooldown; and the cooldown itself is left alone, so with the store empty
    /// again there is still no search, and no walk, until it ends. Awake at the centre a member is left to its cooldown,
    /// as before K38: let through as well, a hungry harvester eats its first load and goes to bed, and the others go
    /// without (RipeCropsBeforeBed).
    /// </summary>
    private bool WakesForStore(EntityState e) =>
        IsAsleep(e) && SettlementOf(e) is { Food: > 0 } s
        && Math.Max(Math.Abs(e.X - s.X), Math.Abs(e.Y - s.Y)) <= AtTownCentre
        && CanWalk(e.X, e.Y, c => c == Cell(s.X, s.Y));

    /// <summary>Townsfolk (not on a trade trip) walk to their house, or to their town centre, before sleeping.</summary>
    private bool SleepsAtHome(EntityState e) => SettlementOf(e) is { } s && !e.OnTrip && (e.X, e.Y) != HomeSpot(e, s);

    // ---- Falling asleep and waking -------------------------------------------------------------

    /// <summary>FIX-R3 #3: at the actual bed-down tick (arrival, failed path) sleep only if still eligible; otherwise replan.</summary>
    private void SleepOrReplan(EntityState e, long now)
    {
        if (WantsToSleep(e, e.Vitals.At(now, options.Vitals), now)) BeginSleep(e, now);
        else FinishAction(e, now);
    }

    /// <summary>RB: with Body on, wild (non-sapient) animals conceive only in spring and summer, so young are not born into winter.</summary>
    private bool OutOfBreedingSeason(EntityState e, long now) =>
        BodyCfg.Enabled && BodyCfg.SeasonalBreeding && !IsSapient(SpeciesOf(e))
        && WorldTime.From(now, options.Calendar).Season is Season.Autumn or Season.Winter;

    /// <summary>
    /// FIX-R3 #11: ticks of rest (at the rest healing rate) until a wounded creature reaches RecoveredHealth; 0 if not injured.
    /// K38: also for the hungry resting on indoors (RestsOnIndoors).
    /// </summary>
    private long InjuredRestTicks(EntityState e, long now)
    {
        if (!BodyCfg.Enabled) return 0;
        var v = e.Vitals.At(now, options.Vitals);
        long rate = options.Vitals.RegenPerTick * BodyCfg.RestHealPercent / 100;
        if (rate <= 0 || v.Health >= BodyCfg.InjuredRestHealth && !RestsOnIndoors(e, v, now)) return 0;
        return Math.Min(options.Calendar.TicksPerDay, (BodyCfg.RecoveredHealth - v.Health + rate - 1) / rate);
    }

    private bool NeedsUrgent(EntityState e, long now)
    {
        var v = e.Vitals.At(now, options.Vitals);
        return v.Hunger >= MindCfg.EatStartNeed || v.Thirst >= MindCfg.DrinkStartNeed;
    }

    private void BeginSleep(EntityState e, long now)
    {
        e.Action = (int)ActionKind.Sleep; // FIX-R3 #17: the published action is Sleep only once actually asleep
        e.Mind.Path = null;
        e.Mind.AwaitingPath = false;
        SetResting(e, true, now);               // fatigue and vitals switch to sleep rates from now on
        long wake = WakeTick(e, now);
        e.Mind.CommitUntil = wake;              // stays asleep unless a threat comes very close or a fight is heard
        ScheduleStep(e, wake);
    }

    /// <summary>Leaving sleep (any switch): closes the sleep-rate segments before the action changes.</summary>
    private void EndSleep(EntityState e, long now)
    {
        if (IsAsleep(e)) SetResting(e, false, now);
    }

    private long noiseTick = -1;
    private readonly HashSet<int> noiseCells = new();

    /// <summary>
    /// A real hit at (x, y) wakes sleepers within NoiseRadius; they decide again on the next tick. Called from Hurt for every
    /// applied hit, whether or not its Attacked event fits the event log (FIX-R3 #2). Several hits on one cell in one tick
    /// are one noise (FIX-R3 #4); the coalescing set is transient (rebuilt per tick, never decides outcomes across saves).
    /// </summary>
    private void OnNoise(int x, int y, long now)
    {
        if (!BodyCfg.Enabled || BodyCfg.NoiseRadius <= 0) return;
        if (noiseTick != now) { noiseTick = now; noiseCells.Clear(); }
        if (!noiseCells.Add(Cell(x, y))) return;
        int r = BodyCfg.NoiseRadius;
        grid.Query(x, y, r, id =>
        {
            if (FindLive(id) is not (int i and >= 0)) return;
            var o = entities[i];
            if (!IsAsleep(o) || Math.Max(Math.Abs(o.X - x), Math.Abs(o.Y - y)) > r) return;
            FinishAction(o, now);
            Emit(new WorldEvent(0, now, EventKinds.WokeUp, 0, o.Id.Value, 0, o.X, o.Y, 1, 0));
        });
    }

    /// <summary>FIX-R3 #12: after an entity is restored, its sleep/rest state and death booking must be reachable.</summary>
    private string? BodyStateError(EntityState e)
    {
        if (e.LifeState != LifeStates.Alive) return null;
        if (e.Mind.Kind == ActionKind.Sleep && SleepWindow(e) is null) return "Sleep without a sleep window (Body off or no pattern).";
        if (e.Mind.Resting && e.Mind.Kind is not (ActionKind.Rest or ActionKind.Sleep)) return "Resting without a Rest or Sleep action.";
        if (e.ScheduledDeathTick != e.Vitals.DeathTick(options.Vitals).Tick) return "Death booking does not match the restored vitals.";
        return null;
    }

    internal bool IsAsleepForTest(long id) => FindLive(id) is int i and >= 0 && IsAsleep(entities[i]);

    internal (WorkGoal Goal, long NoFoodUntil) FoodSearchForTest(long id) => entities[FindLive(id)] is var e ? (e.WorkGoal, e.Mind.NoFoodUntil) : default;

    /// <summary>As if its food search had just found nothing: the search waits until `until`.</summary>
    internal void SetFoodSearchForTest(long id, long until) => entities[FindLive(id)].Mind.NoFoodUntil = until;

    /// <summary>When its water search may run again (0 or past: now).</summary>
    internal long WaterSearchForTest(long id) => entities[FindLive(id)].Mind.NoWaterUntil;

    internal void SetThirstForTest(long id, long thirst)
    {
        var e = entities[FindLive(id)];
        var v = e.Vitals.At(tick, options.Vitals);
        e.Vitals = new VitalsAnchor(tick, v.Hunger, thirst, v.Health);
        ScheduleDeath(e);
    }

    internal void MoveIntoHouseForTest(long id, int houseId) => MoveInto(entities[FindLive(id)], houses.First(h => h.Id == houseId));

    internal void SetCropForTest(int settlementId, int plotIndex, int crop) => settlements[settlementId - 1].Plots[plotIndex].Crop = crop;

    internal (int X, int Y, int Crop)[] PlotsForTest(int settlementId) =>
        settlements[settlementId - 1].Plots.Select(p => (p.Cell % options.MapWidth, p.Cell / options.MapWidth, p.Crop)).ToArray();

    internal bool ForceStartForTest(long id, ActionKind kind) =>
        TryStart(entities[FindLive(id)], kind, null, null, null, null, tick, out _);

    internal void SleepOrReplanForTest(long id) => SleepOrReplan(entities[FindLive(id)], tick);

    internal long? WakeTickForTest(long id) => SleepWindow(entities[FindLive(id)]) is null ? null : WakeTick(entities[FindLive(id)], tick);

    internal long VitalsAnchorTickForTest(long id) => entities[FindLive(id)].Vitals.Tick;

    internal void SetMindForTest(long id, ActionKind kind, bool resting)
    {
        var e = entities[FindLive(id)];
        e.Mind.Kind = kind;
        e.Action = (int)kind;
        e.Mind.Resting = resting;
    }

    internal void SetFatigueForTest(long id, long fatigue)
    {
        var e = entities[FindLive(id)];
        e.Mind.Fatigue = fatigue;
        e.Mind.FatigueTick = tick;
    }
}
