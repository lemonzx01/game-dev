namespace FantasyWorld.Simulation;

/// <summary>How a creature caught the fever (the Reason of an Infected event).</summary>
public enum InfectionSource { Contact = 1, Wound = 2, Carcass = 3, Outbreak = 4 }

public enum Illness { None = 0, Incubating = 1, Ill = 2, Immune = 3 }

/// <summary>
/// R6 disease and wounds: one fever. Off by default (the realism preset turns it on). It starts from a bad wound or a rotting
/// carcass or a rare outbreak in a town, and passes from an ill creature to its own kind nearby. It drains health every
/// IntervalTicks, but never takes a grown creature that is neither hungry nor thirsty below FloorHealth. Recovery gives immunity.
/// Meat eaters have no source of it (no foul wounds, no rot sickness), so a pack cannot be wiped out.
/// </summary>
public sealed record DiseaseConfig(bool Enabled = false, int IntervalTicks = 100, int IncubationTicks = 1200, int IllTicks = 4800,
    int ImmunityTicks = 24000, long FeverDamage = 50_000, int FedDamagePercent = 60, long WeakNeed = 500_000, long FloorHealth = 250_000,
    int SpreadPerMille = 25, int SpreadRadius = 1, int MaxContacts = 8, long WoundDamage = 100_000, int WoundPerMille = 60,
    int CarcassPerMille = 3, int OutbreakPerMille = 30, int OutbreakMinMembers = 4, int RestScore = 220, int HealShortenTicks = 1200)
{
    public static DiseaseConfig Default { get; } = new();
    public static DiseaseConfig Realistic { get; } = new(Enabled: true);

    internal void Validate()
    {
        foreach (int v in new[] { IntervalTicks, IncubationTicks, IllTicks })
        {
            ArgumentOutOfRangeException.ThrowIfLessThan(v, 1);
            ArgumentOutOfRangeException.ThrowIfGreaterThan(v, 10_000_000);
        }
        if (IllTicks < IntervalTicks) throw new ArgumentException("IllTicks must be at least IntervalTicks, or a fever could pass unnoticed.");
        foreach (int v in new[] { ImmunityTicks, HealShortenTicks, RestScore, OutbreakMinMembers })
        {
            ArgumentOutOfRangeException.ThrowIfNegative(v);
            ArgumentOutOfRangeException.ThrowIfGreaterThan(v, 100_000_000);
        }
        foreach (long v in new[] { FeverDamage, WeakNeed, FloorHealth, WoundDamage })
        {
            ArgumentOutOfRangeException.ThrowIfNegative(v);
            ArgumentOutOfRangeException.ThrowIfGreaterThan(v, VitalsConfig.MaxHealth);
        }
        foreach (int v in new[] { FedDamagePercent, SpreadPerMille, WoundPerMille, CarcassPerMille, OutbreakPerMille })
        {
            ArgumentOutOfRangeException.ThrowIfNegative(v);
            ArgumentOutOfRangeException.ThrowIfGreaterThan(v, 1000);
        }
        ArgumentOutOfRangeException.ThrowIfNegative(SpreadRadius);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(SpreadRadius, 8);
        ArgumentOutOfRangeException.ThrowIfNegative(MaxContacts);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(MaxContacts, 64);
    }

    internal void WriteCanonical(BinaryWriter w)
    {
        w.Write(Enabled);
        foreach (int v in new[] { IntervalTicks, IncubationTicks, IllTicks, ImmunityTicks, FedDamagePercent, SpreadPerMille, SpreadRadius,
                     MaxContacts, WoundPerMille, CarcassPerMille, OutbreakPerMille, OutbreakMinMembers, RestScore, HealShortenTicks })
            w.Write(v);
        foreach (long v in new[] { FeverDamage, WeakNeed, FloorHealth, WoundDamage })
            w.Write(v);
    }
}

public sealed partial class SimulationWorld
{
    private DiseaseConfig DiseaseCfg => options.Disease;

    private readonly List<EntityState> feverSources = new(), feverContacts = new(), feverCaught = new(); // scratch for one pass

    private bool IsSick(EntityState e, long now) => e.SickUntil != 0 && now >= e.SickFrom && now < e.SickUntil;

    private bool Susceptible(EntityState e, long now) =>
        DiseaseCfg.Enabled && e.LifeState == LifeStates.Alive && e.SickUntil == 0 && e.ImmuneUntil <= now;

