namespace FantasyWorld.Simulation;

/// <summary>Taming tuning (T019). Feeding costs town food; the animal may refuse; trust builds per accepted feed.</summary>
public sealed record TamingConfig(int TameScore = 120, long FoodReserve = 40, int TrustPerFeed = 20, int TrustLostOnRefusal = 10,
    int BaseAcceptPercent = 65, int CooldownTicks = 60, int GiveUpTicks = 120, int BraveTamer = 700, int BraveTamerStrong = 900)
{
    public static TamingConfig Default { get; } = new();

    internal void Validate()
    {
        foreach (long v in new[] { TameScore, TrustPerFeed, CooldownTicks, GiveUpTicks }) ArgumentOutOfRangeException.ThrowIfLessThan(v, 1);
        foreach (long v in new[] { FoodReserve, TrustLostOnRefusal, BraveTamer, BraveTamerStrong }) ArgumentOutOfRangeException.ThrowIfNegative(v);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(BaseAcceptPercent, 100);
        ArgumentOutOfRangeException.ThrowIfNegative(BaseAcceptPercent);
    }

    internal void WriteCanonical(BinaryWriter w)
    {
        foreach (long v in new[] { TameScore, FoodReserve, TrustPerFeed, TrustLostOnRefusal, BaseAcceptPercent, CooldownTicks, GiveUpTicks, BraveTamer, BraveTamerStrong }) w.Write(v);
    }
}

/// <summary>
/// T019 taming. An idle, safe adult townsperson walks to a nearby untamed animal of a tameable species and feeds it one unit
/// of town food (only while the town keeps its reserve). The animal accepts or refuses (a deterministic roll that its fear
/// lowers and the feeder's sociability raises): acceptance adds trust toward that feeder, refusal costs trust and scares it.
/// At the species' TameTrust the animal is tamed by the feeder's town: it stays near the town, is not feared by its people,
/// and a tamed hunter no longer takes domestic or tamed animals. The bond is a durable milestone and outlives the feeder.
/// </summary>
public sealed partial class SimulationWorld
{
    private TamingConfig TameCfg => options.Taming;

    private bool IsEligibleFeeder(EntityState feeder, long now, out Settlement? town)
    {
        town = null;
        if (feeder.LifeState != LifeStates.Alive || !IsSapient(SpeciesOf(feeder)) || feeder.Job == Job.Guard
            || feeder.OnTrip || StageOf(feeder, now) == LifeStage.Juvenile) return false;
        town = SettlementOf(feeder);
        return town is not null && town.Food > TameCfg.FoodReserve;
    }

    private bool HasActiveAttemptClaim(EntityState animal, EntityState self, long now)
    {
        if (animal.TamerId == 0 || animal.TamerId == self.Id.Value || now >= animal.TameAttemptUntil) return false;
        if (FindLive(animal.TamerId) is not (int ti and >= 0)) return false;
        var current = entities[ti];
        return current.LifeState == LifeStates.Alive && current.Job != Job.Guard && !current.OnTrip;
    }

    private bool CanFeedAnimal(EntityState feeder, EntityState animal, long now) =>
        IsEligibleFeeder(feeder, now, out _) && animal.LifeState == LifeStates.Alive && animal.TamedTo == 0
        && animal.SettlementId == 0 && SpeciesOf(animal) is { TameTrust: > 0 } && !HasActiveAttemptClaim(animal, feeder, now);

    // ---- K2: courage ---------------------------------------------------------------------------

    private bool BraveTamingOn => TameCfg.BraveTamer <= 1000; // above the bravery scale: switched off

    private struct OtherBeastVisitor : IGridVisitor
    {
        public SimulationWorld World;
        public EntityState Actor, Courted;
        public long Now;
        public bool Found;

        public bool Visit(long id)
        {
            World.candidateVisitsThisTick++;
            if (id == Actor.Id.Value || id == Courted.Id.Value) return true;
            var o = World.entities[World.FindLive(id)];
            if (o.LifeState != LifeStates.Alive || !World.ThreatTo(Actor, o)) return true;
            int d = Math.Abs(o.X - Actor.X) + Math.Abs(o.Y - Actor.Y);
            if (d > World.MindCfg.PerceptionRadius) return true;
            Found = d <= World.DangerCfg.VillagerFleeDistance || World.IsStrongThreat(o, Now)
                || o.Mind.Kind is ActionKind.Hunt or ActionKind.Defend && o.Mind.TargetEntity == Actor.Id.Value;
            return !Found;
        }
    }

