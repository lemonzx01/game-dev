using FantasyWorld.Simulation;
using System.Collections.Immutable;
using static FantasyWorld.Simulation.SpeciesCatalog;

/// <summary>COL daughter towns: a town whose grounds are full sends unsettled couples to found a colony, with provisions moved from its stores.</summary>
internal static class COLTests
{
    private const long God = 7, Player = 8;
    private const int Day = 200;
    private static readonly WorldId W = new(1);

    // Two couples a colony, provisions of 10 food a person and 20 wood, a day's cooldown.
    private static readonly ColonyConfig On = new(Enabled: true, MinMembers: 5, Couples: 2, FoodPerSettler: 10, WoodCarried: 20, CooldownDays: 1);

    public static (string, Action)[] Cases =>
    [
        ("COL a full town sends two couples to the first good site with their share of its stores (food at most FoodPerSettler each); crops start at 0", Founding),
        ("COL no colony while a house site is free, a house is going up or every adult had a home at the last household pass; before the cooldown, below MinMembers, short of wood, alarmed, out of season, at MaxTowns, without a couple or when it would empty the town", Gates),
        ("COL settlers are unsettled adults paired by sex in id order; the housed, the pregnant, the young and the old stay; young children follow their mother, or their father when she is not in the town", Settlers),
        ("COL a site is walkable grass two radii from every town and ruin, with room for the plots and a house no other town can take, and water and a tree within a walk; no plot takes a town's centre, no town a plot", Sites),
        ("COL a parent sends its next colony after the cooldown; names continue the root town's line and fit a town name", NextColony),
        ("COL food, wood and coins are conserved across a founding and the days after", Ledger),
        ("COL a colonist on the road does not become the colony's guard", RoadGuard),
        ("COL a world saved while settlers walk to the colony continues identically; an animal a settler tamed stays with the parent; names read back the same", SaveLoad),
        ("COL a save with impossible colony state is refused", Corrupt),
        ("COL default options found no colony; colony options are checked (a town radius of 4 or more) and are part of the world's identity", Defaults),
        ("COL settlers asleep or walking to their bed when the colony is founded at midnight stay the night at the parent and set out on waking; the guard, awake, and one whose way to bed was not found yet go at once; a reload changes nothing", Bedtime),
        ("COL lean-year migration at midnight: a child walking to its bed goes to bed by its sleeping mother and follows her in the morning; a reload changes nothing", MigrantBedtime),
        ("COL a wolf tamed to the parent stays the parent's (K34: people outside its town still fear it): from the founding the settlers, its tamer among them, flee it or, when brave, kill it; it harms no one", ParentsWolf),
        ("COL a settler moved at midnight, asleep or on its way to bed, with a look round paused in the middle starts it again: what it passed over as its own town's it now fears", PausedScan),
        ("COL a site search does bounded work: a flood fill in its box cut to the map, site checks within a walk, path checks only to sites it reached, at most SiteChecksPerDay", BoundedWork),
        ("COL a full town walks its grounds for a house site once, not at every member's decision", OneWalk),
        ("COL a town's kept house site is the one a walk of its grounds finds, tick by tick: houses started, built and moved, terrain edits, a colony, reloads", KeptSite),
        ("COL a kept house site is dropped when a house is put on it or another town's plot takes it", KeptSiteTaken),
    ];

    private static void Check(bool ok, string message)
    {
        if (!ok) throw new Exception(message);
    }

    private static void Throws(Action action, string message)
    {
        try { action(); }
        catch (ArgumentException) { return; }
        throw new Exception(message);
    }

    // 48x24. West of x = 13 is mountain except Ashford's grounds (x 1-12, y 8-16): snow, so no house sites, no plots and no
    // food or wood within reach. East of it, grass inside the border, with a pool at (22,8) and a tree at (22,9).
    private static string[] Rows()
    {
        const int width = 48, height = 24;
        var rows = new string[height];
        for (int y = 0; y < height; y++)
        {
            var row = new char[width];
            for (int x = 0; x < width; x++)
                row[x] = x == 0 || y == 0 || x == width - 1 || y == height - 1 ? '^' : x >= 13 ? '.' : y is >= 8 and <= 16 ? '*' : '^';
            rows[y] = new string(row);
        }
        return Set(rows, 22, 8, '~');
    }

    private static string[] Set(string[] rows, int x, int y, char c)
    {
        rows[y] = rows[y][..x] + c + rows[y][(x + 1)..];
        return rows;
    }

    private static readonly ResourcePlacement[] WaterAndTree = [new(22, 8, ResourceKind.Water, 500), new(22, 9, ResourceKind.Wood, 50)];

    // Rows() with a second snowed-in valley at x 35-46 (Brook's, centre (40,12)) and a pool at (27,16) by a tree at (27,17).
    private static string[] TwinRows()
    {
        var rows = Rows();
        for (int y = 1; y <= 22; y++)
            for (int x = 35; x <= 46; x++)
                rows = Set(rows, x, y, y is >= 8 and <= 16 ? '*' : '^');
        return Set(rows, 27, 16, '~');
    }

    private static readonly ResourcePlacement[] TwinResources = [.. WaterAndTree, new(27, 16, ResourceKind.Water, 500), new(27, 17, ResourceKind.Wood, 50)];

    // Full stores are not harvested (R7), so food changes only by the colony rule and the test.
    private static readonly SettlementConfig Settled = SettlementConfig.Default with { Radius = 4, FarmPlots = 2, HouseCost = 20, FoodStockPerMember = 10 };

    private static SimulationWorld World(ColonyConfig colonies, string[]? rows = null, ResourcePlacement[]? resources = null,
        EconomyConfig? economy = null, CalendarConfig? calendar = null, ImmutableSortedDictionary<int, SpeciesDef>? species = null,
        string name = "Ashford", SettlementConfig? settlements = null, TradeConfig? trade = null, (int X, int Y)? at = null,
        Faction faction = Faction.Human, BodyConfig? body = null, EcologyConfig? ecology = null, MindConfig? mind = null)
    {
        var world = new SimulationWorld(new SimulationOptions
        {
            WorldId = W, Seed = 5, MapWidth = 48, MapHeight = 24, Map = MapOverride.FromRows(rows ?? Rows(), resources ?? WaterAndTree),
            Species = species ?? Default, Calendar = calendar ?? new CalendarConfig(Day, 7), Ecology = ecology ?? EcologyConfig.Default,
            Vitals = new VitalsConfig(0, 0, 0, 0, 0, 250_000, 100_000, 4),
            Mind = (mind ?? MindConfig.Default) with { FatiguePerTick = 0 },
            Settlements = settlements ?? Settled,
            Trade = trade ?? TradeConfig.Default,
            Economy = economy ?? EconomyConfig.Default,
            Colonies = colonies,
            Body = body ?? BodyConfig.Default,
            Grants = ImmutableSortedDictionary<long, AuthorityGrant>.Empty.Add(God, AuthorityGrant.God).Add(Player, AuthorityGrant.Possess),
        });
        var (x, y) = at ?? (8, 12);
        world.SubmitCommand(new FoundSettlementCommand(W, God, CommandModes.God, x, y, faction, name));
        world.Step();
        Check(world.ReadSettlements().Count == 1, "Ashford founded");
        return world;
    }

    private const Sex F = Sex.Female, M = Sex.Male;

    /// <summary>Adults in Ashford's grounds (or in the 3x3 block around a tile), women and men in turn unless given; in id order.</summary>
    private static List<long> Spawn(SimulationWorld w, int count, Sex[]? sexes = null, (int X, int Y)? near = null, int species = Human)
    {
        var before = w.LivePositionsForTest().Select(p => p.Id).ToHashSet();
        for (int i = 0; i < count; i++)
        {
            var (x, y) = near is { } n ? (n.X - 1 + i % 3, n.Y - 1 + i / 3) : (3 + i % 6, 11 + i / 6);
            w.SubmitCommand(new SpawnEntityCommand(W, God, CommandModes.God, x, y, species, sexes?[i] ?? (i % 2 == 0 ? F : M)));
        }
        w.Step();
        return w.LivePositionsForTest().Select(p => p.Id).Where(i => !before.Contains(i)).OrderBy(i => i).ToList();
    }

    /// <summary>Stocks Ashford, adds homeless adults and runs to the tick; true when Ashford has founded a colony.</summary>
    private static bool Colonised(SimulationWorld world, long tick, int people = 6, long food = 1000, long wood = 100, long coins = 120,
        (int X, int Y)? near = null)
    {
        world.SetStorageForTest(1, food, wood, coins);
        Spawn(world, people, near: near);
        RunTo(world, tick);
        return world.ReadSettlements().Any(t => t.ParentId == 1);
    }

    private static void RunTo(SimulationWorld w, long tick, List<WorldEvent>? seen = null)
    {
        while (w.LastCompletedTick < tick)
        {
            w.Step();
            if (seen is null) continue;
            while (true)
            {
                var page = w.ReadEvents(seen.Count > 0 ? seen[^1].EventSequence : 0, 256);
                Check(page.Status == PageStatus.Ok, "event page");
                if (page.Records.Length == 0) break;
                seen.AddRange(page.Records);
            }
        }
    }

    /// <summary>A god-founded town at (x, y) whose only member dies: a ruin.</summary>
    private static void Ruin(SimulationWorld w, int x, int y)
    {
        w.SubmitCommand(new FoundSettlementCommand(W, God, CommandModes.God, x, y, Faction.Human, "Ruin"));
        w.Step();
        w.SubmitCommand(new SpawnEntityCommand(W, God, CommandModes.God, x, y + 1, Human, F));
        w.Step();
        w.KillForTest(w.LivePositionsForTest().Single(p => (p.X, p.Y) == (x, y + 1)).Id);
        w.Step();
        Check(w.ReadSettlements()[^1].Abandoned, "a ruin");
    }

    private static SimulationWorld Reload(SimulationWorld w)
    {
        using var stream = new MemoryStream();
        w.Save(stream);
        stream.Position = 0;
        var copy = SimulationWorld.Load(stream);
        Check(copy.StateHash() == w.StateHash(), "same state after loading");
        return copy;
    }

    private static SettlementView Town(SimulationWorld w, int id) => w.ReadSettlements()[id - 1];

    private static int TownOf(SimulationWorld w, long id) => w.ReadEntityDetails(W, new EntityId(id))!.SettlementId;

