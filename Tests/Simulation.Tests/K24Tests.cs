using FantasyWorld.Simulation;
using System.Collections.Immutable;
using static FantasyWorld.Simulation.SpeciesCatalog;

/// <summary>
/// K24 (Body and weather on): a sleeper re-housed during the night, such as a family that emigrates at midnight, sleeps on
/// in the house it lies in and keeps that roof until it wakes. Measured with Tests/WorldReport: docs/reports/K24-sleeper-shelter.md.
/// </summary>
internal static class K24Tests
{
    private const long God = 7;
    private static readonly WorldId W = new(1);
    private const int Day = 2400;

    public static (string, Action)[] Cases =>
    [
        ("K24 a family that emigrates at midnight in its sleep keeps its roof until it wakes", MovedInTheNight),
        ("K24 shelter: one's own built house, or asleep in any built house; not outdoors, unbuilt, or awake or only resting in another's", WhoIsSheltered),
        ("K24 a night move: live equals saved and loaded", MovedLiveEqualsLoaded),
        ("K24 a grown child re-housed by the housing pass in its sleep keeps its roof until it wakes", RehousedInTheNight),
    ];

    private static void Check(bool ok, string message)
    {
        if (!ok) throw new Exception(message);
    }

    // 56x28 open grass, two human towns 24 tiles apart. Day 1 (spring) is mild; day 2 (summer) is at -8 and dry. No needs rise,
    // nobody heals, so health falls only to the cold. A store that holds less food than members for a day sends its hungry away.
    private static (SimulationWorld World, long Mother, long Neighbour, long Stranger) Towns(ImmutableSortedDictionary<int, SpeciesDef>? species = null)
    {
        var rows = Enumerable.Range(0, 28).Select(y => y is 0 or 27 ? new string('^', 56) : "^" + new string('.', 54) + "^").ToArray();
        var climate = ClimateConfig.Default with { SpringTemperature = 12, SummerTemperature = -8, AutumnTemperature = 12, WinterTemperature = 12, DailySwing = 0 };
        var weather = WeatherConfig.Realistic with
            { SpringWetPerMille = 0, SummerWetPerMille = 0, AutumnWetPerMille = 0, WinterWetPerMille = 0, SummerDroughtPerMille = 0 };
        var world = new SimulationWorld(new SimulationOptions
        {
            WorldId = W, Seed = 11, MapWidth = 56, MapHeight = 28, Map = MapOverride.FromRows(rows, []),
            Species = species ?? Default, Climate = climate, Weather = weather, Calendar = new CalendarConfig(Day, 1),
            Vitals = new VitalsConfig(0, 0, 0, 0, 0, 250_000, 100_000, 4),
            Mind = MindConfig.Default with { FatiguePerTick = 0 },
            Settlements = SettlementConfig.Default with { FarmPlots = 0, FoodTarget = 0, WoodTarget = 0, HouseCost = 20 },
            Economy = new EconomyConfig(MigrateAfterLeanDays: 1, MaxMigrantsPerDay: 3, AbandonEmptyTowns: true),
            Body = BodyConfig.Realistic with { GuardsKeepWatch = false },
            Magic = MagicConfig.Default with { MinScholarshipLevel = 10 },
            Grants = ImmutableSortedDictionary<long, AuthorityGrant>.Empty.Add(God, AuthorityGrant.God),
        });
        world.SubmitCommand(new FoundSettlementCommand(W, God, CommandModes.God, 10, 12, Faction.Human, "Leanwick"));
        world.SubmitCommand(new FoundSettlementCommand(W, God, CommandModes.God, 34, 12, Faction.Human, "Fedborough"));
        world.SubmitCommand(new SpawnEntityCommand(W, God, CommandModes.God, 10, 13, Human, Sex.Female));
        world.SubmitCommand(new SpawnEntityCommand(W, God, CommandModes.God, 11, 13, Human, Sex.Female)); // a neighbour: nobody conceives
        world.SubmitCommand(new SpawnEntityCommand(W, God, CommandModes.God, 34, 13, Human, Sex.Male));
        world.Step();
        var ids = world.LivePositionsForTest().OrderBy(p => p.Id).Select(p => p.Id).ToArray();
        Check(ids.Length == 3 && world.ReadSettlements().Count == 2, "two towns, three people");
        world.SetStorageForTest(1, 200, 100, 0);
        world.SetStorageForTest(2, 500, 100, 0);
        return (world, ids[0], ids[1], ids[2]);
    }

