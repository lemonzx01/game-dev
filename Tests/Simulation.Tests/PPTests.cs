using FantasyWorld.Simulation;
using System.Collections.Immutable;
using static FantasyWorld.Simulation.SpeciesCatalog;

/// <summary>
/// PP option A: with BodyConfig.ArrivalSpecies set, a wild breeding pair arrives at the map edge at the first tick of a year when
/// no wild adult pair of that species is left. Worlds here use a short calendar (100-tick days, 2-day seasons), so a year is
/// 800 ticks and the checks fall on ticks 800, 1600, ...; animals feel no hunger or thirst and never sleep.
/// </summary>
internal static class PPTests
{
    private const long God = 7;
    private const int Year = 800;
    private static readonly WorldId W = new(1);

    public static (string, Action)[] Cases =>
    [
        ("PP a wolf pair arrives at the map edge when a year starts with none", PairArrives),
        ("PP no arrival while a wild adult pair lives", NoArrivalWithPair),
        ("PP a lone wolf, an elder, juvenile or tamed pair is no wild breeding pair", NotAPair),
        ("PP arrivals land on grass or forest of the main land, away from towns and other wolves", WhereTheyLand),
        ("PP a snow rim gets no arrival; a grass or forest gap in it gets the pair", GrassOrForestOnly),
        ("PP the seed and the year pick the tile; a pair that dies is replaced the next year", SeedAndYear),
        ("PP nothing arrives without a fit edge tile or room under the entity cap", NoRoom),
        ("PP off: no arrival without the option or with bodies off", Off),
        ("PP the arrived pair breeds in its first spring", ArrivedPairBreeds),
        ("PP save and load across an arrival continue identically", SaveAcrossArrival),
        ("PP preset and validation", PresetAndValidation),
    ];

    private static void Check(bool ok, string message)
    {
        if (!ok) throw new Exception(message);
    }

    private static List<string> Open(int w, int h) => Enumerable.Range(0, h).Select(_ => new string('.', w)).ToList();

    private static SimulationWorld World(IReadOnlyList<string>? rows = null, int arrival = Wolf, bool body = true, ulong seed = 11,
        int maxEntities = 100_000, int jitter = 10, ImmutableSortedDictionary<int, SpeciesDef>? species = null)
    {
        rows ??= Open(40, 20);
        return new SimulationWorld(new SimulationOptions
        {
            WorldId = W, Seed = seed, MapWidth = rows[0].Length, MapHeight = rows.Count, Map = MapOverride.FromRows(rows),
            Species = species ?? Default,
            Vitals = new VitalsConfig(0, 0, 0, 0, 0, 250_000, 100_000, 4), // no hunger or thirst: needs are not under test
            Mind = MindConfig.Default with { FatiguePerTick = 0 },
            Calendar = new CalendarConfig(100, 2),
            Body = (body ? BodyConfig.Realistic : BodyConfig.Default) with
            {
                DiurnalStart = 999, DiurnalEnd = 0, NocturnalStart = 999, NocturnalEnd = 0, // awake: sleep is not under test
                ArrivalSpecies = arrival,
            },
            Ecology = EcologyConfig.Default with { MaxEntities = maxEntities, LifespanJitterPercent = jitter },
            Grants = ImmutableSortedDictionary<long, AuthorityGrant>.Empty.Add(God, AuthorityGrant.God),
        });
    }

    private static long Cursor(SimulationWorld world) => world.ReadEvents(0, 1).LatestSequence;

    // Steps until the world's tick is `to`, returning every event emitted on the way.
    private static List<WorldEvent> RunTo(SimulationWorld world, long to, ref long cursor)
    {
        var all = new List<WorldEvent>();
        for (long t = world.ReadSnapshot().Tick; t < to; t++)
        {
            world.Step();
            while (true)
            {
                var page = world.ReadEvents(cursor, 256);
                Check(page.Status == PageStatus.Ok, "gap in test");
                all.AddRange(page.Records);
                if (page.NextCursor == cursor) break;
                cursor = page.NextCursor;
            }
        }
        return all;
    }