    private static void Founding()
    {
        var world = World(On);
        world.SetStorageForTest(1, 1000, 100, 120);
        var people = Spawn(world, 6);
        var seen = new List<WorldEvent>();
        RunTo(world, 2 * Day - 1, seen);
        Check(world.ReadSettlements().Count == 1, "not before a day from Ashford's founding");
        RunTo(world, 2 * Day, seen);
        var towns = world.ReadSettlements();
        Check(towns.Count == 2, $"a colony on day 2 ({towns.Count})");
        var (home, colony) = (towns[0], towns[1]);
        Check((colony.X, colony.Y) == (16, 4) && colony.ParentId == 1 && colony.Faction == Faction.Human && colony.Name == "Ashford II",
            $"the first good site clockwise from north on the nearest ring, named for the line ({colony})");
        Check(people.Take(4).All(i => TownOf(world, i) == 2) && people.Skip(4).All(i => TownOf(world, i) == 1), "the first two couples by id leave");
        Check(colony.Population == 4 && home.Population == 2, "member counts follow");
        Check((colony.Food, colony.Wood, colony.Coins) == (40, 20, 80), $"provisions for four and their share of the treasury ({colony.Food}, {colony.Wood}, {colony.Coins})");
        Check((home.Food, home.Wood, home.Coins) == (960, 80, 40), $"all taken from Ashford ({home.Food}, {home.Wood}, {home.Coins})");
        Check(world.ReadFarmPlots(2) is { Count: 2 } plots && plots.All(p => p.Crop == 0), "the colony's crops start at 0");
        var founding = seen.Where(e => e.Tick == 2 * Day).ToList();
        Check(founding.Count(e => e.Kind == EventKinds.SettlementFounded && e.Target == 2 && e.Reason == (int)Faction.Human) == 1, "SettlementFounded as for any town");
        Check(founding.Count(e => e.Kind == EventKinds.ColonySupplied && e.Actor == 1 && e.Target == 2 && e.Reason == (int)ResourceKind.Food && e.Amount == 40) == 1
              && founding.Count(e => e.Kind == EventKinds.ColonySupplied && e.Actor == 1 && e.Target == 2 && e.Reason == (int)ResourceKind.Wood && e.Amount == 20) == 1,
            "the supplies are recorded");
        Check(founding.Count(e => e.Kind == EventKinds.ColonyFounded && e.Actor == 1 && e.Target == 2 && e.X == 16 && e.Y == 4 && e.Reason == 4 && e.Amount == 80) == 1,
            "ColonyFounded carries the people and the coins");
        Check(founding.Count(e => e.Kind == EventKinds.Migrated && e.Target == 2 && e.Reason == 1) == 4, "each settler's move is recorded");
        Check(world.ReadHistory(0, 100).Records.Count(e => e.Kind == EventKinds.ColonyFounded && e.Target == 2) == 1, "a durable milestone");
        RunTo(world, 4 * Day);
        foreach (long id in people.Take(4))
        {
            var at = world.PositionOf(id);
            Check(Math.Max(Math.Abs(at.X - 16), Math.Abs(at.Y - 4)) <= 4, $"settler {id} arrived ({at})");
        }

        // A poor town: four of six take their share of what there is, rounded down, and the rest stays, so those who stay keep
        // at least their share a head: 34 * 4 / 6 = 22.67 gives 22 food (12 stay) and 100 * 4 / 6 = 66.67 gives 66 coins (34 stay).
        var poor = World(On);
        Check(Colonised(poor, 2 * Day, food: 34, coins: 100), "a poor town founds a colony too");
        Check((Town(poor, 2).Food, Town(poor, 2).Coins) == (22, 66) && (Town(poor, 1).Food, Town(poor, 1).Coins) == (12, 34),
            $"the settlers' share is rounded down ({Town(poor, 2).Food} food and {Town(poor, 2).Coins} coins go, {Town(poor, 1).Food} and {Town(poor, 1).Coins} stay)");
    }

    private static void Gates()
    {
        Check(Colonised(World(On), 2 * Day), "the reference town founds a colony on day 2");
        // A free grass tile in the grounds, beyond the plots' reach, is a house site (no wood to build it, and none needed to settle).
        Check(!Colonised(World(On with { WoodCarried = 0 }, Set(Rows(), 11, 10, '.')), 2 * Day, wood: 0), "not while a house site is free");
        var bare = World(On with { WoodCarried = 0, FoodPerSettler = 0 });
        bare.SetStorageForTest(1, 1000, 0, 120);
        Spawn(bare, 6);
        var bareEvents = new List<WorldEvent>();
        RunTo(bare, 2 * Day, bareEvents);
        Check(bare.ReadSettlements().Count == 2 && !bareEvents.Any(e => e.Kind == EventKinds.ColonySupplied),
            "(the same town without the site does, and records no supplies it did not carry)");
        // A house going up on the last site: the people waiting for it stay (its builders cannot finish it in time here).
        var building = World(On with { WoodCarried = 0 }, Set(Rows(), 11, 10, '.'), settlements: Settled with { HouseLabourTicks = 100_000 });
        building.AddHouseForTest(1, 11, 10, built: false);
        Check(!Colonised(building, 2 * Day, wood: 0) && building.ReadHouses(1).Single() is { Built: false }, "not while a house is going up");
        var housed = World(On, Set(Set(Set(Rows(), 4, 9, '.'), 8, 8, '.'), 12, 9, '.'));
        foreach (var (x, y) in new[] { (4, 9), (8, 8), (12, 9) }) housed.AddHouseForTest(1, x, y);
        Check(!Colonised(housed, 2 * Day), "not while every adult has a home");
        // Homeless adults count once a household pass (every 50 ticks) has found no home for them. With 120-tick days, day 2
        // starts at tick 240 and the last pass ran at 200: people who came at tick 202 wait for the pass at 250, then day 3.
        var late = World(On, calendar: new CalendarConfig(120, 7));
        RunTo(late, 201);
        Check(!Colonised(late, 240), "not before a household pass has found no home for them");
        RunTo(late, 360);
        Check(late.ReadSettlements().Count == 2, "(after the pass, the next day it does)");

        var later = World(On with { CooldownDays = 3 });
        Check(!Colonised(later, 4 * Day - 1), "not before three days from the town's founding");
        RunTo(later, 4 * Day);
        Check(later.ReadSettlements().Count == 2, "on the first daily check after that");

        // One couple a colony, so someone stays either way and MinMembers alone decides.
        Check(!Colonised(World(On with { Couples = 1 }), 2 * Day, people: 4), "not below MinMembers");
        Check(Colonised(World(On with { Couples = 1 }), 2 * Day, people: 5), "(at MinMembers it does)");
        Check(!Colonised(World(On), 2 * Day, wood: 19), "not with less than WoodCarried");
        Check(Colonised(World(On), 2 * Day, wood: 20), "(with exactly that it does)");

        var alarmed = World(On);
        alarmed.HoldAlarmForTest(1, 2 * Day + 1);
        Check(!Colonised(alarmed, 2 * Day), "not while the town is alarmed");
        RunTo(alarmed, 3 * Day);
        Check(alarmed.ReadSettlements().Count == 2, "the next day, the alarm over");

        var seasons = World(On, calendar: new CalendarConfig(Day, 1)); // a day a season: day 2 autumn, day 3 winter, day 4 spring
        Check(!Colonised(seasons, 4 * Day - 1), "not in autumn or winter");
        RunTo(seasons, 4 * Day);
        Check(seasons.ReadSettlements().Count == 2, "in spring");
        var summer = World(On, calendar: new CalendarConfig(Day, 1)); // day 5 summer
        summer.HoldAlarmForTest(1, 4 * Day + 1);
        Check(!Colonised(summer, 5 * Day - 1), "(alarmed through the spring day)");
        RunTo(summer, 5 * Day);
        Check(summer.ReadSettlements().Count == 2, "in summer");

        Check(!Colonised(World(On with { MaxTowns = 1 }), 3 * Day), "not when MaxTowns towns are lived in");
        foreach (int max in new[] { 3, 4 })
        {
            var twins = World(On with { MaxTowns = max }, TwinRows(), TwinResources);
            twins.SubmitCommand(new FoundSettlementCommand(W, God, CommandModes.God, 40, 12, Faction.Human, "Brook"));
            twins.Step();
            twins.SetStorageForTest(2, 1000, 100, 120);
            Spawn(twins, 6, near: (40, 12));
            Check(Colonised(twins, 2 * Day) == true, "Ashford's colony");
            var names = twins.ReadSettlements().Select(t => t.Name).ToList();
            if (max == 3) Check(names.Count == 3, $"MaxTowns holds within a day: Brook waits ({string.Join(", ", names)})");
            else Check(names.Count == 4 && names[3] == "Brook II" && Town(twins, 4) is { X: 32, Y: 20 }, $"(with room for both, Brook founds too: {string.Join(", ", names)})");
        }
        var ruined = World(On with { MaxTowns = 2 }, economy: new EconomyConfig(AbandonEmptyTowns: true));
        Ruin(ruined, 20, 4);
        Check(Colonised(ruined, 2 * Day), "a ruin is not lived in: it does not count toward MaxTowns");
        var women = World(On);
        women.SetStorageForTest(1, 1000, 100, 120);
        Spawn(women, 5, [F, F, F, F, F]);
        RunTo(women, 2 * Day);
        Check(women.ReadSettlements().Count == 1 && women.LastColonyTickForTest(1) == 0,
            "not without a couple (and that is no attempt: the town tries again the next day)");

        // Two couples and the first woman's child would be everyone: the town would be empty.
        var small = World(On);
        small.SetStorageForTest(1, 1000, 100, 120);
        var four = Spawn(small, 4);
        small.SpawnChildForTest(4, 13, four[0]);
        RunTo(small, 2 * Day);
        Check(small.ReadSettlements().Count == 1 && Town(small, 1).Population == 5 && small.LastColonyTickForTest(1) == 0,
            "not when it would empty the town (and that is no attempt: no cooldown)");
        Spawn(small, 1, [M]);
        RunTo(small, 3 * Day);
        Check(small.ReadSettlements().Count == 2 && Town(small, 1).Population == 1, "one more man, who stays: the next day it does");
    }