    private static void Until(SimulationWorld w, Func<bool> done, int max, string what)
    {
        for (int t = 0; t < max && !done(); t++) w.Step();
        Check(done(), $"timed out: {what} (tick {w.LastCompletedTick})");
    }

    private static void RunTo(SimulationWorld w, long tick)
    {
        while (w.LastCompletedTick < tick) w.Step();
    }

    private static EntityDetails Of(SimulationWorld w, long id) => w.ReadEntityDetails(W, new EntityId(id))!;

    // The mother's built house in the lean town, her child in it with her, both asleep on the first night; just before
    // midnight the lean town's store is emptied and the mother is hungry enough to leave, though not enough to wake.
    private static (SimulationWorld World, long Mother, long Child, HouseView House) FamilyAsleep()
    {
        var (world, mother, _, _) = Towns();
        Until(world, () => world.HouseIdOf(mother) > 0 && world.ReadHouses(1).Single(h => h.Id == world.HouseIdOf(mother)).Built, 1900, "the mother's house");
        var house = world.ReadHouses(1).Single(h => h.Id == world.HouseIdOf(mother));
        long child = world.SpawnChildForTest(house.X, house.Y, mother);
        RunTo(world, Day - 10);
        Check(world.HouseIdOf(child) == house.Id, $"the child lives in the mother's house ({world.HouseIdOf(child)} vs {house.Id})");
        foreach (long id in new[] { mother, child })
            Check(world.IsAsleepForTest(id) && world.PositionOf(id) == (house.X, house.Y), $"{id} asleep at home ({world.ActionOf(id)} at {world.PositionOf(id)})");
        world.SetStorageForTest(1, 0, 100, 0);
        world.SetHungerForTest(mother, 350_000); // above the 300k a migrant needs; a sleeper wakes for food only from 430k
        RunTo(world, Day);
        Check(Of(world, mother).SettlementId == 2 && Of(world, child).SettlementId == 2, "mother and child left at midnight");
        return (world, mother, child, house);
    }

    private static void MovedInTheNight()
    {
        var (world, mother, child, house) = FamilyAsleep();
        Check(world.HouseIdOf(mother) == 0 && world.HouseIdOf(child) == 0, "no longer residents of the old house");
        long checksAsleep = 0;
        while (world.IsAsleepForTest(mother) || world.IsAsleepForTest(child))
        {
            world.Step();
            if (world.LastCompletedTick % 100 == 0 && world.IsAsleepForTest(child) && world.PositionOf(child) == (house.X, house.Y)) checksAsleep++;
            Check(world.LastCompletedTick < 2 * Day, "they wake in the morning");
        }
        Check(checksAsleep >= 4, $"cold checks on the freezing night while the child slept there ({checksAsleep})");
        foreach (long id in new[] { mother, child })
            Check(Of(world, id).Health == VitalsConfig.MaxHealth, $"{id} slept under the roof unharmed ({Of(world, id).Health})");
    }

    private static void WhoIsSheltered()
    {
        var (world, mother, _, stranger) = Towns();
        Until(world, () => world.ReadHouses(1).Any(h => !h.Built), 600, "a house site in the lean town");
        var site = world.ReadHouses(1).First(h => !h.Built);
        world.MoveForTest(stranger, site.X, site.Y);
        world.SetMindForTest(stranger, ActionKind.Sleep, resting: true);
        Check(!world.IsShelteredForTest(stranger), "asleep on an unbuilt site: not sheltered");
        world.MoveForTest(stranger, 34, 13);
        world.SetMindForTest(stranger, ActionKind.Idle, resting: false);

        Until(world, () => world.HouseIdOf(mother) > 0 && world.ReadHouses(1).Single(h => h.Id == world.HouseIdOf(mother)).Built, 1900, "the mother's house");
        var house = world.ReadHouses(1).Single(h => h.Id == world.HouseIdOf(mother));
        world.MoveForTest(mother, house.X, house.Y);
        world.SetMindForTest(mother, ActionKind.Idle, resting: false);
        Check(world.IsShelteredForTest(mother), "awake on one's own built house: sheltered (as before)");

        world.MoveForTest(stranger, house.X, house.Y);
        world.SetMindForTest(stranger, ActionKind.Idle, resting: false);
        Check(!world.IsShelteredForTest(stranger), "awake on someone else's house: not sheltered");
        world.SetMindForTest(stranger, ActionKind.Sleep, resting: true);
        Check(world.IsShelteredForTest(stranger), "asleep in someone else's built house: sheltered (K24)");
        world.SetMindForTest(stranger, ActionKind.Sleep, resting: false);
        Check(!world.IsShelteredForTest(stranger), "on the way to bed over someone else's house: not sheltered");
        world.SetMindForTest(stranger, ActionKind.Rest, resting: true);
        Check(!world.IsShelteredForTest(stranger), "resting, not asleep, in someone else's house: not sheltered");
        world.MoveForTest(stranger, 20, 20);
        world.SetMindForTest(stranger, ActionKind.Sleep, resting: true); // the move ended its action
        Check(world.IsAsleepForTest(stranger), "the stranger sleeps outdoors");
        Check(!world.IsShelteredForTest(stranger), "asleep outdoors: not sheltered");
    }