    /// <summary>The scan reports only the nearest beast, so before overlooking that one, look for another that matters.</summary>
    private bool AnotherBeastMatters(EntityState e, EntityState courted, long now)
    {
        int visits = QuerySliceBudgetNow();
        if (visits <= 0) return true; // unable to look: stay wary
        int bucket = 0;
        long last = 0;
        var visitor = new OtherBeastVisitor { World = this, Actor = e, Courted = courted, Now = now };
        bool complete = grid.QueryRange(e.X, e.Y, MindCfg.PerceptionRadius, 0, 0, visits, ref bucket, ref last, ref visitor, out _);
        return visitor.Found || !complete && !visitor.Found;
    }

    /// <summary>Brave enough, free and unhurt by it: this person could walk up to this feared animal and feed it.</summary>
    private bool DaresToFeed(EntityState e, EntityState animal, long now)
    {
        if (!CanFeedAnimal(e, animal, now)) return false;
        bool engaged = e.Mind.Kind == ActionKind.Tame && e.Mind.TargetEntity == animal.Id.Value
            || animal.TamerId == e.Id.Value && now < animal.TameAttemptUntil;
        if (!engaged && InTownGrounds(animal.X, animal.Y)) return false; // a beast among the houses is a matter for defence
        if (e.UnreachableFoe == animal.Id.Value && e.UnreachableUntil > now && Math.Abs(animal.X - e.X) + Math.Abs(animal.Y - e.Y) > 1) return false;
        if (e.Psyche.Bravery < (IsStrongThreat(animal, now) ? TameCfg.BraveTamerStrong : TameCfg.BraveTamer)) return false;
        if (animal.Mind.Kind is ActionKind.Hunt or ActionKind.Defend && animal.Mind.TargetEntity == e.Id.Value) return false;
        foreach (var m in e.Psyche.Memories)
            if (m.Kind == MemoryKind.WasAttacked && m.Subject == animal.Id.Value && now - m.LastRelevantTick <= PsyCfg.DangerMemoryTicks) return false;
        var v = e.Vitals.At(now, options.Vitals);
        // Only the fit: nobody hurt, ill, worn out or due in bed.
        return v.Hunger < MindCfg.EatStartNeed && v.Thirst < MindCfg.DrinkStartNeed && v.Health >= BodyCfg.InjuredRestHealth
            && !IsSick(e, now) && FatigueAt(e.Mind, now) < MindCfg.RestStartFatigue && !WantsToSleep(e, v, now)
            && !IsTownAlarmActiveForMember(e, SettlementOf(e), now) && !AnotherBeastMatters(e, animal, now);
    }

    /// <summary>
    /// The feared animal this person is dealing with right now and so does not treat as a danger: one they are walking up to,
    /// one they fed a moment ago, or one they are free to start on.
    /// </summary>
    private bool IsCourting(EntityState e, EntityState animal, long now)
    {
        if (!BraveTamingOn || !DaresToFeed(e, animal, now)) return false;
        if (e.Mind.Kind == ActionKind.Tame) return e.Mind.TargetEntity == animal.Id.Value;
        if (e.Mind.Kind is ActionKind.Flee or ActionKind.Sleep or ActionKind.Rest or ActionKind.Defend or ActionKind.Gather or ActionKind.Mate) return false;
        if (animal.TamerId == e.Id.Value && now < animal.TameAttemptUntil) return true;
        // Free to start: ordinary work can wait for such a chance; sleep, a fight, an alarm or a child's meal cannot.
        if (e.Mind.Kind == ActionKind.Work && e.WorkGoal is WorkGoal.FetchForChild or WorkGoal.FeedChild) return false;
        return !OnCooldown(e.Mind, ActionKind.Tame, now);
    }

    private bool IsFearedTarget(EntityState e) => FindLive(e.Mind.TargetEntity) is int i and >= 0 && ThreatTo(e, entities[i]);

    /// <summary>A wild beast born to a tamed mother of a kind people fear is raised in the town, not loose inside it.</summary>
    private void RaiseTame(EntityState mother, EntityState child)
    {
        if (!BraveTamingOn || mother.TamedTo == 0 || !options.Species.Values.Any(s => IsSapient(s) && s.Fears.Contains(child.Species))) return;
        child.TamedTo = mother.TamedTo;
        child.TamerId = mother.TamerId;
        child.Trust = mother.Trust;
        child.HomeX = mother.HomeX;
        child.HomeY = mother.HomeY;
        perceptionVersion++;
    }

    internal void RememberAttackForTest(long id, long foe)
    {
        var other = entities[FindLive(foe)];
        Remember(entities[FindLive(id)], MemoryKind.WasAttacked, foe, other.X, other.Y, tick);
    }

    internal void SetClaimForTest(long id, long tamer, int ticks)
    {
        var e = entities[FindLive(id)];
        e.TamerId = tamer;
        e.TameAttemptUntil = tick + ticks;
        perceptionVersion++;
    }

