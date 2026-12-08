using FantasyWorld.Simulation;
using System.Collections.Immutable;
using static FantasyWorld.Simulation.SpeciesCatalog;

/// <summary>LR: a hungry tamed or farm animal whose grounds are bare grazes up to HungryLeashExtra tiles beyond its leash.</summary>
internal static class LRTests
{
    private const long God = 7;
    private static readonly WorldId W = new(1);
    private const int HomeX = 12, HomeY = 10, FoodX = 26; // the only food is 14 tiles out: outside a leash of 10, inside 18

    public static (string, Action)[] Cases =>
    [
        ("LR a hungry sheep grazes beyond its bare leash, then comes back", SheepGrazes),
        ("LR switched off, the sheep stays inside and never eats", SheepStaysWhenOff),
        ("LR a hungry tamed deer leaves its town's bare grounds to eat", TamedDeerGrazes),
        ("LR a fed animal outside its leash only steps back toward home", FedOnlyReturns),
        ("LR save while grazing outside the leash continues identically", SaveWhileOutside),
        ("LR preset and validation", PresetAndValidation),
    ];

    private static void Check(bool ok, string message)
    {
        if (!ok) throw new Exception(message);
    }

    private static SimulationWorld World(int extra, bool town = false)
    {
        var rows = Enumerable.Range(0, 21).Select(y => y is 0 or 20 ? new string('^', 70) : "^" + new string('.', 68) + "^").ToList();
        var world = new SimulationWorld(new SimulationOptions
        {
            WorldId = W, Seed = 77, MapWidth = 70, MapHeight = 21,
            Map = MapOverride.FromRows(rows, new ResourcePlacement(FoodX, HomeY, ResourceKind.Food, 20)),
            Species = Default,
            Vitals = new VitalsConfig(500, 0, 0, 0, 0, 250_000, 100_000, 4), // hungry from about tick 600; never dies
            Mind = MindConfig.Default with { FatiguePerTick = 0 },
            Body = BodyConfig.Realistic with { HungryLeashExtra = extra },
            Settlements = SettlementConfig.Default with { FarmPlots = 0 },
            Grants = ImmutableSortedDictionary<long, AuthorityGrant>.Empty.Add(God, AuthorityGrant.God),
        });
        if (town) world.SubmitCommand(new FoundSettlementCommand(W, God, CommandModes.God, HomeX, HomeY, Faction.Human, "Fold"));
        return world;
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

    private static long Spawn(SimulationWorld world, int species, ref long cursor)
    {
        world.SubmitCommand(new SpawnEntityCommand(W, God, CommandModes.God, HomeX, HomeY, species));
        return Run(world, 1, ref cursor).First(e => e.Kind == EventKinds.CommandApplied && e.Target > 0).Target;
    }

    private static int Distance(SimulationWorld world, long id)
    {
        var (x, y) = world.PositionOf(id);
        return Math.Max(Math.Abs(x - HomeX), Math.Abs(y - HomeY));
    }

    /// <summary>Runs tick by tick; returns the first meal tick (0 if none), the farthest distance and whether it was back inside after the meal.</summary>
    private static (long Meal, int Farthest, bool BackInside) Watch(SimulationWorld world, long id, int ticks, ref long cursor, int leash)
    {
        long meal = 0;
        int farthest = 0;
        bool back = false;
        for (int t = 0; t < ticks; t++)
        {
            var events = Run(world, 1, ref cursor);
            if (meal == 0 && events.Any(e => e.Kind == EventKinds.EntityAte && e.Actor == id && e.Reason == (int)ResourceKind.Food)) meal = world.LastCompletedTick;
            int d = Distance(world, id);
            farthest = Math.Max(farthest, d);
            if (meal > 0 && d <= leash) back = true;
        }
        return (meal, farthest, back);
    }

    private static void SheepGrazes()
    {
        var world = World(8);
        long cursor = world.ReadEvents(0, 1).LatestSequence;
        long sheep = Spawn(world, Sheep, ref cursor);
        int leash = Default[Sheep].LeashRadius;
        var (meal, farthest, back) = Watch(world, sheep, 6000, ref cursor, leash);
        Check(meal > 0, "the hungry sheep found the food outside its leash");
        Check(farthest > leash, $"it went outside its leash ({farthest})");
        Check(farthest <= leash + 8, $"never more than 8 tiles beyond it ({farthest})");
        Check(back, "after eating it came back inside its leash");
    }

    private static void SheepStaysWhenOff()
    {
        var world = World(0);
        long cursor = world.ReadEvents(0, 1).LatestSequence;
        long sheep = Spawn(world, Sheep, ref cursor);
        var (meal, farthest, _) = Watch(world, sheep, 6000, ref cursor, Default[Sheep].LeashRadius);
        Check(meal == 0, "with no extra leash the food is out of bounds");
        Check(farthest <= Default[Sheep].LeashRadius, $"and it stays inside ({farthest})");
    }

    private static void TamedDeerGrazes()
    {
        var world = World(8, town: true);
        long cursor = world.ReadEvents(0, 1).LatestSequence;
        long deer = Spawn(world, Deer, ref cursor);
        world.SetTamedForTest(deer, 1);
        int grounds = SettlementConfig.Default.Radius;
        var (meal, farthest, back) = Watch(world, deer, 6000, ref cursor, grounds);
        Check(meal > 0, "the hungry tamed deer found the food outside the grounds");
        Check(farthest > grounds && farthest <= grounds + 8, $"it went at most 8 tiles past the grounds ({farthest})");
        Check(back, "after eating it came back into the grounds");

        var off = World(0, town: true);
        long offCursor = off.ReadEvents(0, 1).LatestSequence;
        long offDeer = Spawn(off, Deer, ref offCursor);
        off.SetTamedForTest(offDeer, 1);
        var (offMeal, offFarthest, _) = Watch(off, offDeer, 6000, ref offCursor, grounds);
        Check(offMeal == 0 && offFarthest <= grounds, $"switched off, it stays in the bare grounds ({offFarthest})");
    }

    private static void FedOnlyReturns()
    {
        var world = World(8);
        long cursor = world.ReadEvents(0, 1).LatestSequence;
        long sheep = Spawn(world, Sheep, ref cursor);
        int leash = Default[Sheep].LeashRadius;
        long meal = 0;
        for (int t = 0; t < 6000 && meal == 0; t++)
            if (Run(world, 1, ref cursor).Any(e => e.Kind == EventKinds.EntityAte && e.Actor == sheep)) meal = world.LastCompletedTick;
        Check(meal > 0 && Distance(world, sheep) > leash, "it ate outside its leash");
        // Fed (hunger below EatStartNeed for about 600 ticks): no step may take it farther from home while outside.
        int last = Distance(world, sheep);
        for (int t = 0; t < 400; t++)
        {
            Run(world, 1, ref cursor);
            int d = Distance(world, sheep);
            Check(d <= Math.Max(last, leash), $"a fed sheep outside its leash stepped away from home ({last} -> {d})");
            last = d;
        }
    }

    private static void SaveWhileOutside()
    {
        var world = World(8);
        long cursor = world.ReadEvents(0, 1).LatestSequence;
        long sheep = Spawn(world, Sheep, ref cursor);
        for (int t = 0; t < 6000 && Distance(world, sheep) <= Default[Sheep].LeashRadius; t++) Run(world, 1, ref cursor);
        Check(Distance(world, sheep) > Default[Sheep].LeashRadius, "it got outside its leash");
        using var ms = new MemoryStream();
        world.Save(ms);
        var copy = SimulationWorld.Load(new MemoryStream(ms.ToArray()));
        Check(copy.StateHash() == world.StateHash(), "save and load");
        for (int t = 0; t < 1500; t++)
        {
            world.Step();
            copy.Step();
        }
        Check(copy.StateHash() == world.StateHash(), "the copy carries on identically");
    }

    private static void PresetAndValidation()
    {
        Check(BodyConfig.Default.HungryLeashExtra == 0 && BodyConfig.Realistic.HungryLeashExtra == 0, "off by default");
        Check(Realism.Apply(new SimulationOptions { WorldId = W, Seed = 1 }).Body.HungryLeashExtra == 8, "8 in the realism preset");
        foreach (int bad in new[] { -1, 65 })
        {
            bool rejected = false;
            try { new SimulationWorld(new SimulationOptions { WorldId = W, Seed = 1, Body = BodyConfig.Realistic with { HungryLeashExtra = bad } }); }
            catch (ArgumentException) { rejected = true; }
            Check(rejected, $"HungryLeashExtra {bad} rejected");
        }
    }
}