    // The housing pass (every 50 ticks) moves a grown child still living with a parent into a free built house, at any hour.
    // In the opening no one migrates (one town per faction), so this is how the K24 rule acts there. Humans grow up in 500
    // ticks here; the neighbour emigrates at midnight and leaves her house empty; the child, grown at midnight, is given it
    // in its sleep and lies on in its mother's house through the freezing night.
    private static void RehousedInTheNight()
    {
        var quick = Default.SetItem(Human, Default[Human] with { MaturityTicks = 500 });
        var (world, mother, neighbour, _) = Towns(quick);
        Until(world, () => world.HouseIdOf(mother) > 0 && world.HouseIdOf(neighbour) > 0
            && world.ReadHouses(1).Where(h => h.Id == world.HouseIdOf(mother) || h.Id == world.HouseIdOf(neighbour)).All(h => h.Built), 1900,
            "the mother's and the neighbour's houses");
        var home = world.ReadHouses(1).Single(h => h.Id == world.HouseIdOf(mother));
        int other = world.HouseIdOf(neighbour);
        RunTo(world, Day - 500);
        long child = world.SpawnChildForTest(home.X, home.Y, mother);
        RunTo(world, Day - 10);
        Check(world.StageOfForTest(child) == LifeStage.Juvenile && world.HouseIdOf(child) == home.Id, "a child in the mother's house");
        Check(world.IsAsleepForTest(child) && world.PositionOf(child) == (home.X, home.Y), $"the child asleep at home ({world.ActionOf(child)} at {world.PositionOf(child)})");
        world.SetStorageForTest(1, 0, 100, 0);
        world.SetHungerForTest(neighbour, 350_000); // she emigrates at midnight; the mother and child are fed
        Until(world, () => world.HouseIdOf(child) == other, 200, "the grown child given the empty house");
        Check(world.StageOfForTest(child) != LifeStage.Juvenile && Of(world, neighbour).SettlementId == 2, "grown; the neighbour gone");
        Check(world.IsAsleepForTest(child) && world.PositionOf(child) == (home.X, home.Y), "re-housed in its sleep, it lies on in its mother's house");
        long checksAsleep = 0;
        while (world.IsAsleepForTest(child))
        {
            world.Step();
            if (world.LastCompletedTick % 100 == 0 && world.IsAsleepForTest(child) && world.PositionOf(child) == (home.X, home.Y)) checksAsleep++;
            Check(world.LastCompletedTick < 2 * Day, "it wakes in the morning");
        }
        Check(checksAsleep >= 4, $"cold checks on the freezing night while it slept there ({checksAsleep})");
        Check(Of(world, child).Health == VitalsConfig.MaxHealth, $"slept under the roof unharmed ({Of(world, child).Health})");
    }

    private static void MovedLiveEqualsLoaded()
    {
        var (world, mother, _, _) = FamilyAsleep();
        int saves = 0;
        for (int t = 1; t <= 600; t++)
        {
            world.Step();
            if (t % 37 != 0) continue;
            using var ms = new MemoryStream();
            world.Save(ms);
            var loaded = SimulationWorld.Load(new MemoryStream(ms.ToArray()));
            Check(world.StateHash() == loaded.StateHash(), $"tick {world.LastCompletedTick}: hash after load");
            if (!world.IsAsleepForTest(mother) || ++saves != 3) continue;
            for (int k = 1; k <= 500; k++)
            {
                world.Step();
                loaded.Step();
                if (k % 25 == 0) Check(world.StateHash() == loaded.StateHash(), $"tick {world.LastCompletedTick}: live and loaded diverge");
            }
        }
        Check(saves >= 3, $"saved while the moved family slept ({saves})");
    }
}
