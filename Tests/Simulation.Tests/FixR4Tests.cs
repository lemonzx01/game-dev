using FantasyWorld.Simulation;
using System.Collections.Immutable;
using static FantasyWorld.Simulation.SpeciesCatalog;

/// <summary>
/// FIX-R4 the way home (Body on): sleep at home from far off, a predator that is not after people pins nobody and is walked
/// round, hunters are still fled, and the badly hurt go indoors out of the cold. docs/reports/FIX-R4-way-home.md.
/// </summary>
internal static class FixR4Tests
{
    private const long God = 7;
    private static readonly WorldId W = new(1);

    public static (string, Action)[] Cases =>
    [
        ("FIX-R4 a member far from the house walks all the way home to sleep", FarFromHome),
        ("FIX-R4 an idle wolf on the way home is walked round, also across save and load", RoundTheWolf),
        ("FIX-R4 only a harmless predator at a distance is ignored", WhoIsFled),
        ("FIX-R4 the badly hurt go indoors out of the cold", IndoorsWhenHurt),
    ];

    private static void Check(bool ok, string message)
    {
        if (!ok) throw new Exception(message);
    }

    // 48x28 open grass, a town at (12,12). Day 1 is mild (a house goes up); later days are summer at `later` degrees.
    private static (SimulationWorld World, long Owner, HouseView House) Village(int later, ImmutableSortedDictionary<int, SpeciesDef>? species = null,
        (int X, int Y)? pen = null)
    {
        var rows = Enumerable.Range(0, 28).Select(y => y is 0 or 27 ? new string('^', 48) : "^" + new string('.', 46) + "^").ToArray();
        if (pen is var (px, py)) // a one-tile pen: whoever stands in it cannot leave
            for (int y = py - 1; y <= py + 1; y++)
                rows[y] = new string(rows[y].Select((c, x) => Math.Abs(x - px) <= 1 && (x, y) != (px, py) ? '^' : c).ToArray());
        var climate = ClimateConfig.Default with { SpringTemperature = 12, SummerTemperature = later, DailySwing = 0 };
        var weather = WeatherConfig.Realistic with { SpringWetPerMille = 0, SummerWetPerMille = 0, SummerDroughtPerMille = 0 };
        var world = new SimulationWorld(new SimulationOptions
        {
            WorldId = W, Seed = 17, MapWidth = 48, MapHeight = 28, Map = MapOverride.FromRows(rows, []),
            Species = species ?? Default, Climate = climate, Weather = weather, Calendar = new CalendarConfig(2400, 1),
            Vitals = new VitalsConfig(0, 0, 0, 0, 200, 250_000, 100_000, 4),
            Mind = MindConfig.Default with { FatiguePerTick = 0 },
            Settlements = SettlementConfig.Default with { FarmPlots = 0, FoodTarget = 0, WoodTarget = 0, HouseCost = 20 },
            Body = BodyConfig.Realistic with { GuardsKeepWatch = false },
            Magic = MagicConfig.Default with { MinScholarshipLevel = 10 },
            Grants = ImmutableSortedDictionary<long, AuthorityGrant>.Empty.Add(God, AuthorityGrant.God),
        });
        world.SubmitCommand(new FoundSettlementCommand(W, God, CommandModes.God, 12, 12, Faction.Human, "Homestead"));
        foreach (int x in new[] { 12, 13 }) world.SubmitCommand(new SpawnEntityCommand(W, God, CommandModes.God, x, 12, Human, Sex.Male));
        world.Step();
        world.SetStorageForTest(1, 200, 100, 0);
        Until(world, () => world.LivePositionsForTest().Any(p => world.HouseIdOf(p.Id) > 0) && world.ReadHouses(1)[0].Built, 1500, "the first house");
        long owner = world.LivePositionsForTest().Select(p => p.Id).First(i => world.HouseIdOf(i) > 0);
        return (world, owner, world.ReadHouses(1).Single(h => h.Id == world.HouseIdOf(owner)));
    }

    private static void Until(SimulationWorld w, Func<bool> done, int max, string what, Action? each = null)
    {
        for (int t = 0; t < max; t++)
        {
            if (done()) return;
            w.Step();
            each?.Invoke();
        }
        Check(done(), $"timed out: {what} (tick {w.LastCompletedTick})");
    }

    private static void RunTo(SimulationWorld w, long tick)
    {
        while (w.LastCompletedTick < tick) w.Step();
    }