    private static void Settlers()
    {
        var species = Default.SetItem(Human, Default[Human] with { MaturityTicks = 300 });
        var world = World(On with { Couples = 3, MinMembers = 7 }, Set(Rows(), 8, 8, '.'), species: species);
        world.SetStorageForTest(1, 1000, 100, 100);
        world.AddHouseForTest(1, 8, 8); // a0 and a1 move in at the first household pass
        var a = Spawn(world, 8);
        long daughter = world.SpawnChildForTest(8, 11, a[0], F); // grown by day 2, still in her parents' house
        long grownSon = world.SpawnChildForTest(5, 13, a[2], M); // grown by day 2 and homeless, a fourth unsettled man
        world.KillForTest(world.SpawnChildForTest(6, 13, a[6])); // a settler's child who died is not counted
        world.SetPregnantForTest(a[4], 100 * Day);
        RunTo(world, 2 * Day - 10);
        long baby = world.SpawnChildForTest(4, 13, a[2]);
        var seen = new List<WorldEvent>();
        RunTo(world, 2 * Day, seen);
        Check(world.ReadSettlements().Count == 2, "a colony");
        Check(TownOf(world, a[0]) == 1 && TownOf(world, a[1]) == 1, "the housed couple stays");
        Check(TownOf(world, a[4]) == 1, "the pregnant woman stays");
        Check(TownOf(world, daughter) == 2, "a grown daughter still living with her parents goes");
        Check(new[] { a[2], a[3], a[5], a[6], a[7] }.All(i => TownOf(world, i) == 2), "the other unsettled adults go: three couples");
        Check(TownOf(world, baby) == 2, "a young child goes with its mother");
        Check(TownOf(world, grownSon) == 1, "a grown son not picked stays, though his mother goes");
        Check(seen.Single(e => e.Kind == EventKinds.ColonyFounded).Reason == 7, "seven people moved");

        // A child who stays young takes a bed in its mother's first house in the colony (migration is off here).
        var family = World(On);
        family.SetStorageForTest(1, 1000, 100, 120);
        var c = Spawn(family, 6);
        RunTo(family, 2 * Day - 10);
        long child = family.SpawnChildForTest(4, 13, c[0]);
        RunTo(family, 2 * Day);
        Check(TownOf(family, child) == 2, "the child goes with its mother");
        // The child counts for the provisions: five of seven take 10 food each, and 120 * 5 / 7 = 85.71 gives 85 coins (35 stay).
        Check((Town(family, 2).Food, Town(family, 2).Coins) == (50, 85) && (Town(family, 1).Food, Town(family, 1).Coins) == (950, 35),
            $"and takes a share of the stores ({Town(family, 2).Food} food and {Town(family, 2).Coins} coins go, {Town(family, 1).Food} and {Town(family, 1).Coins} stay)");
        while (family.HouseIdOf(c[0]) == 0 && family.LastCompletedTick < 12 * Day) family.Step();
        Check(family.HouseIdOf(c[0]) > 0 && family.HouseIdOf(child) == family.HouseIdOf(c[0]),
            $"and joins her first house there ({family.HouseIdOf(child)} vs {family.HouseIdOf(c[0])})");

        var few = World(On with { Couples = 3, MinMembers = 7 });
        few.SetStorageForTest(1, 1000, 100, 100);
        var b = Spawn(few, 7, [F, F, F, M, F, F, F]);
        RunTo(few, 2 * Day);
        Check(b.Count(i => TownOf(few, i) == 2) == 2 && TownOf(few, b[0]) == 2 && TownOf(few, b[3]) == 2, "one man: one couple, with the first woman by id");

        // Someone a player possesses is not sent away.
        var held = World(On);
        held.SetStorageForTest(1, 1000, 100, 120);
        var h = Spawn(held, 6);
        held.SubmitCommand(new PossessCommand(W, Player, CommandModes.Player, h[0]));
        RunTo(held, 2 * Day);
        Check(TownOf(held, h[0]) == 1 && TownOf(held, h[2]) == 2 && TownOf(held, h[4]) == 2, "the possessed woman stays; the next two women go");

        // Nor a possessed child, though its mother goes.
        var heldChild = World(On);
        heldChild.SetStorageForTest(1, 1000, 100, 120);
        var k = Spawn(heldChild, 6);
        long kid = heldChild.SpawnChildForTest(4, 13, k[0]);
        heldChild.SubmitCommand(new PossessCommand(W, Player, CommandModes.Player, kid));
        RunTo(heldChild, 2 * Day);
        Check(TownOf(heldChild, k[0]) == 2 && TownOf(heldChild, kid) == 1, "a possessed child stays");

        // A young boy is no settler: one couple and her son go, the second woman stays.
        var boys = World(On);
        boys.SetStorageForTest(1, 1000, 100, 120);
        var d = Spawn(boys, 4, [F, F, M, F]);
        long son = boys.SpawnChildForTest(4, 13, d[0], M);
        RunTo(boys, 2 * Day);
        Check(TownOf(boys, d[0]) == 2 && TownOf(boys, d[2]) == 2 && TownOf(boys, son) == 2 && TownOf(boys, d[1]) == 1 && TownOf(boys, d[3]) == 1,
            "a boy does not count as a man");

        // A child goes with its father only when its mother is not in the town.
        var fathers = World(On);
        fathers.SetStorageForTest(1, 1000, 100, 120);
        var p = Spawn(fathers, 6); // p1 and p3 go with p0 and p2; p4 is pregnant and stays
        fathers.SetPregnantForTest(p[4], 100 * Day);
        long withMother = fathers.SpawnChildForTest(4, 13, p[4], father: p[1]);
        long widow = Spawn(fathers, 1, [F])[0];
        long orphan = fathers.SpawnChildForTest(5, 13, widow, father: p[3]);
        fathers.KillForTest(widow);
        RunTo(fathers, 2 * Day);
        Check(TownOf(fathers, p[1]) == 2 && TownOf(fathers, p[3]) == 2, "the fathers go");
        Check(TownOf(fathers, withMother) == 1, "a child whose mother stays stays with her");
        Check(TownOf(fathers, orphan) == 2, "a child whose mother is gone goes with its father");

        // The old stay: an old woman bears no children, and by id the oldest would go first. These people are grown at 100
        // ticks, old at 2,000 (four fifths of their 2,500) and dead at 2,500, and the cooldown holds the town until day 10
        // (tick 2,000): those who came on tick 2 are old by then, those who came on tick 1,001 are not.
        var ageing = Default.SetItem(Human, Default[Human] with { MaturityTicks = 100, LifespanTicks = 2500 });
        var exact = EcologyConfig.Default with { LifespanJitterPercent = 0 };
        var mixed = World(On with { Couples = 3, MinMembers = 7, CooldownDays = 9 }, species: ageing, ecology: exact);
        mixed.SetStorageForTest(1, 1000, 100, 120);
        var old = Spawn(mixed, 3, [F, F, M]);
        RunTo(mixed, 1000);
        var young = Spawn(mixed, 4, [F, F, M, M]);
        RunTo(mixed, 10 * Day - 1);
        Check(mixed.ReadSettlements().Count == 1 && old.All(i => mixed.StageOfForTest(i) == LifeStage.Elder)
              && young.All(i => mixed.StageOfForTest(i) == LifeStage.Adult), "three old and four young people, all unsettled, before the colony");
        var saved = Reload(mixed);
        RunTo(mixed, 10 * Day);
        Check(mixed.ReadSettlements().Count == 2 && young.All(i => TownOf(mixed, i) == 2), "the two young couples go, though the old come first by id");
        Check(old.All(i => TownOf(mixed, i) == 1) && Town(mixed, 2).Population == 4, "the old stay, women and men alike: they make no third couple");
        RunTo(saved, 10 * Day);
        Check(saved.StateHash() == mixed.StateHash(), "a world saved the tick before sends the same settlers");

        // A town whose unsettled people are all old founds no colony, and that is no attempt: the day after a young couple
        // has come, it sends them.
        var grey = World(On with { CooldownDays = 9 }, species: ageing, ecology: exact);
        grey.SetStorageForTest(1, 1000, 100, 120);
        var six = Spawn(grey, 6);
        RunTo(grey, 10 * Day);
        Check(six.All(i => grey.StageOfForTest(i) == LifeStage.Elder) && grey.ReadSettlements().Count == 1 && grey.LastColonyTickForTest(1) == 0,
            "three old couples found no colony (and that is no attempt: no cooldown)");
        var pair = Spawn(grey, 2);
        RunTo(grey, 11 * Day);
        Check(grey.ReadSettlements().Count == 2 && pair.All(i => TownOf(grey, i) == 2) && six.All(i => TownOf(grey, i) == 1),
            "a young couple who came the day before goes; the old stay");

        // People who do not age (a lifespan of 0, so no children either) have no life stages and are never old: they go as
        // before.
        var ageless = World(On, species: Default.SetItem(Human, Default[Human] with { LifespanTicks = 0, LitterSize = 0 }));
        ageless.SetStorageForTest(1, 1000, 100, 120);
        var timeless = Spawn(ageless, 6);
        RunTo(ageless, 2 * Day);
        Check(timeless.All(i => ageless.StageOfForTest(i) == LifeStage.None) && ageless.ReadSettlements().Count == 2
              && timeless.Take(4).All(i => TownOf(ageless, i) == 2), "two couples of people who do not age go");
    }

