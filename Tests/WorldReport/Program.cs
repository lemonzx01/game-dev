using System.Diagnostics;
using System.Globalization;
using FantasyWorld.Simulation;

CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
try
{
    var settings = Settings.Parse(args);
    var world = Opening.Create(settings);
    if (settings.Hashes is int every)
    {
        // COL reload sweep: the state hash at the end of each day, no report. With every > 0 the world is saved and loaded
        // whenever the tick is a multiple of it; a run that reloads must print the same lines as one that does not.
        int ticksPerDay = CalendarConfig.Default.TicksPerDay;
        for (long t = 1; t <= (long)settings.Days * ticksPerDay; t++)
        {
            world.Step();
            if (every > 0 && world.LastCompletedTick % every == 0)
            {
                using var stream = new MemoryStream();
                world.Save(stream);
                stream.Position = 0;
                world = SimulationWorld.Load(stream);
            }
            if (t % ticksPerDay == 0)
                Console.WriteLine($"HASH {t / ticksPerDay} {world.StateHash()} towns={world.ReadSettlements().Count} colonies={world.ReadSettlements().Count(s => s.ParentId > 0)}");
        }
        return 0;
    }
    var report = new Report(settings);
    long cursor = 0;
    var trace = settings.TraceWolves ? new WolfTrace() : null; // RP: daily wolf hunting diagnostics
    var census = new WolfCensus(); // RG: wild/tamed wolves, who kills them, guards' shots
    var wild = new WildWolves(); // PP: wolves not tamed to a town
    for (int day = 1; day <= settings.Days; day++)
    {
        var row = new Day(day);
        trace?.BeginDay();
        var elapsed = new long[CalendarConfig.Default.TicksPerDay];
        for (int t = 0; t < elapsed.Length; t++)
        {
            long start = Stopwatch.GetTimestamp();
            world.Step();
            elapsed[t] = Stopwatch.GetTimestamp() - start;
            EventPage page;
            do
            {
                page = world.ReadEvents(cursor, 256);
                if (page.Status != PageStatus.Ok)
                    throw new InvalidOperationException($"Event cursor {cursor}: {page.Status} at day {day}, tick {t + 1}.");
                foreach (var e in page.Records)
                {
                    row.Record(e, id => world.ReadEntityDetails(new WorldId(1), new EntityId(id))?.SpeciesKey ?? 0);
                    trace?.Record(e, id => world.ReadEntityDetails(new WorldId(1), new EntityId(id))?.SpeciesKey ?? 0);
                    census.Record(e, world);
                    wild.Record(e, id => world.ReadEntityDetails(new WorldId(1), new EntityId(id))?.SpeciesKey ?? 0);
                }
                cursor = page.NextCursor;
            } while (cursor < page.LatestSequence);
            if (day == 1 && t == 0) report.Opening = Day.Population(world.ReadSnapshot());
        }
        row.Alive = Day.Population(world.ReadSnapshot());
        census.EndDay(day, world, row.Alive);
        wild.EndDay(world.ReadSnapshot());
        trace?.EndDay(day, world);
        row.Towns = world.ReadSettlements().ToArray();
        Array.Sort(elapsed);
        row.Mean = elapsed.Average() * 1000 / Stopwatch.Frequency;
        row.P99 = elapsed[(int)Math.Ceiling(elapsed.Length * .99) - 1] * 1000.0 / Stopwatch.Frequency;
        report.Days.Add(row);
    }
    report.Write();
    Console.WriteLine(Path.GetFullPath(settings.Output));
    // RB: one machine-readable summary line per run (for multi-seed balance checks).
    var last = report.Days[^1];
    var speciesDeaths = report.Days.SelectMany(d => d.SpeciesDeaths).GroupBy(kv => kv.Key).ToDictionary(g => g.Key, g => g.Sum(kv => kv.Value));
    var speciesBirths = report.Days.SelectMany(d => d.SpeciesBirths).GroupBy(kv => kv.Key).ToDictionary(g => g.Key, g => g.Sum(kv => kv.Value));
    long deaths = speciesDeaths.Values.Sum(), starved = speciesDeaths.Where(kv => kv.Key.Cause == DeathCause.Starvation).Sum(kv => kv.Value);
    int alive = last.Alive.Values.Sum();
    var (wildFemales, wildMales) = wild.Adults(world);
    Console.WriteLine("SUMMARY " + System.Text.Json.JsonSerializer.Serialize(new
    {
        seed = settings.Seed, days = settings.Days, body = settings.Body, alive,
        starved, deathCount = deaths, recovered = report.Days.Sum(d => d.Recovered),
        infections = report.Days.SelectMany(d => d.Infections).GroupBy(kv => kv.Key).ToDictionary(g => g.Key.ToString(), g => g.Sum(kv => kv.Value)),
        species = last.Alive.ToDictionary(kv => SpeciesCatalog.Default.TryGetValue(kv.Key, out var d) ? d.Name : kv.Key.ToString(), kv => kv.Value),
        births = speciesBirths.ToDictionary(kv => SpeciesCatalog.Default.TryGetValue(kv.Key, out var d) ? d.Name : kv.Key.ToString(), kv => kv.Value),
        deaths = speciesDeaths.ToDictionary(kv => (SpeciesCatalog.Default.TryGetValue(kv.Key.Species, out var d) ? d.Name : kv.Key.Species.ToString()) + ":" + kv.Key.Cause, kv => kv.Value),
        starvationPct = deaths == 0 ? 0 : 100.0 * starved / deaths,
        maxSharePct = alive == 0 ? 0 : 100.0 * last.Alive.Values.Max() / alive,
        trades = report.Days.Sum(d => d.Events.GetValueOrDefault(EventKinds.TradeSold)),
        defendStarts = report.Days.Sum(d => d.Actions.GetValueOrDefault(ActionKind.Defend)), defendNoPath = report.Days.Sum(d => d.Events.GetValueOrDefault(EventKinds.PathFailed)),
        childFed = report.Days.Sum(d => d.Events.GetValueOrDefault(EventKinds.ChildFed)),
        harvests = report.Days.Sum(d => d.Events.GetValueOrDefault(EventKinds.Harvested)),
        food = last.Towns.ToDictionary(t => t.Name, t => t.Food),
        towns = last.Towns.ToDictionary(t => t.Name, t => new { pop = t.Population, houses = t.Houses, homeless = t.Homeless, wood = t.Wood }),
        wolves = new { peak = census.WolfPeak, wildPeak = census.WildPeak, lastDay = census.LastWolfDay, lastWildDay = census.LastWildDay,
            killedInGrounds = census.WolfKillsInGrounds, killers = census.WolfKillers },
        dragonKillers = census.DragonKillers, shots = census.Shots, gone = census.GoneOnDay,
        byDay = census.ByDay, // day, deer, sheep, rabbits, wolves, wild wolves, people, dragons
        wildWolves = wild.Count, wildWolfPeak = wild.Peak, wildAdultFemales = wildFemales, wildAdultMales = wildMales, wolvesTamed = wild.TamedFromWild,
        // COL: daughter towns. A colony's day is the first daily census it appears in.
        colonies = report.Days.Select(d => d.Towns.Where(t => t.ParentId > 0).Select(t => (t.Id, d.Number))).SelectMany(x => x)
            .GroupBy(x => x.Id).Select(g => g.First()).Select(x => last.Towns.First(t => t.Id == x.Id) is var t
                ? new { name = t.Name, parent = t.ParentId, day = x.Number, pop = t.Population, lived = !t.Abandoned } : null).ToArray(),
        migratedR5 = report.Days.Sum(d => d.MigratedR5), colonists = report.Days.Sum(d => d.Colonists), // R5 moves; colony moves
        townsLived = last.Towns.Count(t => !t.Abandoned), ruins = last.Towns.Count(t => t.Abandoned),
        openingTownsLived = last.Towns.Count(t => t.ParentId == 0 && !t.Abandoned),
        people = last.Towns.Sum(t => t.Population),
    }));
}
catch (Exception ex) when (ex is ArgumentException or IOException or InvalidOperationException or UnauthorizedAccessException)
{
    Console.Error.WriteLine(ex.Message);
    return 1;
}
return 0;

