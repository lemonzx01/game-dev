using FantasyWorld.Simulation;
using System.Collections.Immutable;
using static FantasyWorld.Simulation.SpeciesCatalog;

/// <summary>
/// K40 need-driven trade (MKT): goods already on the road to a buyer count as bought, so two sellers never send it more than it
/// lacks; the second seller serves another short town instead. Legacy trade is unchanged.
/// </summary>
internal static class K40Tests
{
    private const long God = 7;
    private const int Day = 200;
    private static readonly WorldId W = new(1);
    private static readonly TradeConfig Need = TradeConfig.Default with { NeedTrade = true, FoodBuyPerMember = 4, FoodKeepPerMember = 7, CutForSaleEvery = 3 };

    public static (string, Action)[] Cases =>
    [
        ("K40 two sellers, one buyer short of 4: it is sent and buys exactly 4", Covered),
        ("K40 short of 12: loads of 8 and 4 from both sellers, exactly 12", Split),
        ("K40 the second seller serves another short town instead of the covered one", Elsewhere),
        ("K40 a trader lost on the road uncovers the buyer, which is then served", TraderLost),
        ("K40 a world saved with loads on the road continues identically", SaveMidTrip),
        ("K40 legacy trade unchanged: both sellers still send", Legacy),
    ];

    private static void Check(bool ok, string message)
    {
        if (!ok) throw new Exception(message);
    }

    // 60x34 open grass, no trees: every town has no timber and holds 100 wood (above its target), so only food trades. Sellers
    // (Human) hold 300 food and no coins with 3 members; buyers (Demon) hold 250 coins with 10 members (need 40 food). No needs
    // rise and nothing grows, so food and coins only move by trade.
    private static (SimulationWorld World, List<WorldEvent> Seen) Market(TradeConfig trade, (int X, int Y, bool Buyer, long Food)[] towns)
    {
        const int width = 60, height = 34;
        var rows = Enumerable.Range(0, height).Select(y => y == 0 || y == height - 1 ? new string('^', width) : "^" + new string('.', width - 2) + "^").ToArray();
        var world = new SimulationWorld(new SimulationOptions
        {
            WorldId = W, Seed = 5, MapWidth = width, MapHeight = height, Map = MapOverride.FromRows(rows, []),
            Species = Default, Calendar = new CalendarConfig(Day, 7),
            Vitals = new VitalsConfig(0, 0, 0, 0, 0, 250_000, 100_000, 4),
            Mind = MindConfig.Default with { FatiguePerTick = 0 },
            Settlements = SettlementConfig.Default with { FarmPlots = 0, FoodTarget = 60, WoodTarget = 30, HouseCost = 0 },
            Economy = EconomyConfig.Realistic with { FoodSpoilPerMille = 0, MigrateAfterLeanDays = 0 },
            Trade = trade,
            Magic = MagicConfig.Default with { MinScholarshipLevel = 10 },
            Grants = ImmutableSortedDictionary<long, AuthorityGrant>.Empty.Add(God, AuthorityGrant.God),
        });
        for (int i = 0; i < towns.Length; i++)
            world.SubmitCommand(new FoundSettlementCommand(W, God, CommandModes.God, towns[i].X, towns[i].Y, towns[i].Buyer ? Faction.Demon : Faction.Human, $"Town{i + 1}"));
        world.Step();
        Check(world.ReadSettlements().Count == towns.Length, "towns founded");
        for (int i = 0; i < towns.Length; i++)
        {
            var (x, y, buyer, food) = towns[i];
            world.SetStorageForTest(i + 1, food, 100, buyer ? 250 : 0);
            int count = buyer ? 10 : 3;
            for (int k = 0; k < count; k++)
                world.SubmitCommand(new SpawnEntityCommand(W, God, CommandModes.God, x - 2 + k % 5, y + 1 + k / 5, buyer ? Demon : Human, k % 2 == 0 ? Sex.Female : Sex.Male));
        }
        world.Step();
        for (int i = 0; i < towns.Length; i++) Check(Town(world, i + 1).Population == (towns[i].Buyer ? 10 : 3), $"town {i + 1} members");
        return (world, new List<WorldEvent>());
    }

    // Sellers at (6,8) and (46,8), the buyer between them at (26,8): 20 tiles from each.
    private static (SimulationWorld World, List<WorldEvent> Seen) TwoSellers(long buyerFood, TradeConfig? trade = null) =>
        Market(trade ?? Need, [(6, 8, false, 300), (26, 8, true, buyerFood), (46, 8, false, 300)]);

