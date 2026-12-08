using FantasyWorld.Simulation;
using System.Collections.Immutable;
using static FantasyWorld.Simulation.SpeciesCatalog;

/// <summary>K34: livestock and tamed animals do not fear a tamed hunter, which already spares them.</summary>
internal static class K34Tests
{
    private const long God = 7, Player = 8;
    private static readonly WorldId W = new(1);

    public static (string, Action)[] Cases =>
    [
        ("K34 sheep do not flee a tamed wolf", SheepStay),
        ("K34 wild deer still flee a tamed wolf", DeerFlee),
        ("K34 a tamed animal does not flee a tamed wolf of another town", TamedStay),
        ("K34 sheep flee a tamed wolf a player holds", PossessedWolf),
        ("K34 a tamed rabbit flees a tamed wolf that fights", FightingWolf),
        ("K34 people outside its town still fear it", StrangersFear),
    ];

    private static void Check(bool ok, string message)
    {
        if (!ok) throw new Exception(message);
    }

    private static SimulationWorld World()
    {
        var rows = Enumerable.Range(0, 14).Select(y => y is 0 or 13 ? new string('^', 60) : "^" + new string('.', 58) + "^").ToList();
        return new SimulationWorld(new SimulationOptions
        {
            WorldId = W, Seed = 34, MapWidth = 60, MapHeight = 14, Map = MapOverride.FromRows(rows, []), Species = Default,
            Vitals = new VitalsConfig(0, 0, 0, 0, 0, 250_000, 100_000, 4),
            Mind = MindConfig.Default with { FatiguePerTick = 0 },
            Settlements = SettlementConfig.Default with { FarmPlots = 0 },
            Grants = ImmutableSortedDictionary<long, AuthorityGrant>.Empty.Add(God, AuthorityGrant.God).Add(Player, AuthorityGrant.Possess),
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

    // Two towns: Keep at (10,6) owns the wolf; Hold at (48,6) is a stranger town.
    private static (SimulationWorld World, long Cursor, long Wolf) Setup()
    {
        var world = World();
        world.SubmitCommand(new FoundSettlementCommand(W, God, CommandModes.God, 10, 6, Faction.Human, "Keep"));
        world.SubmitCommand(new FoundSettlementCommand(W, God, CommandModes.God, 48, 6, Faction.Human, "Hold"));
        world.SubmitCommand(new SpawnEntityCommand(W, God, CommandModes.God, 10, 6, Human)); // the wolf's tamer
        world.Step();
        long cursor = world.ReadEvents(0, 1).LatestSequence;
        long wolf = Spawn(world, 30, 6, Wolf, ref cursor);
        world.SetTamedForTest(wolf, 1);
        return (world, cursor, wolf);
    }

    private static bool Fled(List<WorldEvent> ev, long who, long from) =>
        ev.Any(e => e.Kind == EventKinds.ActionStarted && e.Reason == (int)ActionKind.Flee && e.Actor == who && e.Target == from);

    private static void SheepStay()
    {
        var (world, cursor, wolf) = Setup();
        long sheep = Spawn(world, 32, 6, Sheep, ref cursor);
        var ev = Run(world, 300, ref cursor);
        Check(!Fled(ev, sheep, wolf), "the sheep fled the tamed wolf");
        using var ms = new MemoryStream();
        world.Save(ms);
        Check(SimulationWorld.Load(new MemoryStream(ms.ToArray())).StateHash() == world.StateHash(), "save and load");
    }

    private static void DeerFlee()
    {
        var (world, cursor, wolf) = Setup();
        long deer = Spawn(world, 32, 6, Deer, ref cursor);
        Check(Fled(Run(world, 300, ref cursor), deer, wolf), "wild deer still flee a tamed hunter");
    }

    private static void TamedStay()
    {
        var (world, cursor, wolf) = Setup();
        long rabbit = Spawn(world, 32, 6, Rabbit, ref cursor);
        world.SetTamedForTest(rabbit, 2);
        Check(!Fled(Run(world, 300, ref cursor), rabbit, wolf), "a tamed rabbit fled a tamed wolf");
    }

    private static void PossessedWolf()
    {
        var (world, cursor, wolf) = Setup();
        long sheep = Spawn(world, 32, 6, Sheep, ref cursor);
        world.SubmitCommand(new PossessCommand(W, Player, CommandModes.Player, wolf));
        Check(Fled(Run(world, 300, ref cursor), sheep, wolf), "the sheep did not flee a wolf the player holds");
    }

    private static void FightingWolf()
    {
        var (world, cursor, wolf) = Setup();
        long rabbit = Spawn(world, 32, 6, Rabbit, ref cursor);
        world.SetTamedForTest(rabbit, 2);
        world.StartFightForTest(wolf, rabbit);
        Check(Fled(Run(world, 20, ref cursor), rabbit, wolf), "a tamed rabbit stood by a tamed wolf fighting it");
    }

    private static void StrangersFear()
    {
        var (world, cursor, wolf) = Setup();
        world.SubmitCommand(new SpawnEntityCommand(W, God, CommandModes.God, 33, 6, Human));
        var ev = Run(world, 1, ref cursor);
        long man = ev.First(e => e.Kind == EventKinds.CommandApplied).Target;
        world.SetBraveryForTest(man, 0);
        ev = Run(world, 300, ref cursor);
        Check(Fled(ev, man, wolf), "a stranger fled the tamed wolf");
    }
}