    private Illness IllnessOf(EntityState e, long now) =>
        e.SickUntil != 0 ? now < e.SickFrom ? Illness.Incubating : Illness.Ill : e.ImmuneUntil > now ? Illness.Immune : Illness.None;

    // SplitMix64 finaliser over (seed, tick, who, salt): a stateless draw, so no RNG stream is saved and iteration order is free.
    private int FeverRoll(long now, long id, long salt)
    {
        unchecked
        {
            ulong x = options.Seed + 0x9E3779B97F4A7C15UL * (ulong)now + 0xC2B2AE3D27D4EB4FUL * (ulong)id + 0x165667B19E3779F9UL * (ulong)salt + 0x5236_0000UL;
            x = (x ^ (x >> 30)) * 0xBF58476D1CE4E5B9UL;
            x = (x ^ (x >> 27)) * 0x94D049BB133111EBUL;
            x ^= x >> 31;
            return (int)(x % 1000);
        }
    }

    private void Infect(EntityState e, long now, InfectionSource source, long from)
    {
        if (!Susceptible(e, now)) return;
        e.SickFrom = now + DiseaseCfg.IncubationTicks;
        e.SickUntil = e.SickFrom + DiseaseCfg.IllTicks;
        e.ImmuneUntil = 0;
        Emit(new WorldEvent(0, now, EventKinds.Infected, 0, from, e.Id.Value, e.X, e.Y, (int)source));
    }

    private void InfectWound(EntityState attacker, EntityState prey, long damage, long now)
    {
        // Meat eaters shrug off foul wounds and rot: there are too few of them to lose one to a scratch.
        if (DietOf(prey) == Diet.Carnivore) return;
        if (damage >= DiseaseCfg.WoundDamage && FeverRoll(now, prey.Id.Value, attacker.Id.Value) < DiseaseCfg.WoundPerMille)
            Infect(prey, now, InfectionSource.Wound, attacker.Id.Value);
    }

    private void TickDisease(long now)
    {
        if (!DiseaseCfg.Enabled) return;
        if (now % options.Calendar.TicksPerDay == 0) Outbreaks(now);
        if (now % DiseaseCfg.IntervalTicks != 0) return;

        feverSources.Clear();
        feverCaught.Clear();
        // Deaths mark the entity Dead in place (removed at the start of the next tick), so indexing stays valid.
        for (int i = 0; i < entities.Count; i++)
        {
            var e = entities[i];
            if (e.LifeState != LifeStates.Alive || e.SickUntil == 0) continue;
            if (now >= e.SickUntil) { Recover(e, now); continue; }
            if (now < e.SickFrom) continue;
            if (now - e.SickFrom < DiseaseCfg.IntervalTicks) // the first pass of the fever
            {
                perceptionVersion++;
                Emit(new WorldEvent(0, now, EventKinds.FellIll, 0, 0, e.Id.Value, e.X, e.Y));
            }
            Sicken(e, now);
            if (e.LifeState == LifeStates.Alive) feverSources.Add(e);
        }

        // Only those ill at the start of the pass pass it on; the newly infected are applied afterwards.
        foreach (var source in feverSources) Spread(source, now);
        foreach (var caught in feverCaught) Infect(caught, now, InfectionSource.Contact, 0);

        if (DiseaseCfg.CarcassPerMille == 0 || carcasses.Count == 0) return;
        for (int i = 0; i < entities.Count; i++)
        {
            var e = entities[i];
            if (Susceptible(e, now) && DietOf(e) != Diet.Carnivore && NearRot(e, now)
                && FeverRoll(now, e.Id.Value, -1) < DiseaseCfg.CarcassPerMille)
                Infect(e, now, InfectionSource.Carcass, 0);
        }
    }

    // Never below one interval past onset, so every fever is seen by at least one pass.
    private void ShortenFever(EntityState e, long now) => e.SickUntil = Math.Min(e.SickUntil,
        Math.Max(Math.Max(now, e.SickFrom + DiseaseCfg.IntervalTicks), e.SickUntil - DiseaseCfg.HealShortenTicks));

    private void Recover(EntityState e, long now)
    {
        e.SickFrom = e.SickUntil = 0;
        e.ImmuneUntil = now + DiseaseCfg.ImmunityTicks;
        perceptionVersion++;
        Emit(new WorldEvent(0, now, EventKinds.Recovered, 0, 0, e.Id.Value, e.X, e.Y));
    }