    private static EntityDetails Of(SimulationWorld w, long id) => w.ReadEntityDetails(W, new EntityId(id))!;

    private static void FarFromHome()
    {
        var (world, owner, house) = Village(12);
        RunTo(world, 1990); // sleep begins at 2000
        world.MoveForTest(owner, 40, 20);
        Check(Math.Max(Math.Abs(40 - house.X), Math.Abs(20 - house.Y)) >= 15, "far from the house");
        Until(world, () => world.IsAsleepForTest(owner), 400, "asleep");
        Check(world.PositionOf(owner) == (house.X, house.Y), $"asleep at home ({world.PositionOf(owner)} vs {house.X},{house.Y})");
    }

    private static void RoundTheWolf()
    {
        const int WolfX = 24, WolfY = 12;
        var (world, owner, house) = Village(12, pen: (WolfX, WolfY));
        RunTo(world, 1980);
        world.SubmitCommand(new SpawnEntityCommand(W, God, CommandModes.God, WolfX, WolfY, Wolf));
        world.Step();
        world.MoveForTest(owner, 38, 12);
        SimulationWorld? copy = null;
        int nearest = int.MaxValue, flights = 0;
        var last = ActionKind.Idle;
        Until(world, () => world.IsAsleepForTest(owner) && world.PositionOf(owner) == (house.X, house.Y), 600, "home past the wolf", () =>
        {
            var at = world.PositionOf(owner);
            nearest = Math.Min(nearest, Math.Abs(at.X - WolfX) + Math.Abs(at.Y - WolfY));
            var action = world.ActionOf(owner);
            if (action == ActionKind.Flee && last != ActionKind.Flee) flights++;
            last = action;
            copy?.Step();
            if (world.LastCompletedTick % 7 != 0) return;
            if (copy is not null) Check(copy.StateHash() == world.StateHash(), $"identical after loading (tick {world.LastCompletedTick})");
            using var stream = new MemoryStream();
            world.Save(stream);
            stream.Position = 0;
            copy = SimulationWorld.Load(stream);
        });
        Check(flights <= 2, $"no running to and fro ({flights} flights)");
        Check(nearest >= 4, $"kept away from the wolf ({nearest})");
    }

    private static void WhoIsFled()
    {
        bool Flees(ImmutableSortedDictionary<int, SpeciesDef> species, int distance, int kind)
        {
            var (world, owner, _) = Village(12, species, pen: (30, 12));
            world.SubmitCommand(new SpawnEntityCommand(W, God, CommandModes.God, 30, 12, kind));
            world.Step();
            world.MoveForTest(owner, 30 + distance, 12);
            bool fled = false;
            for (int t = 0; t < 12; t++)
            {
                world.Step();
                fled |= world.ActionOf(owner) is ActionKind.Flee or ActionKind.Defend;
            }
            return fled;
        }
        var hunting = Default.SetItem(Wolf, Default[Wolf] with { Hunts = [Deer, Sheep, Rabbit, Human] });
        Check(!Flees(Default, 6, Wolf), "an ordinary wolf six tiles off is left alone");
        Check(Flees(Default, 3, Wolf), "close by it is feared");
        Check(Flees(hunting, 6, Wolf), "a wolf that hunts people is feared at a distance");
        Check(Flees(Default, 6, Dragon), "a dragon is feared at a distance");
    }

    private static void IndoorsWhenHurt()
    {
        var (world, owner, house) = Village(-6);
        RunTo(world, 3000); // a freezing day
        world.MoveForTest(owner, house.X + 6, house.Y);
        world.SetHealthForTest(owner, 300_000);
        Until(world, () => world.PositionOf(owner) == (house.X, house.Y) && world.ActionOf(owner) == ActionKind.Rest, 100, "resting indoors");
        long arrived = Of(world, owner).Health;
        RunTo(world, world.LastCompletedTick + 300);
        Check(world.PositionOf(owner) == (house.X, house.Y) && Of(world, owner).Health > arrived, $"recovers indoors ({arrived} -> {Of(world, owner).Health})");

        var (warm, other, home) = Village(12);
        RunTo(warm, 3000);
        warm.MoveForTest(other, home.X + 6, home.Y);
        warm.SetHealthForTest(other, 300_000);
        RunTo(warm, 3040);
        Check(warm.PositionOf(other) == (home.X + 6, home.Y) && warm.ActionOf(other) == ActionKind.Rest, $"in warm weather they rest where they are ({warm.ActionOf(other)})");
    }
}