    // The spawned wolf's id, from the outcome of this very command (a town founded on the same tick has its own outcome).
    private static long Spawn(SimulationWorld world, int x, int y, Sex sex, ref long cursor)
    {
        var receipt = world.SubmitCommand(new SpawnEntityCommand(W, God, CommandModes.God, x, y, Wolf, sex));
        Check(receipt.CommandSequence is not null, $"spawn accepted: {receipt.Reason}");
        return RunTo(world, world.ReadSnapshot().Tick + 1, ref cursor)
            .Single(e => e.Kind == EventKinds.CommandApplied && e.CommandSequence == receipt.CommandSequence).Target;
    }

    private static EntityDetails Details(SimulationWorld world, long id) => world.ReadEntityDetails(W, new EntityId(id))!;

    private static List<WorldEvent> Arrivals(IEnumerable<WorldEvent> events) => events.Where(e => e.Kind == EventKinds.EntityArrived).ToList();

    private static int Apart(int x, int y, int ox, int oy) => Math.Max(Math.Abs(x - ox), Math.Abs(y - oy));

    private static void PairArrives()
    {
        var world = World();
        long cursor = Cursor(world);
        Check(Arrivals(RunTo(world, Year - 1, ref cursor)).Count == 0, "nothing arrives before the year turns");
        var arrived = Arrivals(RunTo(world, Year, ref cursor));
        Check(arrived.Count == 2 && arrived.All(e => e.Tick == Year && e.Amount == Wolf && e.Actor == 0), "two wolves arrive at the first tick of year 1");
        var (she, he) = (Details(world, arrived[0].Target), Details(world, arrived[1].Target));
        Check(she.Sex == Sex.Female && he.Sex == Sex.Male, "a female, then a male");
        Check(she.SpeciesKey == Wolf && he.SpeciesKey == Wolf && she.Stage == LifeStage.Adult && he.Stage == LifeStage.Adult, "two adult wolves");
        Check(she.MotherId == 0 && she.FatherId == 0 && he.MotherId == 0 && she.SettlementId == 0 && he.SettlementId == 0, "wild, with no parents");
        Check((she.X, she.Y) == (he.X, he.Y) && arrived.All(e => (e.X, e.Y) == (she.X, she.Y)), "together on the announced tile");
        Check(she.X is 0 or 39 || she.Y is 0 or 19, $"on the map edge ({she.X},{she.Y})");
        var kept = world.ReadHistory(0, 256).Records.Where(e => e.Kind == EventKinds.EntityArrived).Select(e => e.Target);
        Check(kept.SequenceEqual(arrived.Select(e => e.Target)), "kept in the durable history");
        Check(Arrivals(RunTo(world, 2 * Year + 10, ref cursor)).Count == 0, "no second pair while the first lives");
    }

    private static void NoArrivalWithPair()
    {
        var world = World();
        long cursor = Cursor(world);
        Spawn(world, 20, 10, Sex.Female, ref cursor);
        Spawn(world, 20, 10, Sex.Male, ref cursor);
        Check(Arrivals(RunTo(world, 2 * Year + 10, ref cursor)).Count == 0, "a wild adult pair lives: nobody arrives");
    }