internal sealed record Settings(int Days, ulong Seed, int Size, int Animals, int Settlers, bool Body, string Output, string? Species = null, bool TraceWolves = false, bool NoDisease = false,
    bool NoColonies = false, int? Hashes = null)
{
    public static Settings Parse(string[] args)
    {
        int days = 30, size = 128, animals = 120, settlers = 10;
        ulong seed = 1;
        bool body = true, traceWolves = false, noDisease = false, noColonies = false;
        int? hashes = null;
        string? output = null, species = null;
        for (int i = 0; i < args.Length; i++)
        {
            string key = args[i];
            if (key == "--no-body") { body = false; continue; }
            if (key == "--no-disease") { noDisease = true; continue; }
            if (key == "--no-colonies") { noColonies = true; continue; } // COL: the realism preset with colonies off
            if (key == "--trace-wolves") { traceWolves = true; continue; }
            if (++i == args.Length) throw new ArgumentException($"Missing value for {key}.");
            string value = args[i];
            int Number(int min, int max) => int.TryParse(value, out var n) && n >= min && n <= max
                ? n : throw new ArgumentException($"{key} must be between {min} and {max}.");
            switch (key)
            {
                case "--days": days = Number(1, int.MaxValue - 1); break;
                case "--size": size = Number(2, 4096); break;
                case "--animals": animals = Number(0, 1024); break;
                case "--settlers": settlers = Number(0, 511); break;
                case "--seed" when ulong.TryParse(value, out seed): break;
                case "--out": output = value; break;
                case "--species": species = value; break; // RB: try a species table (JSON) without rebuilding
                case "--hashes": hashes = Number(0, int.MaxValue); break; // COL: daily state hashes, reloading every N ticks (0: never)
                default: throw new ArgumentException($"Unknown option or invalid value: {key} {value}");
            }
        }
        if (animals > 0 && animals + (settlers > 0 ? 2 + 2 * settlers : 0) > 1024)
            throw new ArgumentException("Opening commands exceed the game queue (1024).");
        output ??= $"docs/reports/world-{seed}-{days}d.md";
        if (!string.Equals(Path.GetExtension(output), ".md", StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("--out must name a Markdown (.md) file.");
        return new(days, seed, size, animals, settlers, body, output, species, traceWolves, noDisease, noColonies, hashes);
    }
}

internal sealed class Day(int number)
{
    public int Number => number;
    public Dictionary<int, int> Alive = [];
    public SettlementView[] Towns = [];
    public Dictionary<ActionKind, long> Actions = [];
    public Dictionary<DeathCause, long> Deaths = [];
    public Dictionary<int, long> Events = [];
    public Dictionary<(int Species, DeathCause Cause), long> SpeciesDeaths = [];
    public Dictionary<int, long> SpeciesBirths = [];
    public Dictionary<InfectionSource, long> Infections = [];
    public long Recovered;
    public long Births, Dropped, Rejected;
    public long SoldFood, SoldWood; // MKT: units sold between towns, by good
    public long Colonists; // COL: people moved by colony foundings (each also emits Migrated)
    public long MigratedR5 => Math.Max(0, Events.GetValueOrDefault(EventKinds.Migrated) - Colonists); // R5 moves only (exact while no event is dropped)
    public double Mean, P99;

    public static Dictionary<int, int> Population(WorldSnapshot snapshot) => snapshot.Chunks.SelectMany(chunk => chunk)
        .Where(e => e.LifeState == LifeStates.Alive).GroupBy(e => e.VisualKey).ToDictionary(g => g.Key, g => g.Count());

    public void Record(WorldEvent e, Func<long, int> speciesOf)
    {
        switch (e.Kind)
        {
            case EventKinds.EntityBorn: Births++; Add(SpeciesBirths, speciesOf(e.Target)); break;
            case EventKinds.EntityDied: Add(Deaths, (DeathCause)e.Reason); Add(SpeciesDeaths, (speciesOf(e.Target), (DeathCause)e.Reason)); break;
            case EventKinds.ActionStarted: Add(Actions, (ActionKind)e.Reason); break;
            case EventKinds.EventsDropped: Dropped += e.Amount; break;
            case EventKinds.CommandRejected: Rejected++; break; case EventKinds.PathFailed: if (e.Reason == (int)ActionKind.Defend) Add(Events, e.Kind); break;
            case EventKinds.Infected: Add(Infections, (InfectionSource)e.Reason); break;
            case EventKinds.Recovered: Recovered++; break;
            case EventKinds.TradeSold:
                Add(Events, e.Kind);
                if (e.Reason == (int)ResourceKind.Wood) SoldWood += e.Amount; else SoldFood += e.Amount;
                break;
            case EventKinds.AnimalTamed: case EventKinds.SpellCast:
            case EventKinds.GuardAlert: case EventKinds.WokeUp: case EventKinds.ChildFed: case EventKinds.Harvested: Add(Events, e.Kind); break;
            case EventKinds.ColonyFounded: Add(Events, e.Kind); Colonists += e.Reason; break; // COL: Reason = people moving
            case EventKinds.Migrated: case EventKinds.SettlementAbandoned: Add(Events, e.Kind); break; // COL
        }
    }

    private static void Add<T>(Dictionary<T, long> counts, T key) where T : notnull =>
        counts[key] = counts.GetValueOrDefault(key) + 1;
}

/// <summary>
/// PP: wolves not tamed to a town, counted at the end of each day. A wolf is tamed once a townsperson tames it (AnimalTamed,
/// Amount = species) or when it is born to a tamed mother (raised tame); tame status never ends, so the events are exact.
/// </summary>
internal sealed class WildWolves
{
    private readonly HashSet<long> tamed = [];
    private List<EntityId> alive = [];
    public int Count => alive.Count;
    public int Peak { get; private set; }
    public int TamedFromWild { get; private set; }

    public void Record(WorldEvent e, Func<long, int> speciesOf)
    {
        if (e.Kind == EventKinds.AnimalTamed && e.Amount == SpeciesCatalog.Wolf && tamed.Add(e.Target)) TamedFromWild++;
        else if (e.Kind == EventKinds.EntityBorn && tamed.Contains(e.Actor) && speciesOf(e.Target) == SpeciesCatalog.Wolf) tamed.Add(e.Target);
    }

    public void EndDay(WorldSnapshot snapshot)
    {
        alive = snapshot.Chunks.SelectMany(c => c)
            .Where(r => r.VisualKey == SpeciesCatalog.Wolf && r.LifeState == LifeStates.Alive && !tamed.Contains(r.Id.Value))
            .Select(r => r.Id).ToList();
        Peak = Math.Max(Peak, alive.Count);
    }

    /// <summary>Wild wolves of breeding age (stage Adult; juveniles and elders do not breed) by sex.</summary>
    public (int Females, int Males) Adults(SimulationWorld world)
    {
        int females = 0, males = 0;
        foreach (var id in alive)
            if (world.ReadEntityDetails(new WorldId(1), id) is { Stage: LifeStage.Adult } d)
            {
                if (d.Sex == Sex.Female) females++;
                else if (d.Sex == Sex.Male) males++;
            }
        return (females, males);
    }
}

/// <summary>RP: per-day wolf hunting diagnostics (printed as WOLF lines).</summary>
internal sealed class WolfTrace
{
    private long hunts, kills, meals, mealUnits, huntsVsPeople;
    private readonly Dictionary<DeathCause, long> deaths = [];
    private readonly Dictionary<int, long> preyKilled = [];
    private readonly Dictionary<int, long> killers = [];
    public static readonly List<(int X, int Y)> KillSites = [];
    private readonly Dictionary<long, ActionKind> lastAction = [];
    public static readonly Dictionary<ActionKind, int> LastBeforeDeath = [];

    public void BeginDay() { hunts = kills = meals = mealUnits = huntsVsPeople = 0; deaths.Clear(); preyKilled.Clear(); killers.Clear(); }

    public void Record(WorldEvent e, Func<long, int> speciesOf)
    {
        switch (e.Kind)
        {
            case EventKinds.ActionStarted when speciesOf(e.Actor) == SpeciesCatalog.Wolf:
                lastAction[e.Actor] = (ActionKind)e.Reason;
                if (e.Reason == (int)ActionKind.Hunt) hunts++;
                break;
            case EventKinds.EntityAte when speciesOf(e.Actor) == SpeciesCatalog.Wolf: meals++; mealUnits += e.Amount; break;
            case EventKinds.EntityDied when e.Actor != 0 && speciesOf(e.Actor) == SpeciesCatalog.Wolf:
                kills++; int sp = speciesOf(e.Target); preyKilled[sp] = preyKilled.GetValueOrDefault(sp) + 1; break;
        }
        if (e.Kind == EventKinds.EntityDied && speciesOf(e.Target) == SpeciesCatalog.Wolf)
        {
            deaths[(DeathCause)e.Reason] = deaths.GetValueOrDefault((DeathCause)e.Reason) + 1;
            if (e.Reason == (int)DeathCause.Combat) killers[speciesOf(e.Actor)] = killers.GetValueOrDefault(speciesOf(e.Actor)) + 1;
            if (e.Reason == (int)DeathCause.Combat) WolfTrace.KillSites.Add((e.X, e.Y));
            if (e.Reason == (int)DeathCause.Combat) { var k = lastAction.GetValueOrDefault(e.Target); LastBeforeDeath[k] = LastBeforeDeath.GetValueOrDefault(k) + 1; }
        }
    }

    public void EndDay(int day, SimulationWorld world)
    {
        var wolves = world.ReadSnapshot().Chunks.SelectMany(c => c).Where(r => r.VisualKey == SpeciesCatalog.Wolf && r.LifeState == LifeStates.Alive).ToList();
        var hunger = wolves.Select(r => world.ReadEntityDetails(new WorldId(1), r.Id)!.Hunger).ToList();
        int asleep = wolves.Count(r => r.Action == (int)ActionKind.Sleep);
        Console.WriteLine($"WOLF day={day} alive={wolves.Count} hungerAvg={(hunger.Count == 0 ? 0 : hunger.Average() / 1000):F0}k hungry={hunger.Count(h => h >= 300_000)} " +
                          $"hunts={hunts} kills={kills} prey=[{string.Join(",", preyKilled.Select(kv => $"{kv.Key}:{kv.Value}"))}] meals={meals} units={mealUnits} " +
                          $"asleepAtMidnight={asleep} deaths=[{string.Join(",", deaths.Select(kv => $"{kv.Key}:{kv.Value}"))}] killers=[{string.Join(",", killers.Select(kv => $"{kv.Key}:{kv.Value}"))}] towns=[{string.Join(";", world.ReadSettlements().Select(t => $"{t.X},{t.Y}"))}] combatSites=[{string.Join(";", KillSites.TakeLast(3).Select(k => $"{k.X},{k.Y}"))}] lastAct=[{string.Join(",", LastBeforeDeath.Select(kv => $"{kv.Key}:{kv.Value}"))}]");
    }
}
