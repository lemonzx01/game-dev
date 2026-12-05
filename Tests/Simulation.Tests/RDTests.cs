using FantasyWorld.Simulation;
using System.Collections.Immutable;
using static FantasyWorld.Simulation.SpeciesCatalog;

/// <summary>
/// RD townsfolk dehydration (Body on): a town member whose water search finds nothing walks back to the town centre.
/// Measured with Tests/WorldReport: docs/reports/RD-town-water.md.
/// </summary>
internal static class RDTests
{
    private const long God = 7;
    private static readonly WorldId W = new(1);

    public static (string, Action)[] Cases =>
    [
        ("RD thirsty member far outside the grounds walks to the centre and drinks", () => WalksHome(startX: 27)),
        ("RD thirsty member inside the grounds but out of sight of water does too", () => WalksHome(startX: 17)),
        ("RD stranded townsfolk: live equals saved and loaded", StrandedLiveEqualsLoaded),
    ];

    private static void Check(bool ok, string message)
    {
        if (!ok) throw new Exception(message);
    }

    // 40x13, pond at x=2..3 west of the town centre (8,6), so water is seen from the centre (5 tiles) but not from x >= 12.
    // The only member becomes the guard (guards plan no work). Thirsty within a few ticks; dehydration does no damage here.
    private static (SimulationWorld World, long Member) Stranded(int startX)
    {
        var rows = Enumerable.Range(0, 13).Select(y => y is 0 or 12 ? new string('^', 40)
            : y is >= 5 and <= 7 ? "^.~~" + new string('.', 35) + "^" : "^" + new string('.', 38) + "^").ToList();
        var water = Enumerable.Range(5, 3).Select(y => new ResourcePlacement(3, y, ResourceKind.Water, 1000)).ToArray();
        var world = new SimulationWorld(new SimulationOptions
        {
            WorldId = W, Seed = 17, MapWidth = 40, MapHeight = 13, Map = MapOverride.FromRows(rows, water), Species = Default,
            Vitals = new VitalsConfig(0, 30_000, 0, 0, 0, 250_000, 100_000, 4),
            Mind = MindConfig.Default with { FatiguePerTick = 0 },
            Settlements = SettlementConfig.Default with { FarmPlots = 0 },
            Body = BodyConfig.Realistic with { DiurnalStart = 999, DiurnalEnd = 0, NocturnalStart = 999, NocturnalEnd = 0 },
            Magic = MagicConfig.Default with { MinScholarshipLevel = 10 },
            Grants = ImmutableSortedDictionary<long, AuthorityGrant>.Empty.Add(God, AuthorityGrant.God),
        });
        world.SubmitCommand(new FoundSettlementCommand(W, God, CommandModes.God, 8, 6, Faction.Human, "Pondside"));
        world.SubmitCommand(new SpawnEntityCommand(W, God, CommandModes.God, startX, 6, Human));
        world.Step();
        long id = world.LivePositionsForTest().Single().Id;
        Check(world.ReadEntityDetails(W, new EntityId(id))!.SettlementId != 0, "the member joined the town");
        return (world, id);
    }

    private static void WalksHome(int startX)
    {
        var (world, id) = Stranded(startX);
        long cursor = world.ReadEvents(0, 1).LatestSequence;
        long walkedHomeAt = -1, drankAt = -1;
        for (int t = 1; t <= 500 && drankAt < 0; t++)
        {
            world.Step();
            var page = world.ReadEvents(cursor, 256);
            cursor = page.NextCursor;
            foreach (var e in page.Records.Where(e => e.Actor == id))
            {
                if (walkedHomeAt < 0 && e.Kind == EventKinds.ActionStarted && e.Reason == (int)ActionKind.Work) walkedHomeAt = t;
                if (e.Kind == EventKinds.EntityDrank) drankAt = t;
            }
        }
        var d = world.ReadEntityDetails(W, new EntityId(id))!;
        Check(d.Job == Job.Guard, $"the lone member keeps its job on the way ({d.Job})");
        Check(walkedHomeAt > 0, "started the walk home after finding no water");
        Check(drankAt > 0, $"drank within 500 ticks (thirst {d.Thirst / 1000}k at {d.X},{d.Y})");
    }

    private static void StrandedLiveEqualsLoaded()
    {
        var (world, _) = Stranded(startX: 27);
        for (int t = 0; t < 60; t++) world.Step(); // thirsty and on the way home
        using var ms = new MemoryStream();
        world.Save(ms);
        var loaded = SimulationWorld.Load(new MemoryStream(ms.ToArray()));
        for (int t = 1; t <= 600; t++)
        {
            world.Step();
            loaded.Step();
            if (t % 50 == 0) Check(world.StateHash() == loaded.StateHash(), $"tick +{t}: live and loaded diverge");
        }
    }
}
