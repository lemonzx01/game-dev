using FantasyWorld.Simulation;
using System.Collections.Immutable;
using static FantasyWorld.Simulation.SpeciesCatalog;

/// <summary>K2: a brave adult stays with the feared animal it is courting, so wolves and dragons can be tamed.</summary>
internal static class K2Tests
{
    private const long God = 7;
    private static readonly WorldId W = new(1);

    public static (string, Action)[] Cases =>
    [
        ("K2 a brave person stays with a calm wild wolf and tames it", BraveTamesWolf),
        ("K2 a timid person neither courts a wolf nor stops fleeing it", TimidFlees),
        ("K2 a wolf that hurt someone is not courted by them", HurtFlees),
        ("K2 a dragon needs more courage than a wolf", Dragons),
        ("K2 another feeder's claim leaves the wolf a threat", Claimed),
        ("K2 switched off, the brave flee as before", SwitchedOff),
        ("K2 pups of a tamed wolf belong to its town", Pups),
        ("K2 a second beast close by is not overlooked", SecondBeast),
        ("K2 the badly hurt do not court", HurtBody),
        ("K2 a wolf behind a wall is given up, not stared at", Walled),
        ("K2 save mid-courting continues identically", SaveMidCourting),
    ];

    private static void Check(bool ok, string message)
    {
        if (!ok) throw new Exception(message);
    }

    private static SimulationWorld World(TamingConfig taming)
    {
        var rows = Enumerable.Range(0, 14).Select(y => y is 0 or 13 ? new string('^', 60) : "^" + new string('.', 58) + "^").ToList();
        return new SimulationWorld(new SimulationOptions
        {
            WorldId = W, Seed = 19, MapWidth = 60, MapHeight = 14, Map = MapOverride.FromRows(rows, []), Species = Default,
            Vitals = new VitalsConfig(0, 0, 0, 0, 0, 250_000, 100_000, 4),
            Mind = MindConfig.Default with { FatiguePerTick = 0 },
            Settlements = SettlementConfig.Default with { FarmPlots = 0 },
            Taming = taming,
            Grants = ImmutableSortedDictionary<long, AuthorityGrant>.Empty.Add(God, AuthorityGrant.God),
        });
    }

