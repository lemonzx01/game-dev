using FantasyWorld.Simulation;
using System.Collections.Immutable;
using static FantasyWorld.Simulation.SpeciesCatalog;

/// <summary>R5 economy and migration: stored food spoils, prices follow stock, hungry members move, empty towns become ruins.</summary>
internal static class R5Tests
{
    private const long God = 7;
    private const int Day = 200;
    private static readonly WorldId W = new(1);

    public static (string, Action)[] Cases =>
    [
        ("R5 stored food spoils by the configured share, small stores too, also across save and load", Spoilage),
        ("R5 a town's price follows its stock inside the floor and the ceiling", Prices),
        ("R5 a trade is paid at the buyer's price", PaidAtBuyerPrice),
        ("R5 hungry members of a lean town walk to a better-fed town of their faction, also across save and load", Migration),
        ("R5 nobody migrates to another faction, across a barrier, or from a fed town", WhoStays),
        ("R5 young children move with their mother; tamed animals stay with their town", Followers),
        ("R5 a migrant in the middle of a book can be saved", Reader),
        ("R5 a migrant on the road is not made guard of the new town", RoadGuard),
        ("R5 a pregnant member of a housed town stays for the birth", PregnantStays),
        ("R5 a migrant's young children move into the parent's new house", NewHome),
        ("R5 a town that loses its last member becomes a ruin with a durable milestone", Ruins),
    ];

    private static void Check(bool ok, string message)
    {
        if (!ok) throw new Exception(message);
    }

    // 56x28 open grass; towns are founded by the caller. No needs rise, nothing grows, nobody can find food.
    private static SimulationWorld Open(EconomyConfig economy, (int X, int Y, Faction Faction)[] towns, int? ridge = null, long foodTarget = 60, int houseCost = 0, int farmPlots = 0)
    {
        const int width = 56, height = 28;
        var rows = Enumerable.Range(0, height).Select(y => y == 0 || y == height - 1 ? new string('^', width) : "^" + new string('.', width - 2) + "^").ToArray();
        if (ridge is int wx)
            for (int y = 1; y < height - 1; y++) rows[y] = rows[y][..wx] + "^" + rows[y][(wx + 1)..];
        var world = new SimulationWorld(new SimulationOptions
        {
            WorldId = W, Seed = 5, MapWidth = width, MapHeight = height, Map = MapOverride.FromRows(rows, []),
            Species = Default, Calendar = new CalendarConfig(Day, 7),
            Vitals = new VitalsConfig(0, 0, 0, 0, 0, 250_000, 100_000, 4),
            Mind = MindConfig.Default with { FatiguePerTick = 0 },
            Settlements = SettlementConfig.Default with { FarmPlots = farmPlots, FoodTarget = (int)foodTarget, WoodTarget = 30, HouseCost = houseCost },
            Economy = economy,
            Magic = MagicConfig.Default with { MinScholarshipLevel = 10 },
            Grants = ImmutableSortedDictionary<long, AuthorityGrant>.Empty.Add(God, AuthorityGrant.God),
        });
        for (int i = 0; i < towns.Length; i++)
            world.SubmitCommand(new FoundSettlementCommand(W, God, CommandModes.God, towns[i].X, towns[i].Y, towns[i].Faction, $"Town{i + 1}"));
        world.Step();
        Check(world.ReadSettlements().Count == towns.Length, "towns founded");
        return world;
    }