    private static void Sites()
    {
        (int X, int Y)? Site(string[]? rows = null, ResourcePlacement[]? resources = null, Action<SimulationWorld>? setup = null)
        {
            var world = World(On, rows, resources, economy: new EconomyConfig(AbandonEmptyTowns: true));
            setup?.Invoke(world);
            bool founded = Colonised(world, 2 * Day);
            Check(founded || world.LastColonyTickForTest(1) == 2 * Day, "a fruitless search counts for the cooldown");
            var colony = world.ReadSettlements().FirstOrDefault(t => t.ParentId == 1);
            return colony is null ? null : (colony.X, colony.Y);
        }
        Check(Site() == (16, 4), "the first good site: the nearest ring, north-east");
        Check(Site(Set(Rows(), 16, 4, 'T')) == (16, 8), "a site is grass");
        var column = Rows();
        for (int y = 1; y <= 22; y++) column = Set(column, 16, y, 'T');
        Check(Site(column) == (18, 2), "the middle ring when the nearest has none ((13,2) has no tree within a walk)");
        for (int y = 1; y <= 22; y++) column = Set(column, 18, y, 'T');
        Check(Site(column) == (20, 6), "the outer ring when the middle has none");
        // A ruin at (20,4) is closer than two radii to the north-east and east-north-east sites; the east site (16,12) is not.
        Check(Site(setup: w => Ruin(w, 20, 4)) == (16, 12), "a ruin keeps its distance like a town");
        var forest = Rows();
        for (int y = 1; y <= 6; y++)
            for (int x = 13; x <= 20; x++)
                if ((x, y) != (16, 4)) forest = Set(forest, x, y, 'T');
        Check(Site(forest) == (16, 8), "a site needs room for its farm plots");
        // (Its one plot tile is (16,7); a house tile two tiles out on the diagonal, four by Manhattan, is no plot tile.)
        Check(Site(Set(forest, 18, 6, '.')) == (16, 8), "(a house tile in reach does not make up for it)");
        // A clearing round (16,4) has room for plots but no house site (two tiles out, within the radius): the settlers would
        // never have a home there.
        var clearing = Rows();
        for (int y = 1; y <= 8; y++)
            for (int x = 13; x <= 20; x++)
                if (Math.Max(Math.Abs(x - 16), Math.Abs(y - 4)) > 1) clearing = Set(clearing, x, y, 'T');
        Check(Site(clearing) == (16, 12), "a site needs room for a house");
        // Nor is the house on the colony's own plots: within four tiles of (16,4) only (17,4) and (18,4) are grass, and both
        // would be farmed. Nor three tiles out at radius 4, where a house of a town founded later (two radii away) could stand
        // first or beside it: only a tile closer than 2R - min(R, PerceptionRadius) - 1 = 3 is the settlers' for good.
        static string[] Strip()
        {
            var rows = Rows();
            for (int y = 1; y <= 8; y++)
                for (int x = 13; x <= 20; x++)
                    if ((x, y) is not ((16, 4) or (17, 4) or (18, 4))) rows = Set(rows, x, y, 'T');
            return rows;
        }
        Check(Site(Strip()) == (16, 12), "a house site is not on the colony's own plots");
        Check(Site(Set(Strip(), 19, 4, '.')) == (16, 12), "nor where another town's house could come first");
        Check(Site(Set(Strip(), 16, 7, '.')) == (16, 12), "(nor three tiles out the other way)");
        Check(Site(Set(Strip(), 18, 6, '.')) == (16, 4), "(two tiles out, beyond the plots, is the settlers' own)");

        // At the realism radius (10, above PerceptionRadius 8) FindHouseSite walks 8 tiles, and so does the site check: a site
        // whose only house tile is 9 tiles out would never get a house. Snow everywhere east but the first ring point east of
        // Ashford (6,12), its two plots, that tile, and a pool and a tree.
        static SimulationWorld Snowfield(int radius, int house)
        {
            int sx = 6 + 2 * radius;
            var rows = Rows();
            for (int y = 1; y <= 22; y++)
                for (int x = 13; x <= 46; x++) rows = Set(rows, x, y, '*');
            foreach (var (x, y) in new[] { (sx, 12), (sx, 11), (sx + 1, 12), (sx + house, 12) }) rows = Set(rows, x, y, '.');
            return World(On, Set(rows, sx + 2, 14, '~'), [new(sx + 2, 14, ResourceKind.Water, 500), new(sx + 2, 15, ResourceKind.Wood, 50)],
                settlements: Settled with { Radius = radius }, at: (6, 12));
        }
        var eight = Snowfield(10, 8);
        Check(Colonised(eight, 2 * Day) && Town(eight, 2) is { X: 26, Y: 12 }, "radius 10: a house tile eight tiles out counts");
        RunTo(eight, 20 * Day);
        Check(eight.ReadHouses(2).Count == 1, "(and the colony starts its house there)");
        Check(!Colonised(Snowfield(10, 9), 2 * Day), "one nine tiles out does not: FindHouseSite would never reach it");
        // At radius 9 too: another town's houses stand within 8 of a centre 18 or more away, so a tile 8 out is the settlers'.
        var nine = Snowfield(9, 8);
        Check(Colonised(nine, 2 * Day) && Town(nine, 2) is { X: 24, Y: 12 }, "radius 9: a house tile eight tiles out counts");

        // Two parents eight tiles apart, each with a first site eight tiles north: (20,6), four tiles from both sites, is the only
        // house site either would have, and the colony that built there first would leave the other homeless for good. Neither
        // is founded. With a house site of its own two tiles out, each is, and each builds there.
        static SimulationWorld Twins(params (int X, int Y)[] houses)
        {
            var rows = Rows();
            for (int y = 1; y <= 22; y++)
                for (int x = 1; x <= 46; x++) rows = Set(rows, x, y, x is >= 11 and <= 29 && y <= 19 ? '*' : '^');
            foreach (var (x, y) in new[] { (16, 6), (16, 5), (15, 6), (20, 6), (24, 6), (24, 5), (23, 6), (21, 2) }.Concat(houses))
                rows = Set(rows, x, y, '.');
            var w = World(On, Set(rows, 20, 2, '~'), [new(20, 2, ResourceKind.Water, 500), new(21, 2, ResourceKind.Wood, 50)], at: (16, 14));
            w.SubmitCommand(new FoundSettlementCommand(W, God, CommandModes.God, 24, 14, Faction.Human, "Brook"));
            w.Step();
            w.SetStorageForTest(2, 1000, 100, 120);
            Spawn(w, 6, near: (24, 14));
            _ = Colonised(w, 2 * Day, near: (16, 14)); // stocks Ashford, adds its people and runs to day 2
            return w;
        }
        Check(Twins().ReadSettlements().Count == 2, "no colony on a house site another town can take");
        var twins = Twins((18, 6), (22, 6));
        Check(twins.ReadSettlements().Skip(2).Select(t => (t.X, t.Y)).SequenceEqual([(16, 6), (24, 6)]), "a house site of its own each");
        RunTo(twins, 20 * Day);
        // Only the first house is the settlers' for good: a second house may take (20,6) (here Ashford II's does).
        Check(twins.ReadHouses(3).Any(h => (h.X, h.Y) == (18, 6)) && twins.ReadHouses(4).Any(h => (h.X, h.Y) == (22, 6)),
            "(and each builds its first house there)");

        Check(Site(resources: [new(22, 9, ResourceKind.Wood, 50)]) is null, "no site without water within a walk");
        Check(Site(Set(Rows(), 40, 12, '~'), [new(40, 12, ResourceKind.Water, 500), new(22, 9, ResourceKind.Wood, 50)]) is null,
            "(water beyond a walk does not count)");
        Check(Site(Set(Set(Rows(), 22, 8, '.'), 26, 4, '~'), [new(26, 4, ResourceKind.Water, 500), new(22, 9, ResourceKind.Wood, 50)]) == (18, 2),
            "(water nine tiles from (16,4) does not count: (18,2) has it seven out)");
        Check(Site(resources: [new(22, 8, ResourceKind.Water, 0), new(22, 9, ResourceKind.Wood, 50)]) is null, "(nor a dry pool)");
        Check(Site(resources: [new(22, 8, ResourceKind.Water, 500)]) is null, "no site without a tree within a walk");
        Check(Site(resources: [new(22, 8, ResourceKind.Water, 500), new(22, 9, ResourceKind.Wood, 0)]) is null, "(nor a felled tree)");
        Check(Site(resources: [new(22, 8, ResourceKind.Water, 500), new(40, 12, ResourceKind.Wood, 50)]) is null,
            "(a tree beyond a walk does not count)");
        var wall = Rows();
        for (int y = 1; y <= 22; y++) wall = Set(wall, 13, y, '^');
        Check(Site(wall) is null, "no site that cannot be walked to");

        // No plot takes a town's centre. At radius 1 (colonies need 2, gods do not) a town two tiles away is within a plot's
        // reach: Brook at (21,10), boxed in by snow, would have farmed Ashford's centre (20,12), and the save was refused.
        var boxed = Rows();
        for (int y = 7; y <= 13; y++)
            for (int x = 18; x <= 24; x++)
                if (Math.Abs(x - 21) + Math.Abs(y - 10) <= 3 && (x, y) is not ((21, 10) or (20, 12) or (24, 10) or (22, 8) or (22, 9)))
                    boxed = Set(boxed, x, y, '*'); // the pool and the tree stay
        var near = World(ColonyConfig.Default, boxed, settlements: Settled with { Radius = 1 }, at: (20, 12));
        near.SubmitCommand(new FoundSettlementCommand(W, God, CommandModes.God, 21, 10, Faction.Human, "Brook"));
        near.Step();
        var centres = near.ReadSettlements().Select(t => (t.X, t.Y)).ToList();
        Check(centres.Count == 2 && near.ReadFarmPlots(2).Select(t => (t.X, t.Y)).SequenceEqual([(24, 10)]),
            $"Brook farms (24,10) only ({string.Join(" ", near.ReadFarmPlots(2).Select(t => (t.X, t.Y)))})");
        Check(!near.ReadFarmPlots(1).Concat(near.ReadFarmPlots(2)).Any(t => centres.Contains((t.X, t.Y))), "no plot on a centre");
        Reload(near);
        var ruined = World(ColonyConfig.Default, boxed, economy: new EconomyConfig(AbandonEmptyTowns: true), settlements: Settled with { Radius = 1 });
        Ruin(ruined, 20, 12);
        ruined.SubmitCommand(new FoundSettlementCommand(W, God, CommandModes.God, 21, 10, Faction.Human, "Brook"));
        ruined.Step();
        Check(ruined.ReadSettlements().Count == 3 && ruined.ReadFarmPlots(3).Select(t => (t.X, t.Y)).SequenceEqual([(24, 10)]),
            $"nor on a ruin's centre ({string.Join(" ", ruined.ReadFarmPlots(3).Select(t => (t.X, t.Y)))})");
        Reload(ruined);
        // Nor a centre on a plot: at radius 1 Ashford (20,12) on open grass farms (20,10), two radii out.
        var farmed = World(ColonyConfig.Default, settlements: Settled with { Radius = 1, FarmPlots = 6 }, at: (20, 12));
        Check(farmed.ReadFarmPlots(1).Any(t => (t.X, t.Y) == (20, 10)), "Ashford farms (20,10)");
        var seen = new List<WorldEvent>();
        farmed.SubmitCommand(new FoundSettlementCommand(W, God, CommandModes.God, 20, 10, Faction.Human, "Brook"));
        RunTo(farmed, farmed.LastCompletedTick + 1, seen);
        Check(farmed.ReadSettlements().Count == 1
            && seen.Any(e => e.Kind == EventKinds.CommandRejected && (CommandReason)e.Reason == CommandReason.Occupied),
            "no town on a farm plot (rejected: the tile is occupied)");
        Reload(farmed);
    }

