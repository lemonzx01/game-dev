using FantasyWorld.Simulation;
using System.Collections.Immutable;
using static FantasyWorld.Simulation.SpeciesCatalog;

/// <summary>
/// RD townsfolk dehydration: a town member stranded outside the grounds with no water in sight walks home (Body on).
/// Measured with Tests/WorldReport: docs/reports/RD-town-water.md.
/// </summary>
internal static class RDTests
{
    private const long God = 7;
    private static readonly WorldId W = new(1);

    public static (string, Action)[] Cases =>
    [
        ("RD stranded thirsty guard walks home to drink", StrandedGuardDrinks),
        ("RD stranded townsfolk: live equals saved and loaded", StrandedLiveEqualsLoaded),
    ];

    private static void Check(bool ok, string message)
    {
        if (!ok) throw new Exception(message);
    }

    // 40x13, pond by the town at (8,6); the only member (so the guard: guards plan no work) starts 19 tiles out,
    // beyond the grounds (10) and the water search (8). Thirst rises; dehydration does no damage here.
    private static (SimulationWorld World, long Member) Stranded(BodyConfig body)
    {
        var rows = Enumerable.Range(0, 13).Select(y => y is 0 or 12 ? new string('^', 40)
            : y is >= 5 and <= 7 ? "^.~~" + new string('.', 35) + "^" : "^" + new string('.', 38) + "^").ToList();
        var water = Enumerable.Range(5, 3).Select(y => new ResourcePlacement(3, y, ResourceKind.Water, 1000)).ToArray();
        var world = new SimulationWorld(new SimulationOptions
        {
            WorldId = W, Seed = 17, MapWidth = 40, MapHeight = 13, Map = MapOverride.FromRows(rows, water), Species = Default,
            Vitals = new VitalsConfig(0, 3_000, 0, 0, 0, 250_000, 100_000, 4),
            Mind = MindConfig.Default with { FatiguePerTick = 0 },
            Settlements = SettlementConfig.Default with { FarmPlots = 0 },
            Body = body,
            Magic = MagicConfig.Default with { MinScholarshipLevel = 10 },
            Grants = ImmutableSortedDictionary<long, AuthorityGrant>.Empty.Add(God, AuthorityGrant.God),
        });
        world.SubmitCommand(new FoundSettlementCommand(W, God, CommandModes.God, 8, 6, Faction.Human, "Pondside"));
        world.SubmitCommand(new SpawnEntityCommand(W, God, CommandModes.God, 27, 6, Human));
        world.Step();
        long id = world.LivePositionsForTest().Single().Id;
        Check(world.ReadEntityDetails(W, new EntityId(id))!.SettlementId != 0, "the member joined the town");
        return (world, id);
    }

    private static BodyConfig Awake => BodyConfig.Realistic with { DiurnalStart = 999, DiurnalEnd = 0, NocturnalStart = 999, NocturnalEnd = 0 };

    private static int Drinks(SimulationWorld world, long id, int ticks)
    {
        long cursor = world.ReadEvents(0, 1).LatestSequence;
        int drinks = 0;
        for (int t = 0; t < ticks; t++)
        {
            world.Step();
            var page = world.ReadEvents(cursor, 256);
            cursor = page.NextCursor;
            drinks += page.Records.Count(e => e.Kind == EventKinds.EntityDrank && e.Actor == id);
        }
        return drinks;
    }

    private static void StrandedGuardDrinks()
    {
        var (world, id) = Stranded(Awake);
        int drinks = Drinks(world, id, 1500);
        var d = world.ReadEntityDetails(W, new EntityId(id))!;
        Check(d.Job == Job.Guard, $"the lone member keeps watch ({d.Job})");
        Check(drinks > 0, $"walked home and drank (thirst {d.Thirst / 1000}k at {d.X},{d.Y})");
        Check(Math.Max(Math.Abs(d.X - 8), Math.Abs(d.Y - 6)) <= SettlementConfig.Default.Radius, $"back in the grounds ({d.X},{d.Y})");
    }

    private static void StrandedLiveEqualsLoaded()
    {
        var (world, _) = Stranded(Awake);
        for (int t = 0; t < 220; t++) world.Step(); // thirsty and on the way home
        using var ms = new MemoryStream();
        world.Save(ms);
        var loaded = SimulationWorld.Load(new MemoryStream(ms.ToArray()));
        for (int t = 1; t <= 600; t++)
        {
            world.Step();
            loaded.Step();
            if (t % 100 == 0) Check(world.StateHash() == loaded.StateHash(), $"tick +{t}: live and loaded diverge");
        }
    }
}