    private static void Run(SimulationWorld w, int ticks, List<WorldEvent> seen, Func<bool>? until = null)
    {
        for (int t = 0; t < ticks && (until is null || !until()); t++)
        {
            w.Step();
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

    private static List<int> Sales(List<WorldEvent> seen, int buyer) =>
        seen.Where(e => e.Kind == EventKinds.TradeSold && e.Target == buyer && e.Reason == (int)ResourceKind.Food).Select(e => (int)e.Amount).ToList();

    private static int Loads(List<WorldEvent> seen) => seen.Count(e => e.Kind == EventKinds.TradeLoaded);

    private static long FoodInStores(SimulationWorld w) => w.ReadSettlements().Sum(s => s.Food);

    private static long Coins(SimulationWorld w) => w.ReadSettlements().Sum(s => s.Coins);

    private static void Covered()
    {
        var (world, seen) = TwoSellers(36);
        Run(world, 6 * Day, seen);
        var sold = Sales(seen, 2);
        Check(sold.SequenceEqual([4]) && Town(world, 2).Food == 40, $"bought exactly its shortfall ([{string.Join(",", sold)}]; food {Town(world, 2).Food})");
        Check(Loads(seen) == 1, $"one load booked ({Loads(seen)})");
        Check(FoodInStores(world) == 636 && Coins(world) == 250, $"food and coins add up ({FoodInStores(world)}, {Coins(world)})");
    }

    private static void Split()
    {
        var (world, seen) = TwoSellers(28);
        Run(world, 6 * Day, seen);
        var sold = Sales(seen, 2);
        var paid = seen.Where(e => e.Kind == EventKinds.TradePaid && e.Actor == 2).Select(e => e.Target).OrderBy(t => t).ToList();
        Check(sold.OrderBy(u => u).SequenceEqual([4, 8]) && Town(world, 2).Food == 40, $"loads of 8 and 4, exactly 12 ([{string.Join(",", sold)}]; food {Town(world, 2).Food})");
        Check(paid.SequenceEqual([1L, 3L]), $"one from each seller (paid to {string.Join(",", paid)})");
        Check(FoodInStores(world) == 628 && Coins(world) == 250, $"food and coins add up ({FoodInStores(world)}, {Coins(world)})");
    }

    private static void Elsewhere()
    {
        // A second buyer at (26,28) is 20 tiles (Chebyshev) from both sellers too; ties go to the lower id, so both would pick
        // town 2 first.
        var (world, seen) = Market(Need, [(6, 8, false, 300), (26, 8, true, 36), (46, 8, false, 300), (26, 28, true, 20)]);
        Run(world, 12 * Day, seen);
        var traders = seen.Where(e => e.Kind == EventKinds.TradeLoaded).Select(e => e.Actor).Take(2).ToList();
        var firstBuyers = traders.Select(t => seen.First(e => e.Kind == EventKinds.TradeSold && e.Actor == t).Target).OrderBy(b => b).ToList();
        Check(firstBuyers.SequenceEqual([2L, 4L]), $"the first two loads go to different towns ({string.Join(",", firstBuyers)})");
        Check(Sales(seen, 2).Sum() == 4 && Town(world, 2).Food == 40, $"town 2 bought its 4 ([{string.Join(",", Sales(seen, 2))}])");
        Check(Sales(seen, 4).Sum() == 20 && Town(world, 4).Food == 40, $"town 4 bought its 20 ([{string.Join(",", Sales(seen, 4))}]; food {Town(world, 4).Food})");
        Check(FoodInStores(world) == 656 && Coins(world) == 500, $"food and coins add up ({FoodInStores(world)}, {Coins(world)})");
    }

    private static void TraderLost()
    {
        var (world, seen) = TwoSellers(36);
        Run(world, 2 * Day, seen, () => Loads(seen) > 0);
        var first = seen.First(e => e.Kind == EventKinds.TradeLoaded);
        Run(world, 5, seen);
        Check(Loads(seen) == 1, $"the buyer is covered: no second load ({Loads(seen)})");
        world.KillForTest(first.Actor);
        Run(world, 6 * Day, seen);
        Check(seen.Any(e => e.Kind == EventKinds.CarryLost && e.Actor == first.Actor && e.Amount == 4), "the load was lost with its trader");
        Check(Sales(seen, 2).SequenceEqual([4]) && Town(world, 2).Food == 40, $"another load came ([{string.Join(",", Sales(seen, 2))}]; food {Town(world, 2).Food})");
        Check(FoodInStores(world) == 632 && Coins(world) == 250, $"food and coins add up ({FoodInStores(world)}, {Coins(world)})");
    }

    private static void SaveMidTrip()
    {
        var (world, seen) = TwoSellers(28);
        Run(world, 2 * Day, seen, () => Loads(seen) > 0);
        var copy = Reload(world);
        Run(world, 2 * Day, seen, () => Loads(seen) > 1);
        var copy2 = Reload(world);
        while (copy.LastCompletedTick < world.LastCompletedTick) copy.Step();
        Check(copy.StateHash() == world.StateHash(), "the first copy, saved with one load on the road, has caught up identically");
        for (int t = 1; t <= 6 * Day; t++)
        {
            world.Step();
            copy.Step();
            copy2.Step();
            if (t % 50 == 0)
                Check(copy.StateHash() == world.StateHash() && copy2.StateHash() == world.StateHash(), $"tick {world.LastCompletedTick}: loaded copies diverge");
        }
        Check(Town(copy, 2).Food == 40, $"the copy bought exactly its shortfall too ({Town(copy, 2).Food})");
    }

    private static void Legacy()
    {
        // Legacy trade: a town buys below its food target (60) and a seller sends a full load (8) to the nearest buyer; nothing
        // counts goods on the road, so both sellers send. 56 + 8 + 8 = 72.
        var (world, seen) = TwoSellers(56, TradeConfig.Default);
        Run(world, 6 * Day, seen);
        var sold = Sales(seen, 2);
        Check(sold.SequenceEqual([8, 8]) && Town(world, 2).Food == 72, $"both sellers sent a load ([{string.Join(",", sold)}]; food {Town(world, 2).Food})");
    }
}