    private static void NotAPair()
    {
        foreach (var sex in new[] { Sex.Female, Sex.Male })
        {
            var lone = World();
            long at = Cursor(lone);
            Spawn(lone, 20, 10, sex, ref at);
            Check(Arrivals(RunTo(lone, Year, ref at)).Count == 2, $"a lone {sex}: a pair arrives");
        }
        long cursor;

        // A short-lived wolf without lifespan jitter: adult at 100 ticks, elder from age 800, old age at 1000.
        var shortLived = Default.SetItem(Wolf, Default[Wolf] with { MaturityTicks = 100, LifespanTicks = 1000 });
        var old = World(species: shortLived, jitter: 0);
        cursor = Cursor(old);
        long f = Spawn(old, 20, 10, Sex.Female, ref cursor), m = Spawn(old, 20, 10, Sex.Male, ref cursor);
        var arrived = Arrivals(RunTo(old, Year, ref cursor));
        Check(Details(old, f).Stage == LifeStage.Elder && Details(old, m).Stage == LifeStage.Elder, "the first pair is elder when the year turns");
        Check(arrived.Count == 2, "an elder pair: a pair arrives");

        // A wolf that is born fast and grows up slowly: its parents die after the litter, leaving a juvenile female and male.
        var slowGrowing = Default.SetItem(Wolf, Default[Wolf] with { GestationTicks = 50, MaturityTicks = 5000 });
        var young = World(species: slowGrowing);
        cursor = Cursor(young);
        f = Spawn(young, 20, 10, Sex.Female, ref cursor);
        m = Spawn(young, 20, 10, Sex.Male, ref cursor);
        var pups = RunTo(young, 600, ref cursor).Where(e => e.Kind == EventKinds.EntityBorn).Select(e => e.Target).ToList();
        young.KillForTest(f);
        young.KillForTest(m);
        var sexes = pups.Select(p => Details(young, p).Sex).ToList();
        Check(pups.Count == 2 && sexes.Contains(Sex.Female) && sexes.Contains(Sex.Male), $"a juvenile female and male are left ({string.Join(",", sexes)})");
        arrived = Arrivals(RunTo(young, Year, ref cursor));
        Check(pups.All(p => Details(young, p).Stage == LifeStage.Juvenile), "the pups are still juvenile when the year turns");
        Check(arrived.Count == 2, "a juvenile pair: a pair arrives");

        var tamed = World(Open(80, 20));
        cursor = Cursor(tamed);
        tamed.SubmitCommand(new FoundSettlementCommand(W, God, CommandModes.God, 65, 10, Faction.Human, "Fold"));
        f = Spawn(tamed, 64, 10, Sex.Female, ref cursor);
        m = Spawn(tamed, 64, 10, Sex.Male, ref cursor);
        tamed.SetTamedForTest(f, 1);
        tamed.SetTamedForTest(m, 1);
        arrived = Arrivals(RunTo(tamed, Year, ref cursor));
        Check(arrived.Count == 2, "a tamed pair is not wild: a pair arrives");
        Check(Apart(arrived[0].X, arrived[0].Y, 65, 10) > 18, $"away from the town ({arrived[0].X},{arrived[0].Y})");
    }

    // 60 x 21: a water column at x = 10 cuts off a 10-wide patch on the left; snow on the bottom edge at x 11-15; a town at
    // (50, 10) rules out every edge tile with x >= 32; a lone wild female rules out the tiles within 8 of wherever she is.
    private static void WhereTheyLand()
    {
        var rows = Enumerable.Range(0, 21).Select(y =>
        {
            var row = (new string('.', 10) + "~" + new string('.', 49)).ToCharArray();
            if (y == 20) for (int x = 11; x <= 15; x++) row[x] = '*';
            if (y == 0) for (int x = 24; x <= 27; x++) row[x] = 'T';
            return new string(row);
        }).ToList();
        var tiles = new HashSet<(int, int)>();
        for (ulong seed = 1; seed <= 8; seed++)
        {
            var world = World(rows, seed: seed);
            long cursor = Cursor(world);
            world.SubmitCommand(new FoundSettlementCommand(W, God, CommandModes.God, 50, 10, Faction.Human, "Fold"));
            long lone = Spawn(world, 14, 2, Sex.Female, ref cursor);
            var arrived = Arrivals(RunTo(world, Year, ref cursor));
            Check(arrived.Count == 2, $"seed {seed}: a pair arrives");
            var (x, y) = (arrived[0].X, arrived[0].Y);
            var her = Details(world, lone);
            Check(y is 0 or 20 || x is 0 or 59, $"seed {seed}: on the edge ({x},{y})");
            Check(x >= 11, $"seed {seed}: on the main land, not the cut-off patch ({x},{y})");
            Check(rows[y][x] is '.' or 'T', $"seed {seed}: on grass or forest ({x},{y})");
            Check(Apart(x, y, 50, 10) > 18, $"seed {seed}: more than town radius + perception from the town ({x},{y})");
            Check(Apart(x, y, her.X, her.Y) > 8, $"seed {seed}: more than perception from the lone wolf at ({her.X},{her.Y})");
        }
    }