    private void Sicken(EntityState e, long now)
    {
        var v = e.Vitals.At(now, options.Vitals);
        bool weak = v.Hunger >= DiseaseCfg.WeakNeed || v.Thirst >= DiseaseCfg.WeakNeed || StageOf(e, now) == LifeStage.Elder;
        long damage = DiseaseCfg.FeverDamage;
        if (v.Hunger < DiseaseCfg.WeakNeed) damage = damage * DiseaseCfg.FedDamagePercent / 100;
        long health = Math.Max(0, v.Health - damage);
        if (!weak) health = Math.Max(health, Math.Min(v.Health, DiseaseCfg.FloorHealth));
        if (health == v.Health) return;
        if (health == 0)
        {
            Die(e, now, DeathCause.Disease, 0);
            return;
        }
        e.Vitals = new VitalsAnchor(now, v.Hunger, v.Thirst, health);
        ScheduleDeath(e);
        perceptionVersion++;
    }

    // People pass it to people, an animal to its own species. The grid visits ids in a fixed order, so the cap is stable.
    private void Spread(EntityState source, long now)
    {
        if (DiseaseCfg.SpreadPerMille == 0 || DiseaseCfg.MaxContacts == 0) return;
        bool people = IsSapient(SpeciesOf(source));
        int radius = DiseaseCfg.SpreadRadius, contacts = 0, visits = 0, budget = DiseaseCfg.MaxContacts * 8; // bounded in any crowd
        grid.Query(source.X, source.Y, radius, id =>
        {
            bool more = ++visits < budget;
            var other = entities[FindLive(id)];
            if (other == source || !Susceptible(other, now)
                || Math.Max(Math.Abs(other.X - source.X), Math.Abs(other.Y - source.Y)) > radius
                || (people ? !IsSapient(SpeciesOf(other)) : other.Species != source.Species)) return more;
            if (FeverRoll(now, other.Id.Value, source.Id.Value) < DiseaseCfg.SpreadPerMille) feverCaught.Add(other);
            return ++contacts < DiseaseCfg.MaxContacts && more;
        });
    }

    /// <summary>A carcass past half its decay time, on this tile or one beside it.</summary>
    private bool NearRot(EntityState e, long now)
    {
        for (int dy = -1; dy <= 1; dy++)
            for (int dx = -1; dx <= 1; dx++)
            {
                int x = e.X + dx, y = e.Y + dy;
                if (InBounds(x, y) && carcasses.TryGetValue(Cell(x, y), out var c)
                    && c.DecayTick - now <= options.Ecology.CarcassDecayTicks / 2) return true;
            }
        return false;
    }

    private void Outbreaks(long now)
    {
        if (DiseaseCfg.OutbreakPerMille == 0) return;
        foreach (var s in settlements)
        {
            if (s.Members == 0 || s.Members < DiseaseCfg.OutbreakMinMembers || FeverRoll(now, s.Id, -2) >= DiseaseCfg.OutbreakPerMille) continue;
            feverContacts.Clear();
            foreach (var e in entities)
                if (e.SettlementId == s.Id && Susceptible(e, now) && IsSapient(SpeciesOf(e))) feverContacts.Add(e);
            if (feverContacts.Count > 0)
                Infect(feverContacts[FeverRoll(now, s.Id, -3) % feverContacts.Count], now, InfectionSource.Outbreak, 0);
        }
    }

    private string? IllnessStateError(EntityState e)
    {
        if (!DiseaseCfg.Enabled)
            return e.SickFrom == 0 && e.SickUntil == 0 && e.ImmuneUntil == 0 ? null : "Illness without disease.";
        if (e.ImmuneUntil < 0 || e.ImmuneUntil > tick + DiseaseCfg.ImmunityTicks) return "Immunity out of range.";
        if (e.SickUntil == 0) return e.SickFrom == 0 ? null : "Fever onset without an end.";
        return e.ImmuneUntil == 0 && e.SickFrom > 0 && e.SickFrom <= tick + DiseaseCfg.IncubationTicks
               && e.SickUntil >= e.SickFrom && e.SickUntil - e.SickFrom <= DiseaseCfg.IllTicks
               && e.SickUntil > tick - DiseaseCfg.IntervalTicks ? null : "Fever times invalid.";
    }

    internal void InfectForTest(long id) => Infect(entities[FindLive(id)], tick, InfectionSource.Outbreak, 0);
    internal Illness IllnessForTest(long id) => IllnessOf(entities[FindLive(id)], tick);
}