    private static void NextColony()
    {
        var world = World(On with { CooldownDays = 2 });
        world.SetStorageForTest(1, 1000, 100, 100);
        Spawn(world, 10);
        RunTo(world, 3 * Day);
        Check(world.ReadSettlements().Count == 2, "the first colony on day 3");
        Check(world.ColonyNameForTest(2) == "Ashford III", $"a colony's own colony would continue the root town's line ({world.ColonyNameForTest(2)})");
        RunTo(world, 5 * Day - 1);
        Check(world.ReadSettlements().Count == 2, "none before two days have passed");
        RunTo(world, 5 * Day);
        var towns = world.ReadSettlements();
        Check(towns.Count == 3 && towns[2].ParentId == 1 && (towns[2].X, towns[2].Y) == (16, 12), "the next on day 5, two radii from both");
        Check(towns[1].Name == "Ashford II" && towns[2].Name == "Ashford III", $"the line counts on ({towns[1].Name}, {towns[2].Name})");
        Check(towns.Sum(t => t.Coins) == 100, "coins only move between the towns");
        Check(world.ColonyNameForTest(1) == "Ashford IV", $"and on ({world.ColonyNameForTest(1)})");
        // A line can outgrow MaxTowns, since its ruins count.
        var numerals = new[] { 1, 2, 3, 4, 5, 6, 8, 9, 10, 14, 19, 40, 44, 49, 64, 90, 99, 400, 444, 900, 1994, 3999 }.Select(SimulationWorld.RomanForTest);
        Check(string.Join(" ", numerals) == "I II III IV V VI VIII IX X XIV XIX XL XLIV XLIX LXIV XC XCIX CD CDXLIV CM MCMXCIV MMMCMXCIX",
            $"Roman numerals ({string.Join(" ", numerals)})");

        string longName = new('A', 32);
        var named = World(On, name: longName);
        Check(Colonised(named, 2 * Day) && named.ReadSettlements()[1].Name == new string('A', 29) + " II", "cut to a town name's 32 characters");
        foreach (string tail in new[] { "\U0001F600BC", " BCD" })
        {
            var cut = World(On, name: new string('A', 28) + tail);
            Check(cut.ColonyNameForTest(1) == new string('A', 28) + " II", $"a cut keeps whole characters and no trailing space ({cut.ColonyNameForTest(1)})");
        }
    }

    private static void Ledger()
    {
        var world = World(On);
        var seen = new List<WorldEvent>();
        world.SetStorageForTest(1, 1000, 100, 120);
        Spawn(world, 6);
        RunTo(world, 6 * Day, seen);
        Check(seen.Any(e => e.Kind == EventKinds.ColonyFounded), "a colony");
        Check(seen.Any(e => e.Kind == EventKinds.Harvested && e.Target == 2) && seen.Any(e => e.Kind == EventKinds.HouseStarted && e.Target == 2),
            "the colony farms and builds");
        foreach (var town in world.ReadSettlements())
        {
            long Sum(int kind, Func<WorldEvent, bool> match) => seen.Where(e => e.Kind == kind && match(e)).Sum(e => e.Amount);
            long Moved(ResourceKind kind) =>
                Sum(EventKinds.Deposited, e => e.Target == town.Id && e.Reason == (int)kind)
                - Sum(EventKinds.TradeLoaded, e => e.Target == town.Id && e.Reason == (int)kind)
                + Sum(EventKinds.TradeSold, e => e.Target == town.Id && e.Reason == (int)kind)
                + Sum(EventKinds.ColonySupplied, e => e.Target == town.Id && e.Reason == (int)kind)
                - Sum(EventKinds.ColonySupplied, e => e.Actor == town.Id && e.Reason == (int)kind);
            bool parent = town.Id == 1;
            Check(town.Food == (parent ? 1000 : 0) + Moved(ResourceKind.Food), $"{town.Name}: food {town.Food} follows its events");
            Check(town.Wood == (parent ? 100 : 0) + Moved(ResourceKind.Wood) - Sum(EventKinds.HouseStarted, e => e.Target == town.Id),
                $"{town.Name}: wood {town.Wood} follows its events");
            long coins = (parent ? 120 : 0) + Sum(EventKinds.TradePaid, e => e.Target == town.Id) - Sum(EventKinds.TradePaid, e => e.Actor == town.Id)
                + Sum(EventKinds.ColonyFounded, e => e.Target == town.Id) - Sum(EventKinds.ColonyFounded, e => e.Actor == town.Id);
            Check(town.Coins == coins, $"{town.Name}: coins {town.Coins} follow their events ({coins})");
        }
    }

    private static void RoadGuard()
    {
        var world = World(On);
        world.SetStorageForTest(1, 1000, 100, 120);
        var settlers = Spawn(world, 6).Take(4).ToList();
        RunTo(world, 2 * Day);
        Check(Town(world, 2).Population == 4, "four settlers");
        for (long t = 2 * Day + 1; t <= 2 * Day + 16; t++)
        {
            RunTo(world, t);
            bool allAway = settlers.All(i => world.PositionOf(i) is var p && Math.Max(Math.Abs(p.X - 16), Math.Abs(p.Y - 4)) > 4);
            if (allAway) Check(Town(world, 2).Guards == 0, $"nobody guards the colony from the road (t{t})");
        }
        RunTo(world, 4 * Day);
        Check(Town(world, 2).Guards == 1, "one guards it once there");
    }

    private static void SaveLoad()
    {
        var world = World(On);
        world.SetStorageForTest(1, 1000, 100, 120);
        var people = Spawn(world, 6);
        // R5's rule with colonies: a deer tamed by a settler stays with the parent (the save accepts its feeder elsewhere).
        world.SubmitCommand(new SpawnEntityCommand(W, God, CommandModes.God, 5, 13, Deer, F));
        world.Step();
        long deer = world.LivePositionsForTest().Select(t => t.Id).Max();
        world.SetAdventureForTest(deer, tamedTo: 1, tamerId: people[0]);
        world.SetTrustForTest(deer, people[0], Default[Deer].TameTrust);
        RunTo(world, 2 * Day);
        Check(world.ReadSettlements().Count == 2 && TownOf(world, people[0]) == 2, "a colony, with the deer's tamer");
        Check(world.ReadAdventure(W, new EntityId(deer))!.TamedTo == 1, "the deer stays with Ashford");
        var copy = Reload(world);
        Check(copy.ReadSettlements().SequenceEqual(world.ReadSettlements()), "towns, parents and stores kept");
        RunTo(world, 2 * Day + 15);
        RunTo(copy, 2 * Day + 15);
        Check(copy.StateHash() == world.StateHash(), "identical while the settlers walk");
        var again = Reload(world);
        foreach (var w in new[] { world, copy, again }) RunTo(w, 5 * Day);
        Check(copy.StateHash() == world.StateHash() && again.StateHash() == world.StateHash(), "identical days later");

        // As in the realism preset: bodies sleep, and a colony is founded at midnight. Settlers asleep then (all but Ashford's
        // guard, who keeps watch and leaves at once) sleep on in Ashford and set out when they wake, and a save taken that night
        // continues identically. Ashford is a demon town here, and so is its colony: demons follow the same rule.
        var night = World(On, faction: Faction.Demon, body: BodyConfig.Realistic);
        night.SetStorageForTest(1, 1000, 100, 120);
        var demons = Spawn(night, 6, species: Demon).Take(4).ToList();
        RunTo(night, 2 * Day - 1);
        var asleep = demons.Where(night.IsAsleepForTest).ToList();
        RunTo(night, 2 * Day);
        Check(Town(night, 2) is { ParentId: 1, Faction: Faction.Demon } && demons.All(i => TownOf(night, i) == 2), "a demon town's colony is a demon town");
        Check(asleep.Count == 3 && asleep.All(night.IsAsleepForTest), "settlers asleep at the founding sleep on");
        var nightCopy = Reload(night);
        foreach (var w in new[] { night, nightCopy }) RunTo(w, 3 * Day);
        Check(nightCopy.StateHash() == night.StateHash(), "identical after they woke and walked");
        Check(demons.All(i => night.PositionOf(i) is var at && Math.Max(Math.Abs(at.X - 16), Math.Abs(at.Y - 4)) <= 4), "and they are in the colony the next night");

        // A name a save cannot hold exactly (a lone surrogate reads back as U+FFFD) is kept as the save will read it, so a
        // colony founded after a reload has the same name as one founded without it.
        var odd = World(On, name: "Ashford\uD800");
        Check(odd.ReadSettlements()[0].Name == "Ashford\uFFFD", $"kept as read back ({odd.ReadSettlements()[0].Name})");
        odd.SetStorageForTest(1, 1000, 100, 120);
        Spawn(odd, 6);
        RunTo(odd, 2 * Day - 5);
        var oddCopy = Reload(odd);
        RunTo(odd, 2 * Day);
        RunTo(oddCopy, 2 * Day);
        Check(odd.ReadSettlements().Count == 2 && oddCopy.ReadSettlements()[1].Name == odd.ReadSettlements()[1].Name
            && oddCopy.StateHash() == odd.StateHash(), $"the same colony after a reload ({odd.ReadSettlements()[^1].Name})");
    }