    // Snow is passable, so a snow rim belongs to the main land, but arrivals take grass or forest only.
    private static void GrassOrForestOnly()
    {
        static List<string> Rim(int gapX = -1, int gapY = -1, char gap = '.') => Enumerable.Range(0, 20).Select(y =>
        {
            var row = (y is 0 or 19 ? new string('*', 40) : "*" + new string('.', 38) + "*").ToCharArray();
            if (y == gapY) row[gapX] = gap;
            return new string(row);
        }).ToList();
        var world = World(Rim());
        long cursor = Cursor(world);
        Check(Arrivals(RunTo(world, Year + 5, ref cursor)).Count == 0, "a snow rim: nothing arrives");
        foreach (var (x, y, gap) in new[] { (20, 0, '.'), (0, 7, 'T') })
        {
            world = World(Rim(x, y, gap));
            cursor = Cursor(world);
            var arrived = Arrivals(RunTo(world, Year, ref cursor));
            Check(arrived.Count == 2 && arrived.All(e => (e.X, e.Y) == (x, y)), $"a gap of '{gap}' in the snow rim: the pair arrives on it");
        }
    }

    // An open map with no other wolves gives every seed and year the same candidate tiles, so only the hash tells them apart.
    private static void SeedAndYear()
    {
        var first = new HashSet<(int, int)>();
        bool moved = false;
        for (ulong seed = 1; seed <= 8; seed++)
        {
            var world = World(seed: seed);
            long cursor = Cursor(world);
            var pair = Arrivals(RunTo(world, Year, ref cursor));
            Check(pair.Count == 2, $"seed {seed}: a pair arrives in year 1");
            first.Add((pair[0].X, pair[0].Y));
            foreach (var e in pair) world.KillForTest(e.Target);
            var next = Arrivals(RunTo(world, 2 * Year, ref cursor));
            Check(next.Count == 2 && next.All(e => e.Tick == 2 * Year), $"seed {seed}: the pair died, so a new pair arrives when year 2 starts");
            Check(next.Select(e => e.Target).Intersect(pair.Select(e => e.Target)).Count() == 0, $"seed {seed}: new wolves");
            if ((next[0].X, next[0].Y) != (pair[0].X, pair[0].Y)) moved = true;
        }
        Check(first.Count >= 2, $"the seed picks the tile ({first.Count} tiles)");
        Check(moved, "the year picks the tile too");
    }

    private static void NoRoom()
    {
        var rim = Enumerable.Range(0, 20).Select(y => y is 0 or 19 ? new string('^', 40) : "^" + new string('.', 38) + "^").ToList();
        var world = World(rim);
        long cursor = Cursor(world);
        Check(Arrivals(RunTo(world, Year + 5, ref cursor)).Count == 0, "a mountain rim: nothing arrives");

        // Edge grass only on a 4-wide patch that water cuts off from the larger land, whose own rim is mountain.
        var patch = Enumerable.Range(0, 20).Select(y => "...." + "~" + (y is 0 or 19 ? new string('^', 35) : new string('.', 34) + "^")).ToList();
        world = World(patch);
        cursor = Cursor(world);
        Check(Arrivals(RunTo(world, Year + 5, ref cursor)).Count == 0, "edge grass only on a cut-off patch: nothing arrives");

        world = World(maxEntities: 1);
        cursor = Cursor(world);
        Check(Arrivals(RunTo(world, Year + 5, ref cursor)).Count == 0, "no room for two under the entity cap: nothing arrives");
        world = World(maxEntities: 2);
        cursor = Cursor(world);
        Check(Arrivals(RunTo(world, Year, ref cursor)).Count == 2, "room for exactly two: the pair arrives");

        // The cap counts the animals already there: beside one wolf, two more fit under a cap of 3 but not of 2.
        foreach (var (cap, expected) in new[] { (2, 0), (3, 2) })
        {
            world = World(maxEntities: cap);
            cursor = Cursor(world);
            Spawn(world, 20, 10, Sex.Female, ref cursor);
            Check(Arrivals(RunTo(world, Year + 5, ref cursor)).Count == expected, $"one wolf under a cap of {cap}: {expected} arrive");
        }
    }