    private static List<long> Spawn(SimulationWorld w, int x, int y, int count, int species = Human)
    {
        var before = w.LivePositionsForTest().Select(p => p.Id).ToHashSet();
        for (int i = 0; i < count; i++)
            w.SubmitCommand(new SpawnEntityCommand(W, God, CommandModes.God, x + i, y, species, i % 2 == 0 ? Sex.Female : Sex.Male));
        w.Step();
        return w.LivePositionsForTest().Select(p => p.Id).Where(i => !before.Contains(i)).ToList();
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

    private static void Spoilage()
    {
        var world = Open(new EconomyConfig(FoodSpoilPerMille: 20), [(12, 12, Faction.Human), (40, 12, Faction.Demon)]);
        world.SetStorageForTest(1, 1000, 500, 0);
        world.SetStorageForTest(2, 30, 0, 0);
        var seen = new List<WorldEvent>();
        RunTo(world, Day - 1, seen);
        Check(Town(world, 1).Food == 1000, "nothing spoils before the day ends");
        RunTo(world, Day, seen);
        Check(Town(world, 1).Food == 980 && Town(world, 1).Wood == 500, $"2% of the food, no wood ({Town(world, 1).Food})");
        Check(Town(world, 2).Food == 30, "0.6 of a unit is only remembered");
        var copy = Reload(world);
        RunTo(world, 2 * Day, seen);
        RunTo(copy, 2 * Day);
        Check(Town(world, 2).Food == 29, $"the remainder adds up ({Town(world, 2).Food})");
        Check(copy.StateHash() == world.StateHash(), "a loaded copy spoils the same");
        long spoiled = seen.Where(e => e.Kind == EventKinds.FoodSpoiled && e.Target == 1).Sum(e => (long)e.Amount);
        Check(Town(world, 1).Food + spoiled == 1000, "every spoiled unit is recorded");

        var off = Open(EconomyConfig.Default, [(12, 12, Faction.Human)]);
        off.SetStorageForTest(1, 1000, 0, 0);
        RunTo(off, 3 * Day);
        Check(Town(off, 1).Food == 1000, "no spoilage by default");
    }

    private static void Prices()
    {
        var world = Open(EconomyConfig.Realistic with { FoodSpoilPerMille = 0, MigrateAfterLeanDays = 0 }, [(12, 12, Faction.Human)]);
        (long Food, long Wood) At(long food, long wood)
        {
            world.SetStorageForTest(1, food, wood, 0);
            world.Step();
            return (Town(world, 1).FoodPrice, Town(world, 1).WoodPrice);
        }
        Check(At(60, 30) == (2, 3), "base price at the target");
        Check(At(30, 15) == (4, 6), $"half the target, twice the price ({At(30, 15)})");
        Check(At(0, 0) == (6, 9), "never above the ceiling");
        Check(At(100_000, 100_000) == (1, 1), "never below the floor");

        var fixedPrices = Open(EconomyConfig.Default, [(12, 12, Faction.Human)]);
        fixedPrices.SetStorageForTest(1, 0, 100_000, 0);
        fixedPrices.Step();
        Check(Town(fixedPrices, 1).FoodPrice == 2 && Town(fixedPrices, 1).WoodPrice == 3, "fixed prices by default");
    }

    private static void PaidAtBuyerPrice()
    {
        var world = Open(EconomyConfig.Realistic with { FoodSpoilPerMille = 0, MigrateAfterLeanDays = 0 }, [(12, 12, Faction.Human), (36, 12, Faction.Demon)]);
        world.SetStorageForTest(1, 200, 100, 0);
        world.SetStorageForTest(2, 20, 100, 100); // price 2 * 60 / 20 = 6
        Spawn(world, 12, 13, 3);
        var seen = new List<WorldEvent>();
        for (int t = 0; t < 1500 && !seen.Any(e => e.Kind == EventKinds.TradePaid); t++) RunTo(world, world.LastCompletedTick + 1, seen);
        var paid = seen.First(e => e.Kind == EventKinds.TradePaid);
        var sold = seen.First(e => e.Kind == EventKinds.TradeSold);
        Check(paid.Reason == 6 && paid.Amount == 6 * sold.Amount, $"buyer's price ({paid.Reason}, {paid.Amount} for {sold.Amount})");
        Check(Town(world, 2).Coins == 100 - paid.Amount && Town(world, 1).Coins == paid.Amount, "coins only move");
    }

    private static (SimulationWorld World, List<long> People) Lean(EconomyConfig economy, (int, int, Faction)[] towns, int people, int? ridge = null)
    {
        var world = Open(economy, towns, ridge);
        for (int i = 2; i <= towns.Length; i++)
        {
            world.SetStorageForTest(i, 500, 0, 0);
            Spawn(world, towns[i - 1].Item1, towns[i - 1].Item2 + 1, 1, towns[i - 1].Item3 == Faction.Human ? Human : Demon);
        }
        var members = Spawn(world, towns[0].Item1, towns[0].Item2 + 2, people);
        foreach (long id in members) world.SetHungerForTest(id, 900_000);
        return (world, members);
    }

    private static readonly EconomyConfig Moving = new(MigrateAfterLeanDays: 2, MaxMigrantsPerDay: 2, AbandonEmptyTowns: true);

    private static void Migration()
    {
        var (world, people) = Lean(Moving, [(10, 12, Faction.Human), (34, 12, Faction.Human)], 4);
        var seen = new List<WorldEvent>();
        RunTo(world, Day, seen);
        Check(people.All(i => TownOf(world, i) == 1), "one lean day is not enough");
        var copy = Reload(world);
        RunTo(world, 2 * Day, seen);
        RunTo(copy, 2 * Day);
        Check(copy.StateHash() == world.StateHash(), "a loaded copy migrates the same");
        var moved = people.Where(i => TownOf(world, i) == 2).ToList();
        Check(moved.Count == 2 && moved.SequenceEqual(people.Take(2)), $"two a day, lowest ids first ({moved.Count})");
        Check(seen.Count(e => e.Kind == EventKinds.Migrated && e.Target == 2 && e.Reason == 1) == 2, "recorded");
        Check(Town(world, 1).Population == 2 && Town(world, 2).Population == 3, "member counts follow");
        var walking = Reload(world);
        RunTo(world, 2 * Day + 150, seen);
        RunTo(walking, 2 * Day + 150);
        Check(walking.StateHash() == world.StateHash(), "identical on the way");
        RunTo(world, 3 * Day - 1);
        foreach (long id in moved)
        {
            var at = world.PositionOf(id);
            Check(Math.Max(Math.Abs(at.X - 34), Math.Abs(at.Y - 12)) <= 10, $"arrived in the new town ({at})");
        }
        RunTo(world, 3 * Day, seen);
        Check(Town(world, 1).Population == 0 && Town(world, 1).Abandoned, "the rest leave next day and a ruin remains");
        Reload(world);
    }

    private static void WhoStays()
    {
        void Stays(string why, (int, int, Faction)[] towns, int? ridge = null, long homeFood = 0, long hunger = 900_000, long awayFood = 500)
        {
            var (world, people) = Lean(Moving, towns, 2, ridge);
            world.SetStorageForTest(1, homeFood, 0, 0);
            world.SetStorageForTest(2, awayFood, 0, 0);
            foreach (long id in people) world.SetHungerForTest(id, hunger);
            RunTo(world, 4 * Day);
            Check(people.All(i => TownOf(world, i) == 1), why);
        }
        (int, int, Faction)[] same = [(10, 12, Faction.Human), (34, 12, Faction.Human)];
        Stays("another faction", [(10, 12, Faction.Human), (34, 12, Faction.Demon)]);
        Stays("no way there", same, ridge: 22);
        Stays("the store at home is not short", same, homeFood: 50);
        Stays("not hungry", same, hunger: 0);
        Stays("nothing better elsewhere", same, awayFood: 1);
        var (control, moving) = Lean(Moving, same, 2);
        RunTo(control, 2 * Day);
        Check(moving.All(i => TownOf(control, i) == 2), "control: the same set-up does migrate");
        var (never, still) = Lean(EconomyConfig.Default, same, 2);
        RunTo(never, 4 * Day);
        Check(still.All(i => TownOf(never, i) == 1) && !Town(never, 1).Abandoned, "off by default");
    }

    private static void Followers()
    {
        var (world, people) = Lean(Moving, [(10, 12, Faction.Human), (34, 12, Faction.Human)], 1);
        long mother = people[0];
        long child = world.SpawnChildForTest(10, 13, mother);
        long deer = Spawn(world, 11, 11, 1, Deer)[0];
        world.SetAdventureForTest(deer, tamedTo: 1, tamerId: mother);
        world.SetTrustForTest(deer, mother, Default[Deer].TameTrust);
        Check(TownOf(world, child) == 1, "the child belongs to the town");
        RunTo(world, 2 * Day);
        Check(TownOf(world, mother) == 2 && TownOf(world, child) == 2, "mother and child move");
        Check(world.ReadAdventure(W, new EntityId(deer))!.TamedTo == 1, "the tamed deer stays with the town that tamed it");
        Check(Town(world, 1).Abandoned, "nobody left");
        Reload(world);
    }

    private static void Reader()
    {
        var (world, people) = Lean(Moving, [(10, 12, Faction.Human), (34, 12, Faction.Human)], 1);
        long id = people[0];
        RunTo(world, 2 * Day - 2);
        world.MoveForTest(id, 10, 12);
        world.SetHungerForTest(id, 0);
        Check(world.ForceStartForTest(id, ActionKind.Read), "starts reading");
        RunTo(world, 2 * Day - 1);
        Check(world.ActionOf(id) == ActionKind.Read, $"still reading ({world.ActionOf(id)})");
        world.SetHungerForTest(id, 900_000);
        RunTo(world, 2 * Day);
        Check(TownOf(world, id) == 2, "migrated mid-book");
        Reload(world);
    }

    private static void RoadGuard()
    {
        var (world, people) = Lean(Moving, [(10, 12, Faction.Human), (34, 12, Faction.Human)], 1);
        long id = people[0];
        long resident = world.LivePositionsForTest().Select(p => p.Id).First(i => TownOf(world, i) == 2);
        RunTo(world, 2 * Day);
        Check(TownOf(world, id) == 2, "migrated");
        world.KillForTest(resident); // the new town now has no guard
        for (int t = 0; t < Day - 1; t++)
        {
            world.Step();
            var at = world.PositionOf(id);
            if (world.ReadEntityDetails(W, new EntityId(id))!.Job == Job.Guard)
                Check(Math.Max(Math.Abs(at.X - 34), Math.Abs(at.Y - 12)) <= 10, $"a guard only once inside the town ({at})");
        }
        Check(world.ReadEntityDetails(W, new EntityId(id))!.Job == Job.Guard, "and then takes the post");
    }

    private static void PregnantStays()
    {
        var world = Open(Moving, [(10, 12, Faction.Human), (34, 12, Faction.Human)], houseCost: 20);
        world.SetStorageForTest(2, 500, 0, 0);
        Spawn(world, 34, 13, 1);
        var members = Spawn(world, 10, 14, 2); // female, male
        foreach (long id in members) world.SetHungerForTest(id, 900_000);
        world.SetPregnantForTest(members[0], 50 * Day);
        long child = world.SpawnChildForTest(10, 13, members[0]);
        world.SetFatherForTest(child, members[1]);
        RunTo(world, 3 * Day);
        Check(TownOf(world, child) == 1, "the child stays with the mother, not following the father");
        Check(TownOf(world, members[0]) == 1 && TownOf(world, members[1]) == 2, "she stays, he goes");
    }

    private static void NewHome()
    {
        var world = Open(Moving, [(10, 12, Faction.Human), (34, 12, Faction.Human)], houseCost: 20);
        world.SetStorageForTest(1, 0, 0, 0); // no coins, so no trade brings food
        world.SetStorageForTest(2, 500, 100, 0);
        Spawn(world, 34, 13, 2);
        long mother = Spawn(world, 10, 14, 1)[0];
        long child = world.SpawnChildForTest(10, 13, mother);
        world.SetHungerForTest(mother, 900_000);
        RunTo(world, 2 * Day);
        Check(TownOf(world, mother) == 2 && TownOf(world, child) == 2, $"both move m={TownOf(world, mother)} c={TownOf(world, child)} food={Town(world,1).Food}/{Town(world,2).Food} pop={Town(world,1).Population}/{Town(world,2).Population} h={world.ReadEntityDetails(W, new EntityId(mother))!.Hunger}");
        world.SetHungerForTest(mother, 0);
        for (int t = 0; t < 20 * Day && world.HouseIdOf(mother) == 0; t++) world.Step();
        Check(world.HouseIdOf(mother) > 0, "the mother gets a house in the new town");
        Check(world.HouseIdOf(child) == world.HouseIdOf(mother), $"and the child lives there too ({world.HouseIdOf(child)} vs {world.HouseIdOf(mother)})");
        Reload(world);
    }

    private static void Ruins()
    {
        var world = Open(EconomyConfig.Realistic with { MigrateAfterLeanDays = 0 }, [(10, 12, Faction.Human), (34, 12, Faction.Human)], farmPlots: 3);
        long only = Spawn(world, 10, 13, 1)[0];
        RunTo(world, 2 * Day);
        Check(!world.ReadSettlements().Any(t => t.Abandoned), "a town that never had members is not a ruin");
        var crops = world.ReadFarmPlots(1);
        world.KillForTest(only);
        world.Step();
        Check(Town(world, 1).Abandoned && !Town(world, 2).Abandoned, "abandoned when the last member dies");
        var history = world.ReadHistory(0, 100).Records;
        Check(history.Count(e => e.Kind == EventKinds.SettlementAbandoned && e.Target == 1) == 1, "durable milestone");
        var copy = Reload(world);
        Check(Town(copy, 1).Abandoned && copy.ReadHistory(0, 100).Records.Any(e => e.Kind == EventKinds.SettlementAbandoned), "kept in the save");
        long newcomer = Spawn(world, 10, 14, 1)[0];
        Check(TownOf(world, newcomer) == 0, $"newcomers do not join a ruin ({TownOf(world, newcomer)})");

        var living = world.ReadFarmPlots(2);
        Spawn(world, 34, 13, 3);
        world.SetStorageForTest(1, 0, 0, 100); // a ruin with coins and an empty store
        world.SetStorageForTest(2, 500, 200, 0);
        var seen = new List<WorldEvent>();
        RunTo(world, world.LastCompletedTick + 6 * Day, seen);
        Check(world.ReadFarmPlots(1).SequenceEqual(crops), "nothing grows in a ruin");
        Check(!world.ReadFarmPlots(2).SequenceEqual(living), "control: crops do grow elsewhere");
        Check(!seen.Any(e => e.Kind is EventKinds.TradeLoaded or EventKinds.TradeSold), "nobody trades with a ruin");
    }
}
