using FantasyWorld.Simulation;

/// <summary>
/// RG: wolf census for before/after comparisons. Wild and tamed wolves (a wolf is tamed from its AnimalTamed event or when
/// born to a tamed mother; tame status never ends), who kills wolves and dragons (guards and other townsfolk by weapon,
/// dragons, wolves), guards' shots, and the first daily census at which each species is gone. Reads events and snapshots
/// only, so the same harness runs on code without ranged weapons.
/// </summary>
internal sealed class WolfCensus
{
    /// <summary>EventKinds.Shot (RG). A number here so this harness also builds against code from before RG.</summary>
    public const int ShotKind = 226;

    private static readonly WorldId World = new(1);
    private readonly HashSet<long> tamed = [];
    private readonly HashSet<int> seen = [];
    private (long Tick, long Actor, long Target, int Reason) lastShot = (-1, 0, 0, 0), lastSpell = (-1, 0, 0, 0);

    public readonly SortedDictionary<string, long> WolfKillers = new(StringComparer.Ordinal);
    public readonly SortedDictionary<string, long> DragonKillers = new(StringComparer.Ordinal);
    public readonly SortedDictionary<string, long> Shots = new(StringComparer.Ordinal);
    public long WolfKillsInGrounds;
    public int WolfPeak, WildPeak, LastWolfDay, LastWildDay;
    public readonly SortedDictionary<string, int> GoneOnDay = new(StringComparer.Ordinal);

    /// <summary>Every 30 days: day, deer, sheep, rabbits, wolves, wild wolves, people, dragons.</summary>
    public readonly List<int[]> ByDay = [];

    public void Record(WorldEvent e, SimulationWorld world)
    {
        switch (e.Kind)
        {
            case ShotKind:
                lastShot = (e.Tick, e.Actor, e.Target, e.Reason);
                string weapon = WeaponName(e.Reason);
                Shots[weapon] = Shots.GetValueOrDefault(weapon) + 1;
                break;
            case EventKinds.SpellCast when e.Reason == (int)Spell.Firebolt:
                lastSpell = (e.Tick, e.Actor, e.Target, e.Reason);
                break;
            case EventKinds.AnimalTamed:
                tamed.Add(e.Target);
                break;
            case EventKinds.EntityBorn when tamed.Contains(e.Actor):
                tamed.Add(e.Target); // raised tame by a tamed mother
                break;
            case EventKinds.EntityDied when e.Actor != 0 && e.Reason is (int)DeathCause.Combat or (int)DeathCause.Predation:
                int victim = Details(world, e.Target)?.SpeciesKey ?? 0;
                if (victim is not (SpeciesCatalog.Wolf or SpeciesCatalog.Dragon)) break;
                string killer = Killer(e, world);
                var table = victim == SpeciesCatalog.Wolf ? WolfKillers : DragonKillers;
                table[killer] = table.GetValueOrDefault(killer) + 1;
                if (victim == SpeciesCatalog.Wolf && world.ReadSettlements().Any(t => !t.Abandoned
                        && Math.Max(Math.Abs(t.X - e.X), Math.Abs(t.Y - e.Y)) <= t.Radius))
                    WolfKillsInGrounds++;
                break;
        }
    }

    public void EndDay(int day, SimulationWorld world, Dictionary<int, int> alive)
    {
        int wolves = alive.GetValueOrDefault(SpeciesCatalog.Wolf);
        int wild = world.ReadSnapshot().Chunks.SelectMany(c => c)
            .Count(r => r.VisualKey == SpeciesCatalog.Wolf && r.LifeState == LifeStates.Alive && !tamed.Contains(r.Id.Value));
        WolfPeak = Math.Max(WolfPeak, wolves);
        WildPeak = Math.Max(WildPeak, wild);
        if (wolves > 0) LastWolfDay = day;
        if (wild > 0) LastWildDay = day;
        foreach (var (key, d) in SpeciesCatalog.Default)
        {
            int n = alive.GetValueOrDefault(key);
            if (n > 0) seen.Add(key);
            else if (seen.Contains(key)) GoneOnDay.TryAdd(d.Name, day);
        }
        if (day % 30 == 0)
            ByDay.Add([day, alive.GetValueOrDefault(SpeciesCatalog.Deer), alive.GetValueOrDefault(SpeciesCatalog.Sheep),
                alive.GetValueOrDefault(SpeciesCatalog.Rabbit), wolves, wild,
                alive.GetValueOrDefault(SpeciesCatalog.Human) + alive.GetValueOrDefault(SpeciesCatalog.Demon),
                alive.GetValueOrDefault(SpeciesCatalog.Dragon)]);
    }

    private static EntityDetails? Details(SimulationWorld world, long id) => world.ReadEntityDetails(World, new EntityId(id));

    // Who struck the killing blow, and with what: guards and other townsfolk by weapon, or the killer's species.
    private string Killer(WorldEvent e, SimulationWorld world)
    {
        var k = Details(world, e.Actor);
        int species = k?.SpeciesKey ?? 0;
        if (species is not (SpeciesCatalog.Human or SpeciesCatalog.Demon))
            return SpeciesCatalog.Default.TryGetValue(species, out var d) ? d.Name.ToLowerInvariant() : "unknown";
        string with = lastShot == (e.Tick, e.Actor, e.Target, lastShot.Reason) ? WeaponName(lastShot.Reason)
            : lastSpell == (e.Tick, e.Actor, e.Target, lastSpell.Reason) ? "firebolt" : "melee";
        return (k!.Job == Job.Guard ? "guard:" : "townsfolk:") + with;
    }

    private static string WeaponName(int reason) => reason switch { 2 => "bow", 3 => "crossbow", _ => "shot" + reason };
}