    private static List<WorldEvent> Run(SimulationWorld world, int ticks, ref long cursor)
    {
        var all = new List<WorldEvent>();
        for (int i = 0; i < ticks; i++)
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

    private static long Spawn(SimulationWorld world, int x, int y, int species, ref long cursor)
    {
        world.SubmitCommand(new SpawnEntityCommand(W, God, CommandModes.God, x, y, species));
        return Run(world, 1, ref cursor).First(e => e.Kind == EventKinds.CommandApplied).Target;
    }

    // A stocked town at (10,6); the subject is one non-guard member, moved far outside the town grounds.
    private static (SimulationWorld World, long Cursor, long Person) Town(int bravery, TamingConfig? taming = null)
    {
        var world = World(taming ?? TamingConfig.Default);
        world.SubmitCommand(new FoundSettlementCommand(W, God, CommandModes.God, 10, 6, Faction.Human, "Keep"));
        for (int k = 0; k < 3; k++) world.SubmitCommand(new SpawnEntityCommand(W, God, CommandModes.God, 9 + k, 6, Human));
        world.Step();
        world.SetStorageForTest(1, 300, 300, 100);
        long cursor = world.ReadEvents(0, 1).LatestSequence;
        Run(world, 30, ref cursor);
        var people = world.ReadSnapshot().Chunks.SelectMany(c => c).Where(r => r.VisualKey == Human && r.LifeState == LifeStates.Alive)
            .Select(r => r.Id.Value).ToList();
        foreach (long id in people) world.SetBraveryForTest(id, 100);
        long person = people.First(id => world.ReadEntityDetails(W, new EntityId(id))!.Job != Job.Guard);
        world.SetBraveryForTest(person, bravery);
        world.MoveForTest(person, 44, 6);
        return (world, cursor, person);
    }

    private static bool Fled(List<WorldEvent> events, long who, long from) =>
        events.Any(e => e.Kind == EventKinds.ActionStarted && e.Reason == (int)ActionKind.Flee && e.Actor == who && e.Target == from);

    private static bool Fed(List<WorldEvent> events, long who, long animal) =>
        events.Any(e => e.Kind == EventKinds.TameFed && e.Actor == who && e.Target == animal);

    private static void BraveTamesWolf()
    {
        var (world, cursor, person) = Town(750);
        long wolf = Spawn(world, 47, 6, Wolf, ref cursor);
        var events = new List<WorldEvent>();
        for (int t = 0; t < 2400 && world.ReadAdventure(W, new EntityId(wolf))!.TamedTo == 0; t++) events.AddRange(Run(world, 1, ref cursor));
        Check(world.ReadAdventure(W, new EntityId(wolf))!.TamedTo == 1, "the wolf was tamed");
        Check(events.Count(e => e.Kind == EventKinds.TameFed && e.Actor == person && e.Target == wolf) >= 5, "by feeding it repeatedly");
        Check(!Fled(events, person, wolf), "without fleeing it between feeds");
    }

    private static void TimidFlees()
    {
        var (world, cursor, person) = Town(650);
        long wolf = Spawn(world, 47, 6, Wolf, ref cursor);
        var events = Run(world, 200, ref cursor);
        Check(Fled(events, person, wolf), "a timid person flees");
        Check(!Fed(events, person, wolf), "and does not feed it");
    }

    private static void HurtFlees()
    {
        var (world, cursor, person) = Town(750);
        long wolf = Spawn(world, 47, 6, Wolf, ref cursor);
        world.RememberAttackForTest(person, wolf);
        var events = Run(world, 100, ref cursor);
        Check(!Fed(events, person, wolf), "the one it hurt does not feed it");
        Check(Fled(events, person, wolf), "and flees");
    }

    private static void Dragons()
    {
        var (world, cursor, person) = Town(750);
        long dragon = Spawn(world, 47, 6, SpeciesCatalog.Dragon, ref cursor);
        var events = Run(world, 200, ref cursor);
        Check(Fled(events, person, dragon) && !Fed(events, person, dragon), "ordinary courage is not enough for a dragon");

        (world, cursor, person) = Town(950);
        dragon = Spawn(world, 47, 6, SpeciesCatalog.Dragon, ref cursor);
        world.SetTrustForTest(dragon, person, Default[SpeciesCatalog.Dragon].TameTrust - 40);
        events = [];
        for (int t = 0; t < 2400 && world.ReadAdventure(W, new EntityId(dragon))!.TamedTo == 0; t++) events.AddRange(Run(world, 1, ref cursor));
        Check(world.ReadAdventure(W, new EntityId(dragon))!.TamedTo == 1, "great courage tames a dragon");
        Check(!Fled(events, person, dragon), "without fleeing it");
    }

    private static void Claimed()
    {
        var (world, cursor, person) = Town(750);
        long wolf = Spawn(world, 47, 6, Wolf, ref cursor);
        long other = Spawn(world, 49, 6, Human, ref cursor);
        world.SetClaimForTest(wolf, other, 150);
        var events = Run(world, 60, ref cursor);
        Check(!Fed(events, person, wolf), "does not feed another's wolf");
        Check(Fled(events, person, wolf), "and keeps away from it");
    }

    private static void SwitchedOff()
    {
        var (world, cursor, person) = Town(1000, TamingConfig.Default with { BraveTamer = 1001, BraveTamerStrong = 1001 });
        long wolf = Spawn(world, 47, 6, Wolf, ref cursor);
        var events = Run(world, 200, ref cursor);
        Check(Fled(events, person, wolf), "flees when the rule is off");
    }

    private static void Pups()
    {
        var (world, cursor, _) = Town(100);
        var wolves = new List<long>();
        for (int k = 0; k < 4; k++) wolves.Add(Spawn(world, 12 + k, 9, Wolf, ref cursor));
        foreach (long id in wolves) world.SetTamedForTest(id, 1);
        var born = new List<long>();
        for (int t = 0; t < 40_000 && born.Count == 0; t += 200)
            born.AddRange(Run(world, 200, ref cursor).Where(e => e.Kind == EventKinds.EntityBorn && wolves.Contains(e.Actor)).Select(e => e.Target));
        Check(born.Count > 0, "a tamed wolf bore young");
        Check(born.All(id => world.ReadAdventure(W, new EntityId(id))!.TamedTo == 1), "the pups belong to the town");
        using var ms = new MemoryStream();
        world.Save(ms);
        Check(SimulationWorld.Load(new MemoryStream(ms.ToArray())).StateHash() == world.StateHash(), "and the world saves and loads");
    }

    private static void SecondBeast()
    {
        var (world, cursor, person) = Town(750);
        long wolf = Spawn(world, 46, 6, Wolf, ref cursor);
        long dragon = Spawn(world, 40, 6, SpeciesCatalog.Dragon, ref cursor);
        var events = Run(world, 30, ref cursor);
        Check(Fled(events, person, dragon) || Fled(events, person, wolf), "flees with a dragon at their back");
        Check(!Fed(events, person, wolf), "and does not stop to feed the wolf");
    }

    private static void HurtBody()
    {
        var (world, cursor, person) = Town(750);
        world.SetHealthForTest(person, 200_000);
        long wolf = Spawn(world, 46, 6, Wolf, ref cursor);
        var events = Run(world, 60, ref cursor);
        Check(!Fed(events, person, wolf), "does not feed it");
        Check(Fled(events, person, wolf), "flees instead");
    }

    private static void Walled()
    {
        var (world, cursor, person) = Town(750);
        for (int y = 1; y <= 12; y++) world.SubmitCommand(new SetTerrainCommand(W, God, CommandModes.God, 46, y, Terrain.Mountain));
        Run(world, 1, ref cursor);
        Spawn(world, 48, 6, Wolf, ref cursor);
        world.MoveForTest(person, 45, 6);
        int longest = 0, run = 0;
        for (int t = 0; t < 400; t++)
        {
            Run(world, 1, ref cursor);
            run = world.ActionOf(person) == ActionKind.Tame ? run + 1 : 0;
            longest = Math.Max(longest, run);
        }
        Check(longest < 60, $"stood trying for {longest} ticks");
    }

    private static void SaveMidCourting()
    {
        var (world, cursor, person) = Town(750, TamingConfig.Default with { BraveTamer = 720 });
        long wolf = Spawn(world, 47, 6, Wolf, ref cursor);
        for (int t = 0; t < 600 && world.ReadAdventure(W, new EntityId(wolf))!.Trust == 0; t++) Run(world, 1, ref cursor);
        Check(world.ReadAdventure(W, new EntityId(wolf))!.Trust > 0, "courting is under way");
        using var ms = new MemoryStream();
        world.Save(ms);
        var loaded = SimulationWorld.Load(new MemoryStream(ms.ToArray()));
        long other = cursor;
        for (int t = 0; t < 800; t++)
        {
            Run(world, 1, ref cursor);
            Run(loaded, 1, ref other);
            Check(loaded.StateHash() == world.StateHash(), $"replay diverged at step {t + 1}");
        }
    }
}