    private static void Off()
    {
        var world = World(arrival: 0);
        long cursor = Cursor(world);
        Check(Arrivals(RunTo(world, 2 * Year + 5, ref cursor)).Count == 0, "no arrival species: nothing arrives");
        world = World(body: false);
        cursor = Cursor(world);
        Check(Arrivals(RunTo(world, 2 * Year + 5, ref cursor)).Count == 0, "bodies off: nothing arrives");
    }

    private static void ArrivedPairBreeds()
    {
        var world = World();
        long cursor = Cursor(world);
        var events = RunTo(world, Year + 200, ref cursor); // spring of year 1 is ticks 800-999
        var arrived = Arrivals(events);
        Check(arrived.Count == 2, "a pair arrived");
        Check(events.Any(e => e.Kind == EventKinds.Conceived && e.Actor == arrived[0].Target && e.Target == arrived[1].Target),
            "the arrived female conceives by the arrived male in that spring");
    }

    private static void SaveAcrossArrival()
    {
        foreach (long at in new long[] { Year - 10, Year + 5 })
        {
            var world = World();
            long cursor = Cursor(world);
            RunTo(world, at, ref cursor);
            using var ms = new MemoryStream();
            world.Save(ms);
            var copy = SimulationWorld.Load(new MemoryStream(ms.ToArray()));
            Check(copy.StateHash() == world.StateHash(), $"saved at {at}: load");
            long copyCursor = cursor;
            var a = Arrivals(RunTo(world, 2 * Year + 10, ref cursor));
            var b = Arrivals(RunTo(copy, 2 * Year + 10, ref copyCursor));
            Check(copy.StateHash() == world.StateHash(), $"saved at {at}: the copy carries on identically");
            Check(a.SequenceEqual(b) && a.Count == (at < Year ? 2 : 0), $"saved at {at}: the same arrivals ({a.Count}, {b.Count})");
        }
    }

    private static void PresetAndValidation()
    {
        Check(BodyConfig.Default.ArrivalSpecies == 0 && BodyConfig.Realistic.ArrivalSpecies == 0, "off by default");
        var preset = Realism.Apply(new SimulationOptions { WorldId = W, Seed = 1, Species = Default });
        Check(preset.Body.ArrivalSpecies == Wolf, "wolves in the realism preset");
        _ = new SimulationWorld(preset);
        // The preset reads the species table: without a breeding, wild wolf it turns arrivals off instead of failing to build.
        var tables = new[]
        {
            ImmutableSortedDictionary<int, SpeciesDef>.Empty, Default.SetItem(Wolf, Default[Wolf] with { LitterSize = 0 }),
            Default.SetItem(Wolf, Default[Wolf] with { Domestic = true, LeashRadius = 10 }),
        };
        foreach (var table in tables)
        {
            var o = Realism.Apply(new SimulationOptions { WorldId = W, Seed = 1, Species = table });
            Check(o.Body.ArrivalSpecies == 0, $"no breeding, wild wolf in a table of {table.Count}: arrivals off");
            _ = new SimulationWorld(o);
        }
        foreach (var (bad, why) in new[] { (-1, "ArrivalSpecies"), (99, "is not in the species catalog"), (Human, "is a people"),
            (Dragon, "does not breed"), (Sheep, "is domestic") })
        {
            string? error = null;
            try { new SimulationWorld(new SimulationOptions { WorldId = W, Seed = 1, Species = Default, Body = BodyConfig.Realistic with { ArrivalSpecies = bad } }); }
            catch (ArgumentException e) { error = e.Message; }
            Check(error is not null && error.Contains("ArrivalSpecies") && error.Contains(why), $"ArrivalSpecies {bad} rejected because it {why}: {error}");
        }
        foreach (int good in new[] { Wolf, Deer, Rabbit })
            _ = new SimulationWorld(new SimulationOptions { WorldId = W, Seed = 1, Species = Default, Body = BodyConfig.Realistic with { ArrivalSpecies = good } });
    }
}