    /// <summary>Metered scan for nearest untamed animal of a tameable species within perception without an active claim.</summary>
    private bool TryScanTameCandidate(EntityState e, long now, out EntityState? candidate)
    {
        candidate = null;
        bool done = RunCachedBestScan(
            e, ScanPhase.Tame, null, ScanCacheKind.TameUnclaimed, 0, 0,
            e.X, e.Y, e.X, e.Y, MindCfg.PerceptionRadius, long.MaxValue, now, shareInCache: true,
            out candidate, out _, out bool sawActiveClaim);
        if (done && (sawActiveClaim || candidate?.TamerId != 0))
            scanResultCache.Remove((ScanCacheKind.TameUnclaimed, 0, 0, e.X, e.Y));
        return done;
    }

    private void TameStep(EntityState e, long now)
    {
        var animal = FindLive(e.Mind.TargetEntity) is int ai and >= 0 ? entities[ai] : null;
        if (animal is null || now >= e.Mind.HuntUntil || !CanFeedAnimal(e, animal, now))
        {
            e.Mind.NoWorkUntil = now + TameCfg.CooldownTicks;
            FinishAction(e, now);
            return;
        }
        if (Math.Abs(animal.X - e.X) + Math.Abs(animal.Y - e.Y) > 1)
        {
            int step = ChaseStep(e, animal);
            if (step >= 0) MoveTo(e, step);
            else if (BraveTamingOn && ThreatTo(e, animal))
            {
                e.UnreachableFoe = animal.Id.Value; // K2: no way round to it; leave it be rather than stand staring
                e.UnreachableUntil = now + 3 * MindCfg.UnreachableCooldownTicks;
                e.Mind.NoWorkUntil = now + TameCfg.CooldownTicks;
                FinishAction(e, now);
                return;
            }
            ScheduleStep(e, now + MoveTicks(e));
            return;
        }
        Feed(e, animal, now);
        e.Mind.NoWorkUntil = now + TameCfg.CooldownTicks;
        FinishAction(e, now);
    }

    private bool Feed(EntityState feeder, EntityState animal, long now)
    {
        if (!CanFeedAnimal(feeder, animal, now) || SettlementOf(feeder) is not { } town) return false;
        var before = BuyerSignature(town);
        town.Food--;
        InvalidateSettlementEconomy(town, before);
        var sd = SpeciesOf(animal)!;
        if (animal.TamerId != feeder.Id.Value) { animal.TamerId = feeder.Id.Value; animal.Trust = 0; } // trust is personal
        animal.TameAttemptUntil = now + (long)TameCfg.CooldownTicks + TameCfg.GiveUpTicks;
        perceptionVersion++;
        int chance = Math.Clamp(TameCfg.BaseAcceptPercent - FearAt(animal, now) / 20 + feeder.Psyche.Sociability / 50, 5, 95);
        bool accepted = (int)(streams[PsycheStream].Draw() % 100) < chance;
        if (accepted)
        {
            var v = animal.Vitals.At(now, options.Vitals);
            animal.Vitals = new VitalsAnchor(now, Math.Max(0, v.Hunger - options.Vitals.FoodPerUnit), v.Thirst, v.Health);
            ScheduleDeath(animal);
            int room = sd.TameTrust - animal.Trust;
            animal.Trust += room <= 0 ? 0 : Math.Min(room, TameCfg.TrustPerFeed);
            Relate(animal, feeder.Id.Value, 200, now);
        }
        else
        {
            animal.Trust = Math.Max(0, animal.Trust - TameCfg.TrustLostOnRefusal);
            RaiseFear(animal, 500, now);
        }
        Emit(new WorldEvent(0, now, EventKinds.TameFed, 0, feeder.Id.Value, animal.Id.Value, animal.X, animal.Y, accepted ? 1 : 0, animal.Trust));
        if (animal.Trust < sd.TameTrust) return true;
        animal.TamedTo = town.Id;
        animal.TameAttemptUntil = 0; // completed bond outlives the feeder without holding an attempt lock
        animal.HomeX = town.X;
        animal.HomeY = town.Y;
        long sequence = Emit(new WorldEvent(0, now, EventKinds.AnimalTamed, 0, feeder.Id.Value, animal.Id.Value, animal.X, animal.Y, town.Id, animal.Species), critical: true);
        milestones.Add(new WorldEvent(sequence, now, EventKinds.AnimalTamed, 0, feeder.Id.Value, animal.Id.Value, animal.X, animal.Y, town.Id, animal.Species));
        return true;
    }

    private Settlement? TamedHome(EntityState e) => e.TamedTo > 0 && e.TamedTo <= settlements.Count ? settlements[e.TamedTo - 1] : null;

    internal void SetTrustForTest(long id, long tamer, int trust)
    {
        var e = entities[FindLive(id)];
        e.TamerId = tamer;
        e.Trust = trust;
        perceptionVersion++;
    }

    internal ulong PsycheRngStateForTest => streams[PsycheStream].State;
}