    private static void Corrupt()
    {
        static void Refused(SimulationWorld w, string message)
        {
            using var stream = new MemoryStream();
            w.Save(stream);
            stream.Position = 0;
            try { SimulationWorld.Load(stream); }
            catch (SaveFormatException e) when (e.InnerException is InvalidDataException { Message: "Settlement colony state invalid." }) { return; }
            throw new Exception(message);
        }
        SimulationWorld Two(ColonyConfig colonies, Faction faction = Faction.Human)
        {
            var w = World(colonies);
            w.SubmitCommand(new FoundSettlementCommand(W, God, CommandModes.God, 20, 4, faction, "Brook"));
            w.Step();
            Check(w.ReadSettlements().Count == 2, "a second town");
            return w;
        }
        // The valid state is one the rule itself leaves: Ashford, founded in tick 1, founds a colony on day 3 and one on day 5.
        // Each bad save is a copy of it with one thing changed.
        var real = World(On with { CooldownDays = 2 }, economy: new EconomyConfig(AbandonEmptyTowns: true));
        real.SetStorageForTest(1, 1000, 100, 100);
        Spawn(real, 10);
        RunTo(real, 5 * Day);
        Check(real.ReadSettlements().Select(t => (t.ParentId, t.FoundedTick)).SequenceEqual([(0, 1L), (1, 3L * Day), (1, 5L * Day)])
            && real.LastColonyTickForTest(1) == 5 * Day && real.LastColonyTickForTest(2) == 0 && real.LastColonyTickForTest(3) == 0,
            "Ashford's last try is its second colony's founding; a colony starts with no try of its own");
        foreach (var (town, parent, last, why) in new[]
        {
            (2, -1, 0L, "a negative parent"), (2, 2, 0L, "itself as parent"), (1, 2, 0L, "a later town as parent"),
            (2, 1, -1L, "a negative colony tick"), (2, 1, 1_000_000L, "a colony tick after the save"),
            (2, 1, 3L * Day, "a try in the town's founding tick"), (2, 1, 10L, "a try before the town's founding"),
            (1, 0, 5L * Day - 1, "a parent whose last try was before its colony's founding"), (1, 0, 0L, "a parent that never tried"),
        })
        {
            var w = Reload(real);
            w.SetColonyStateForTest(town, parent, last);
            Refused(w, why);
        }
        // A parent may die out in the tick of a founding: here a test kills Ashford's last people before the next tick.
        var emptied = Reload(real);
        foreach (long stayer in emptied.LivePositionsForTest().Select(p => p.Id).Where(i => TownOf(emptied, i) == 1).ToList())
            emptied.KillForTest(stayer);
        Check(Town(emptied, 1).Abandoned && Town(emptied, 3).FoundedTick == emptied.LastCompletedTick,
            "Ashford a ruin in the tick it founded its second colony");
        Reload(emptied);
        // A ruin sends no settlers: this one is abandoned two ticks before Brook is founded.
        var ruined = World(On, economy: new EconomyConfig(AbandonEmptyTowns: true));
        Ruin(ruined, 20, 4);
        ruined.SubmitCommand(new FoundSettlementCommand(W, God, CommandModes.God, 30, 4, Faction.Human, "Brook"));
        ruined.Step();
        Check(Town(ruined, 3).FoundedTick == ruined.LastCompletedTick, "Brook founded after the ruin");
        ruined.SetColonyStateForTest(2, 0, ruined.LastCompletedTick);
        ruined.SetColonyStateForTest(3, 2, 0);
        Refused(ruined, "a parent that was a ruin before its colony's founding");
        // Towns founded in one tick: neither is the other's colony.
        var twins = World(On);
        foreach (var (x, name) in new[] { (20, "Brook"), (30, "Cinder") })
            twins.SubmitCommand(new FoundSettlementCommand(W, God, CommandModes.God, x, 4, Faction.Human, name));
        RunTo(twins, 3);
        Check(Town(twins, 2).FoundedTick == 2 && Town(twins, 3).FoundedTick == 2, "two towns founded in tick 2");
        twins.SetColonyStateForTest(2, 0, 3);
        twins.SetColonyStateForTest(3, 2, 0);
        Refused(twins, "a parent founded in its colony's founding tick");
        // A founding tick is checked in every world, colonies or not: Brook has no colony state, and the save is of tick 2.
        foreach (var colonies in new[] { On, ColonyConfig.Default })
            foreach (var (founded, why) in new[] { (0L, "a town founded before the first tick"), (3L, "a town founded after the save") })
            {
                var w = Two(colonies);
                w.SetColonyStateForTest(2, 0, 0, founded);
                Refused(w, why);
            }
        var off = Two(ColonyConfig.Default);
        off.SetColonyStateForTest(2, 1, 0);
        Refused(off, "a parent while colonies are off");
        // A try a tick after Ashford's founding, so the order holds and only the switch refuses it.
        off = Two(ColonyConfig.Default);
        off.SetColonyStateForTest(1, 0, off.LastCompletedTick);
        Refused(off, "a colony tick while colonies are off");
        // Ashford's try is in Brook's founding tick, so the order holds and only the faction is wrong.
        var demons = Two(On, Faction.Demon);
        demons.SetColonyStateForTest(1, 0, demons.LastCompletedTick);
        demons.SetColonyStateForTest(2, 1, 0);
        Refused(demons, "a colony of another faction");
    }

    private static void Defaults()
    {
        Check(!Colonised(World(ColonyConfig.Default), 4 * Day), "Default options found no colony");
        Check(!Colonised(World(On with { Enabled = false }), 4 * Day), "nor do the test's options switched off (every other gate open)");
        Throws(() => World(On, settlements: Settled with { Radius = 3 }), "colonies need a town radius of 4 (every test world has 4)");
        Check(!new SimulationOptions { WorldId = W }.Colonies.Enabled && Realism.Apply(new SimulationOptions { WorldId = W }).Colonies.Enabled,
            "off by default, on in the realism preset");
        Throws(() => new SimulationWorld(new SimulationOptions { WorldId = W, MapWidth = 16, MapHeight = 16, Colonies = On }), "colonies need houses");
        Throws(() => new SimulationWorld(new SimulationOptions
        {
            WorldId = W, MapWidth = 16, MapHeight = 16, Settlements = SettlementConfig.Default with { HouseCost = 20 },
            Colonies = On with { MinMembers = 4 },
        }), "a parent needs more members than two couples");

        var house = SettlementConfig.Default with { HouseCost = 20 };
        SimulationWorld Make(ColonyConfig c) => new(new SimulationOptions { WorldId = W, MapWidth = 16, MapHeight = 16, Settlements = house, Colonies = c });
        foreach (var bad in new[]
        {
            On with { Couples = 0 }, On with { Couples = 33, MinMembers = 67 }, On with { CooldownDays = 0 }, On with { MaxTowns = 0 },
            On with { MaxTowns = 65 }, On with { SiteChecksPerDay = 0 }, On with { SiteChecksPerDay = 49 }, On with { FoodPerSettler = -1 },
            On with { WoodCarried = -1 }, ColonyConfig.Default with { Couples = 0 },
        })
            Throws(() => Make(bad), $"{bad} is refused");
        foreach (var good in new[] { On with { Couples = 32, MinMembers = 65 }, On with { MaxTowns = 64, SiteChecksPerDay = 48 }, On with { FoodPerSettler = 0, WoodCarried = 0 } })
            Make(good);
        string hash = Make(On).StateHash();
        foreach (var other in new[]
        {
            On with { Enabled = false }, On with { MinMembers = 6 }, On with { Couples = 1 }, On with { FoodPerSettler = 11 },
            On with { WoodCarried = 21 }, On with { CooldownDays = 2 }, On with { MaxTowns = 9 }, On with { SiteChecksPerDay = 4 },
        })
            Check(Make(other).StateHash() != hash, $"{other} is part of the world's identity");
    }

    private const int Night = 2400; // a real day, so that people sleep (bodies on)

    private static bool AsleepAt(SimulationWorld w, long id, int x, int y) => w.IsAsleepForTest(id) && w.PositionOf(id) == (x, y);

    private static bool InGrounds(SimulationWorld w, long id, int x, int y) =>
        w.PositionOf(id) is var p && Math.Max(Math.Abs(p.X - x), Math.Abs(p.Y - y)) <= Settled.Radius;

    // Bodies on, days of 2400 ticks: the colony is founded while Ashford sleeps at its centre (8,12), no one housed.
    private static void Bedtime()
    {
        var world = World(On, calendar: new CalendarConfig(Night, 7), body: BodyConfig.Realistic);
        world.SetStorageForTest(1, 1000, 100, 120);
        var ids = Spawn(world, 6);
        long walker = ids[0], guard = ids[1], sleeper = ids[2];
        RunTo(world, 2 * Night - 3);
        Check(ids.Where(i => i != guard).All(i => AsleepAt(world, i, 8, 12)), "Ashford sleeps at its centre");
        Check(world.ReadEntityDetails(W, new EntityId(guard))!.Job == Job.Guard && world.ActionOf(guard) != ActionKind.Sleep, "its guard keeps watch");
        world.MoveForTest(walker, 17, 12); // awake, nine tiles from its bed
        RunTo(world, 2 * Night - 1);
        Check(world.ActionOf(walker) == ActionKind.Sleep && !world.IsAsleepForTest(walker) && world.PendingPathRequests == 0,
            $"a tick before midnight it is walking to its bed ({world.ActionOf(walker)})");
        RunTo(world, 2 * Night);
        Check(world.ReadSettlements().Count == 2 && ids.Take(4).All(i => TownOf(world, i) == 2), "the colony is founded with the four");
        var copy = Reload(world);
        foreach (var w in new[] { world, copy }) RunTo(w, 2 * Night + 60);
        Check(AsleepAt(world, walker, 8, 12), $"the one walking to bed goes to bed where it was going, in Ashford ({world.ActionOf(walker)} at {world.PositionOf(walker)})");
        Check(AsleepAt(world, sleeper, 8, 12), $"the sleeper sleeps on ({world.ActionOf(sleeper)} at {world.PositionOf(sleeper)})");
        Check(InGrounds(world, guard, 16, 4) && !world.IsAsleepForTest(guard),
            $"the guard, awake at the founding, walks over at once ({world.ActionOf(guard)} at {world.PositionOf(guard)})");
        Check(copy.StateHash() == world.StateHash(), "identical in the night after a reload at the founding");
        foreach (var w in new[] { world, copy }) RunTo(w, 2 * Night + 498);
        Check(AsleepAt(world, walker, 8, 12) && AsleepAt(world, sleeper, 8, 12), "they sleep in Ashford until the morning");
        foreach (var w in new[] { world, copy }) RunTo(w, 2 * Night + 600);
        Check(ids.Take(4).All(i => InGrounds(world, i, 16, 4)), "all four are in the colony soon after waking");
        Check(copy.StateHash() == world.StateHash(), "identical in the morning");

        // A way to bed that is still to be searched at the founding is searched for the colony. Two settlers stand nine tiles
        // east a tick before midnight; each needs the long search and one such search is served a tick.
        var busy = World(On, calendar: new CalendarConfig(Night, 7), body: BodyConfig.Realistic,
            trade: TradeConfig.Default with { RouteSearchesPerTick = 1 });
        busy.SetStorageForTest(1, 1000, 100, 120);
        var people = Spawn(busy, 6);
        long first = people[0], waiting = people[2];
        RunTo(busy, 2 * Night - 1);
        busy.MoveForTest(first, 17, 12);
        busy.MoveForTest(waiting, 17, 13);
        RunTo(busy, 2 * Night);
        Check(busy.ReadSettlements().Count == 2 && busy.PendingPathRequests == 1, $"one way to bed is still to be searched at the founding ({busy.PendingPathRequests})");
        var again = Reload(busy);
        foreach (var w in new[] { busy, again }) RunTo(w, 2 * Night + 60);
        Check(AsleepAt(busy, first, 8, 12), $"the one that knew its way goes to bed in Ashford ({busy.ActionOf(first)} at {busy.PositionOf(first)})");
        Check(AsleepAt(busy, waiting, 16, 4), $"the other is shown the way to the colony ({busy.ActionOf(waiting)} at {busy.PositionOf(waiting)})");
        Check(again.StateHash() == busy.StateHash(), "identical after a reload with the search still waiting");
    }

    // R5's move, which colonies share (MoveTo): Ashford's store is empty at midnight, so a hungry mother moves to Brook with her child.
    private static void MigrantBedtime()
    {
        var world = World(ColonyConfig.Default, calendar: new CalendarConfig(Night, 7), body: BodyConfig.Realistic,
            economy: new EconomyConfig(MigrateAfterLeanDays: 1, MaxMigrantsPerDay: 3, AbandonEmptyTowns: true));
        world.SubmitCommand(new FoundSettlementCommand(W, God, CommandModes.God, 30, 12, Faction.Human, "Brook"));
        world.SubmitCommand(new SpawnEntityCommand(W, God, CommandModes.God, 30, 13, Human, M));
        world.Step();
        world.SetStorageForTest(1, 200, 100, 0);
        world.SetStorageForTest(2, 500, 100, 0);
        long mother = Spawn(world, 2, [F, F])[0]; // two women: nobody conceives
        long child = world.SpawnChildForTest(8, 12, mother);
        RunTo(world, Night - 10);
        Check(AsleepAt(world, mother, 8, 12) && AsleepAt(world, child, 8, 12), "mother and child asleep at Ashford's centre");
        world.SetStorageForTest(1, 0, 100, 0);
        world.SetHungerForTest(mother, 350_000); // hungry enough to leave; a sleeper wakes for food only from 430,000
        RunTo(world, Night - 3);
        world.MoveForTest(child, 17, 12); // awake, nine tiles from its bed
        RunTo(world, Night - 1);
        Check(world.IsAsleepForTest(mother) && world.ActionOf(child) == ActionKind.Sleep && !world.IsAsleepForTest(child),
            $"a tick before midnight she is asleep and the child is walking to its bed ({world.ActionOf(child)})");
        RunTo(world, Night);
        Check(TownOf(world, mother) == 2 && TownOf(world, child) == 2, "mother and child are Brook's from midnight");
        var copy = Reload(world);
        foreach (var w in new[] { world, copy }) RunTo(w, Night + 60);
        Check(AsleepAt(world, child, 8, 12) && AsleepAt(world, mother, 8, 12),
            $"the child goes to bed by its mother in Ashford ({world.ActionOf(child)} at {world.PositionOf(child)})");
        Check(copy.StateHash() == world.StateHash(), "identical in the night after a reload at the move");
        foreach (var w in new[] { world, copy }) RunTo(w, Night + 498);
        Check(AsleepAt(world, child, 8, 12) && AsleepAt(world, mother, 8, 12), "both sleep there until the morning");
        foreach (var w in new[] { world, copy }) RunTo(w, Night + 620);
        Check(InGrounds(world, mother, 30, 12) && InGrounds(world, child, 30, 12),
            $"both are in Brook soon after waking (mother {world.PositionOf(mother)}, child {world.PositionOf(child)})");
        Check(copy.StateHash() == world.StateHash(), "identical in the morning");
    }

    // A wolf tamed by the first settler lies asleep beside Ashford's sleepers when the colony is founded.
    private static void ParentsWolf()
    {
        foreach (int bravery in new[] { 0, 1000 })
        {
            var world = World(On, calendar: new CalendarConfig(Night, 7), body: BodyConfig.Realistic);
            world.SetStorageForTest(1, 1000, 100, 120);
            var ids = Spawn(world, 6);
            long tamer = ids[0], guard = ids[1];
            foreach (long id in ids) world.SetBraveryForTest(id, bravery);
            world.SubmitCommand(new SpawnEntityCommand(W, God, CommandModes.God, 9, 12, Wolf, F));
            world.Step();
            long wolf = world.LivePositionsForTest().Select(t => t.Id).Max();
            world.SetAdventureForTest(wolf, tamerId: tamer);
            world.SetTamedForTest(wolf, 1);
            var seen = new List<WorldEvent>();
            RunTo(world, 2 * Night - 1, seen);
            world.MoveForTest(wolf, 9, 12);
            world.SetMindForTest(wolf, ActionKind.Sleep, resting: true); // it lies still, a tile from the centre
            Check(ids.Where(i => i != guard).All(i => AsleepAt(world, i, 8, 12)), "Ashford sleeps beside its wolf");
            RunTo(world, 2 * Night + 60, seen);
            Check(ids.Take(4).All(i => TownOf(world, i) == 2) && ids.Skip(4).All(i => TownOf(world, i) == 1), "four settlers leave, two stay");
            var adventure = world.ReadAdventure(W, new EntityId(wolf));
            bool Fled(long id, bool after) => seen.Any(e => e.Kind == EventKinds.ActionStarted && e.Reason == (int)ActionKind.Flee
                && e.Actor == id && e.Target == wolf && e.Tick >= 2 * Night == after);
            bool Struck(long id, bool after) => seen.Any(e => e.Kind == EventKinds.Attacked && e.Actor == id && e.Target == wolf && e.Tick >= 2 * Night == after);
            Check(!ids.Any(i => Fled(i, after: false) || Struck(i, after: false)) && !seen.Any(e => e.Kind == EventKinds.Attacked && e.Actor == wolf),
                "before the founding nobody fears Ashford's wolf, and it never strikes anyone");
            Check(ids.Skip(4).All(i => !Fled(i, after: true) && !Struck(i, after: true)), "those who stay still do not");
            if (bravery == 0)
            {
                Check(ids.Take(4).All(i => Fled(i, after: true)), "every settler flees it once the colony is founded, the one who tamed it too");
                Check(adventure is { TamedTo: 1 } && adventure.TamerId == tamer && world.ReadEntityDetails(W, new EntityId(wolf))!.Health == VitalsConfig.MaxHealth,
                    "it stays Ashford's, unharmed");
            }
            else
            {
                Check(Struck(tamer, after: true) && ids.Take(4).Count(i => Struck(i, after: true)) == 3,
                    "the three settlers woken beside it strike it, the one who tamed it too");
                Check(seen.Any(e => e.Kind == EventKinds.EntityDied && e.Target == wolf && e.Reason == (int)DeathCause.Combat && ids.Take(4).Contains(e.Actor)),
                    "and kill it");
            }
            Check(ids.Take(4).All(i => world.ReadEntityDetails(W, new EntityId(i))!.Health == VitalsConfig.MaxHealth), "no settler is hurt");
        }
    }

    private static void PausedScan()
    {
        // One creature looked at a tick, so a look round takes as many ticks as there are creatures near.
        var world = World(On, calendar: new CalendarConfig(Night, 7), body: BodyConfig.Realistic,
            mind: MindConfig.Default with { QuerySliceBudget = 1 });
        world.SetStorageForTest(1, 1000, 100, 120);
        var ids = Spawn(world, 6);
        foreach (long id in ids) world.SetBraveryForTest(id, 0);
        world.SubmitCommand(new SpawnEntityCommand(W, God, CommandModes.God, 9, 12, Wolf, F));
        world.Step();
        long wolf = world.LivePositionsForTest().Select(t => t.Id).Max();
        world.SetTamedForTest(wolf, 1);
        RunTo(world, 2 * Night - 3);
        world.MoveForTest(wolf, 9, 12);
        world.SetMindForTest(wolf, ActionKind.Sleep, resting: true); // it lies still, a tile from the centre
        var settlers = ids.Take(4).Where(i => world.ActionOf(i) == ActionKind.Sleep).ToList();
        Check(settlers.Count >= 2 && settlers.All(i => AsleepAt(world, i, 8, 12)), $"settlers sleep beside Ashford's wolf ({settlers.Count})");
        long walker = settlers[^1];
        world.MoveForTest(walker, 10, 12);
        world.SetMindForTest(walker, ActionKind.Sleep, resting: false); // on its way to bed
        foreach (long id in settlers) world.LookRoundInForTest(id, 2);
        RunTo(world, 2 * Night - 1);
        Check(settlers.All(world.ScanPausedForTest), "a tick before midnight each is in the middle of a look round");
        Check(!world.IsAsleepForTest(walker) && settlers.SkipLast(1).All(world.IsAsleepForTest), "one on its way to bed, the others asleep");
        var seen = new List<WorldEvent>();
        RunTo(world, 2 * Night, seen);
        Check(world.ReadSettlements().Count == 2 && ids.Take(4).All(i => TownOf(world, i) == 2), "the colony is founded with the four");
        Check(!settlers.Any(world.ScanPausedForTest), "the looks round begun as Ashford's are dropped");
        var copy = Reload(world);
        RunTo(world, 2 * Night + 60, seen);
        RunTo(copy, 2 * Night + 60);
        Check(settlers.All(i => seen.Any(e => e.Kind == EventKinds.ActionStarted && e.Actor == i && e.Reason == (int)ActionKind.Flee && e.Target == wolf)),
            "each looks round again and flees the wolf");
        Check(copy.StateHash() == world.StateHash(), "identical after a reload at the founding");
    }

    private static void BoundedWork()
    {
        var world = World(On);
        Check(Colonised(world, 2 * Day), "a colony");
        // The box of radius 3R+1 = 13 round (8,12), cut to the map: x 0-21, y 0-23. The work is exact, so any change shows.
        Check(world.LastColonyFloodBox == 22 * 24 && world.LastColonyFloodCells == 306,
            $"the flood fill stays in its box cut to the map ({world.LastColonyFloodBox} cells, {world.LastColonyFloodCells} flooded)");
        Check(world.LastColonyCandidates == 3 && world.LastColonyPathChecks == 1,
            $"candidates looked at until the first good one ((8,4) and (12,4) are rock), one path check ({world.LastColonyCandidates})");
        // Only (16,4) is checked: its 7 x 7 plot square (49), then the walks for a house site (6 cells), water (108) and a tree (135).
        Check(world.LastColonySiteCells == 298, $"site checks stay within their walks ({world.LastColonySiteCells})");
        var none = World(On, resources: [new(22, 9, ResourceKind.Wood, 50)]);
        Check(!Colonised(none, 2 * Day), "no site");
        // 15 of the 48 candidates are grass: their plot squares (735), house walks (89) and water walks (2,977); none has water.
        Check(none.LastColonyCandidates == 48 && none.LastColonyPathChecks == 0 && none.LastColonySiteCells == 3801,
            $"every candidate looked at, no path searched ({none.LastColonySiteCells})");
        // A radius wider than the map: no ring point is on it, so nothing is flooded (a wall keeps Ashford's grounds full).
        var walled13 = Rows();
        for (int y = 1; y <= 22; y++)
            for (int x = 13; x <= 17; x++) walled13 = Set(walled13, x, y, '^');
        var wide = World(On, walled13, settlements: Settled with { Radius = 5000 });
        Check(!Colonised(wide, 2 * Day) && wide.LastColonyTickForTest(1) == 2 * Day && wide.LastColonyFloodBox == 0 && wide.LastColonyCandidates == 0,
            "a radius wider than the map searches nothing");
        // The search is skipped once 2R reaches the map's longer side (48): at radius 23 no ring point is on the map either,
        // but Ashford's snowfield (12 x 9) is still flooded; at 24 nothing is.
        var r23 = World(On, walled13, settlements: Settled with { Radius = 23 });
        Check(!Colonised(r23, 2 * Day) && r23.LastColonyFloodCells == 108 && r23.LastColonyCandidates == 48,
            $"radius 23 searches ({r23.LastColonyFloodCells} flooded)");
        var r24 = World(On, walled13, settlements: Settled with { Radius = 24 });
        Check(!Colonised(r24, 2 * Day) && r24.LastColonyTickForTest(1) == 2 * Day && r24.LastColonyFloodBox == 0, "radius 24 does not");
        var wall = Rows();
        for (int y = 1; y <= 22; y++) wall = Set(wall, 13, y, '^');
        var walled = World(On, wall);
        Check(!Colonised(walled, 2 * Day) && walled.LastColonyPathChecks == 0 && walled.LastColonySiteCells == 0,
            "no site is checked, and no path searched, where the flood fill did not reach");
        var tight = World(On, trade: TradeConfig.Default with { RouteNodeBudget = 1 });
        Check(!Colonised(tight, 2 * Day) && tight.LastColonyPathChecks == 3 && tight.LastColonyTickForTest(1) == 2 * Day,
            $"at most SiteChecksPerDay path checks a search ({tight.LastColonyPathChecks})");
        // The search ends with its last path check. (16,4), (16,8) and (16,12) are checked (298, 209 and 365 cells) and no path
        // is found to them; (16,16), the next candidate and a good site (465 cells to check), could not be chosen any more.
        Check(tight.LastColonyCandidates == 5 && tight.LastColonySiteCells == 872,
            $"no candidate is looked at once the path checks are spent ({tight.LastColonyCandidates} candidates, {tight.LastColonySiteCells} cells)");
    }

    // ---- The kept house site -------------------------------------------------------------------

    private static void OneWalk()
    {
        // Ashford's grounds are snow, so it has no house site. Six homeless adults, food and wood in store, and no colony yet
        // (the cooldown): every decision of an idle member asks for a site. One walk over the grounds answers them all.
        static SimulationWorld Full(bool keep)
        {
            var world = World(On with { CooldownDays = 100 });
            world.HouseSiteCacheOff = !keep;
            world.SetStorageForTest(1, 1000, 100, 120);
            Spawn(world, 6);
            RunTo(world, 2 * Day);
            Check(Town(world, 1) is { Homeless: 6, Houses: 0, Wood: 100 } && world.HouseSiteForTest(1) is null, "six homeless, wood for a house, no site");
            return world;
        }
        var kept = Full(keep: true);
        var walking = Full(keep: false);
        Check(kept.HouseSiteSearches == 1 && walking.HouseSiteSearches >= 100,
            $"one walk answers every decision ({kept.HouseSiteSearches} walks; {walking.HouseSiteSearches} when each decision walks)");
        Check(kept.StateHash() == walking.StateHash(), "and the world is the same either way");
    }

    /// <summary>
    /// The same world several times over, stepped together: the first keeps each town's house site, the second walks its
    /// grounds every time it is asked. After every tick each town's kept site must be the one the walk finds, and the worlds
    /// must have the same state.
    /// </summary>
    private sealed class Twins
    {
        private readonly List<SimulationWorld> worlds = new();

        public Twins(Func<SimulationWorld> make)
        {
            worlds.Add(make());
            worlds.Add(make());
            worlds[1].HouseSiteCacheOff = true;
            Same("at the start");
        }

        public SimulationWorld Kept => worlds[0];

        public void Each(Action<SimulationWorld> act)
        {
            foreach (var w in worlds) act(w);
        }

        public void Run(int ticks)
        {
            for (int t = 0; t < ticks; t++)
            {
                Each(w => w.Step());
                Same($"t{Kept.LastCompletedTick}");
            }
        }

        public bool Until(Func<bool> done, int max)
        {
            for (int t = 0; t < max && !done(); t++) Run(1);
            return done();
        }

        /// <summary>A copy of the keeping world read back from its save joins the others; it starts with nothing kept.</summary>
        public void AddReloaded()
        {
            worlds.Add(Reload(Kept));
            Same($"after loading at t{Kept.LastCompletedTick}");
        }

        private void Same(string when)
        {
            var walking = worlds[1];
            for (int id = 1; id <= worlds.Min(w => w.ReadSettlements().Count); id++)
            {
                var site = walking.HouseSiteForTest(id);
                for (int i = 0; i < worlds.Count; i++)
                    Check(worlds[i].HouseSiteForTest(id) == site,
                        $"town {id} in world {i}: the kept site is {Text(worlds[i].HouseSiteForTest(id))}, a walk finds {Text(site)} ({when})");
            }
            string hash = walking.StateHash();
            for (int i = 0; i < worlds.Count; i++)
                Check(worlds[i].StateHash() == hash, $"world {i} is not in the state of the one that walks every time ({when})");
        }

        private static string Text((int X, int Y)? site) => site is var (x, y) ? $"({x},{y})" : "none";
    }

    private static void KeptSite()
    {
        // Ashford's snow grounds with two grass tiles, (11,10) and (5,10), and a dead end at (5,16): rock on both sides, open
        // only to (5,15). Seasons are long (colonies are founded in spring and summer), and Ashford sends no colony before it
        // has nine members.
        var rows = Set(Set(Set(Set(Rows(), 11, 10, '.'), 5, 10, '.'), 4, 16, '^'), 6, 16, '^');
        var twins = new Twins(() =>
        {
            var w = World(On with { MinMembers = 9 }, rows, calendar: new CalendarConfig(Day, 50));
            w.SetStorageForTest(1, 1000, 100, 120);
            Spawn(w, 8);
            return w;
        });
        var kept = twins.Kept;
        void Turn(int x, int y, Terrain to) => twins.Each(w => w.SubmitCommand(new SetTerrainCommand(W, God, CommandModes.God, x, y, to)));

        Check(twins.Until(() => kept.ReadHouses(1).Count(h => h.Built) == 2, 4000), "a house on each grass tile");
        Check(kept.HouseSiteForTest(1) is null && Town(kept, 1) is { Homeless: 4, Wood: 60 }, "the grounds are full: four still homeless, wood in store");
        twins.AddReloaded();
        twins.Run(Day);

        // A god turns the dead end to grass: room for one more house.
        Turn(5, 16, Terrain.Grass);
        Check(twins.Until(() => kept.ReadHouses(1).Count == 3, 200) && kept.ReadHouses(1)[2] is { X: 5, Y: 16, Built: false },
            "a third house is started on the new grass");
        // The way in turns to rock (nobody may stand on it, or be left beyond it) and (11,14) to grass: the site moves there.
        Check(twins.Until(() => !kept.LivePositionsForTest().Any(p => p.X == 5 && p.Y is 15 or 16), 500) && !kept.ReadHouses(1)[2].Built,
            "nobody at the dead end, the house not built yet");
        Turn(5, 15, Terrain.Mountain);
        Turn(11, 14, Terrain.Grass);
        Check(twins.Until(() => kept.ReadHouses(1)[2] is { X: 11, Y: 14 }, 100), "the cut-off site moves to the new grass");
        Check(twins.Until(() => kept.ReadHouses(1).All(h => h.Built), 4000) && kept.ReadHouses(1).Count == 3, "and is built there");
        Check(kept.HouseSiteForTest(1) is null && Town(kept, 1) is { Homeless: 2, Wood: 40 }, "full again");

        // Four more adults: twelve members, six of them homeless. Two couples found a colony at the next daily check.
        twins.Each(w =>
        {
            for (int i = 0; i < 4; i++) w.SubmitCommand(new SpawnEntityCommand(W, God, CommandModes.God, 3 + i, 9, Human, i % 2 == 0 ? F : M));
        });
        Check(twins.Until(() => kept.ReadSettlements().Count == 2, Day + 50) && Town(kept, 2) is { ParentId: 1, Population: 4 }, "a colony");
        Check(twins.Until(() => kept.ReadHouses(2).Any(h => h.Built), 4000), "which builds a house of its own");
        Check(Town(kept, 1) is { Homeless: 2, Wood: 20 } && kept.HouseSiteForTest(1) is null, "Ashford is still full, with wood for a house");
        twins.AddReloaded();
        twins.Run(Day);
    }

    private static void KeptSiteTaken()
    {
        // Radius 3 (colonies need 4): a town founded two radii away can farm a tile in Ashford's grounds. Those are snow but
        // for (5,10) and (5,14), and Ashford has no wood, so both stay free.
        var rows = Set(Set(Rows(), 5, 10, '.'), 5, 14, '.');
        var twins = new Twins(() =>
        {
            var w = World(ColonyConfig.Default, rows, settlements: Settled with { Radius = 3 });
            w.SetStorageForTest(1, 1000, 0, 120);
            Spawn(w, 4);
            return w;
        });
        var kept = twins.Kept;
        twins.Run(60);
        var first = kept.HouseSiteForTest(1);
        Check(first is (5, 10) or (5, 14), $"the next house would go on one of the two grass tiles ({first})");
        var other = first == (5, 10) ? (X: 5, Y: 14) : (X: 5, Y: 10);

        twins.Each(w => w.AddHouseForTest(1, first!.Value.X, first.Value.Y));
        twins.Run(1);
        Check(kept.HouseSiteForTest(1) == other, "a house put on that tile: the next would go on the other");

        // Brook, six tiles west of Ashford on the other tile's row: that tile is the only grass its plots can reach.
        twins.Each(w => w.SubmitCommand(new FoundSettlementCommand(W, God, CommandModes.God, 2, other.Y, Faction.Human, "Brook")));
        twins.Run(1);
        Check(kept.ReadSettlements().Count == 2 && kept.ReadFarmPlots(2).Select(p => (p.X, p.Y)).SequenceEqual([other]), "Brook farms the other tile");
        Check(kept.HouseSiteForTest(1) is null, "which leaves Ashford no site");
        twins.Each(w => w.SetStorageForTest(1, 1000, 100, 120));
        twins.Run(2 * Day);
        Check(kept.ReadHouses(1).Count == 1 && Town(kept, 1) is { Homeless: 2, Wood: 100 }, "with wood in store Ashford starts no house on Brook's plot");
    }
}
