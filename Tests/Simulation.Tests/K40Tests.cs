using FantasyWorld.Simulation;
using System.Collections.Immutable;
using static FantasyWorld.Simulation.SpeciesCatalog;

/// <summary>
/// K40 need-driven trade (MKT): goods already on the road to a buyer count as bought, so two sellers never send it more than it
/// lacks; the second seller serves another short town at once instead. A load counts only while it is on the road (sold, failed
/// or lost, it stops counting), and a covered buyer that uses some of its stock is served the rest at once. Cached deals follow
/// all of it, so a loaded world decides as the live one. A load the player holds does not count. Legacy trade is unchanged.
/// </summary>
internal static class K40Tests
{
    private const long God = 7;
    private const long Player = 8;
    private const int Day = 200;
    private static readonly WorldId W = new(1);
    private static readonly TradeConfig Need = TradeConfig.Default with { NeedTrade = true, FoodBuyPerMember = 4, FoodKeepPerMember = 7, CutForSaleEvery = 3 };

    public static (string, Action)[] Cases =>
    [
        ("K40 two sellers, one buyer short of 4 food or 4 wood: it is sent and buys exactly 4", Covered),
        ("K40 short of 12: loads of 8 and 4 from both sellers, exactly 12", Split),
        ("K40 a sold load stops counting: one seller fills the shortfall with full loads, then the rest", OneSeller),
        ("K40 the second seller serves another short town at once instead of the covered one", Elsewhere),
        ("K40 a covered buyer that uses food is sent the rest at once; a copy loaded then lives the same life", UsesFood),
        ("K40 wood: a covered buyer that uses wood is sent the rest at once; a copy loaded then lives the same life", UsesWood),
        ("K40 wood: the second seller serves another town short of wood at once", ElsewhereWood),
        ("K40 a covered treeless wood buyer does not send towns with trees cutting wood to sell", CutForSaleCovered),
        ("K40 a trader the player takes over no longer covers its buyer: the other seller serves it", Possessed),
        ("K40 a trader handed back covers its buyer again; a copy loaded then lives the same life", HandedBack),
        ("K40 a trip that cannot reach the buyer uncovers it, and the other seller serves it", TripFails),
        ("K40 a trader lost on the road uncovers the buyer, which is then served", TraderLost),
        ("K40 a world saved with loads on the road continues identically", SaveMidTrip),
        ("K40 legacy trade unchanged: both sellers still send", Legacy),
    ];

    private static void Check(bool ok, string message)
    {
        if (!ok) throw new Exception(message);
    }

    /// <summary>A town to found: sellers are Human with 3 members, buyers Demon with 10 (they need 40 food). Coins: buyers 250,
    /// sellers none, unless given.</summary>
    private sealed record Place(int X, int Y, bool Buyer, long Food, long Wood = 100, long Coins = -1);

    // 60x34 open grass, no trees in reach of any town, `walls` are mountains. No needs rise and nothing grows, so food, wood and
    // coins only move by trade. Idle members read at the town centre in sessions of `readTicks`.
    private static (SimulationWorld World, List<WorldEvent> Seen) Market(TradeConfig trade, Place[] towns, (int X, int Y)[]? walls = null, int readTicks = 100)
    {
        const int width = 60, height = 34;
        var rows = Enumerable.Range(0, height).Select(y => y == 0 || y == height - 1 ? new string('^', width) : "^" + new string('.', width - 2) + "^").ToArray();
        foreach (var (x, y) in walls ?? []) rows[y] = rows[y][..x] + "^" + rows[y][(x + 1)..];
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
            Skills = SkillConfig.Default with { ReadSessionTicks = readTicks },
            Grants = ImmutableSortedDictionary<long, AuthorityGrant>.Empty.Add(God, AuthorityGrant.God).Add(Player, AuthorityGrant.Possess),
        });
        for (int i = 0; i < towns.Length; i++)
            world.SubmitCommand(new FoundSettlementCommand(W, God, CommandModes.God, towns[i].X, towns[i].Y, towns[i].Buyer ? Faction.Demon : Faction.Human, $"Town{i + 1}"));
        world.Step();
        Check(world.ReadSettlements().Count == towns.Length, "towns founded");
        for (int i = 0; i < towns.Length; i++)
        {
            var t = towns[i];
            world.SetStorageForTest(i + 1, t.Food, t.Wood, t.Coins >= 0 ? t.Coins : t.Buyer ? 250 : 0);
            int count = t.Buyer ? 10 : 3;
            for (int k = 0; k < count; k++)
                world.SubmitCommand(new SpawnEntityCommand(W, God, CommandModes.God, t.X - 2 + k % 5, t.Y + 1 + k / 5, t.Buyer ? Demon : Human, k % 2 == 0 ? Sex.Female : Sex.Male));
        }
        world.Step();
        for (int i = 0; i < towns.Length; i++) Check(Town(world, i + 1).Population == (towns[i].Buyer ? 10 : 3), $"town {i + 1} members");
        return (world, new List<WorldEvent>());
    }

    // Sellers at (6,8) and (46,8), the buyer between them at (26,8): 20 tiles from each, so both pick it (ties go to the lower id).
    private static (SimulationWorld World, List<WorldEvent> Seen) TwoSellers(long buyerFood, int readTicks = 100) =>
        Market(Need, [new(6, 8, false, 300), new(26, 8, true, buyerFood), new(46, 8, false, 300)], readTicks: readTicks);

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

    private static List<int> Sales(List<WorldEvent> seen, int buyer, ResourceKind kind = ResourceKind.Food) =>
        seen.Where(e => e.Kind == EventKinds.TradeSold && e.Target == buyer && e.Reason == (int)kind).Select(e => (int)e.Amount).ToList();

    private static List<long> PaidTo(List<WorldEvent> seen, int buyer) =>
        seen.Where(e => e.Kind == EventKinds.TradePaid && e.Actor == buyer).Select(e => e.Target).ToList();

    private static int Loads(List<WorldEvent> seen) => seen.Count(e => e.Kind == EventKinds.TradeLoaded);

    private static long FirstSaleTick(List<WorldEvent> seen) => seen.First(e => e.Kind == EventKinds.TradeSold).Tick;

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

        // The same for wood: no town has trees in reach; one short of 4 wood (it wants 30) buys exactly 4. Its food (40) is enough.
        var (woody, woodSeen) = Market(Need, [new(6, 8, false, 300), new(26, 8, true, 40, Wood: 26), new(46, 8, false, 300)]);
        Run(woody, 6 * Day, woodSeen);
        var wood = Sales(woodSeen, 2, ResourceKind.Wood);
        Check(wood.SequenceEqual([4]) && Town(woody, 2).Wood == 30, $"bought exactly its wood shortfall ([{string.Join(",", wood)}]; wood {Town(woody, 2).Wood})");
        Check(Loads(woodSeen) == 1 && woody.ReadSettlements().Sum(s => s.Wood) == 226, $"one wood load; wood adds up ({Loads(woodSeen)})");
    }

    private static void Split()
    {
        var (world, seen) = TwoSellers(28);
        Run(world, 6 * Day, seen);
        var sold = Sales(seen, 2);
        var paid = PaidTo(seen, 2).OrderBy(t => t).ToList();
        Check(sold.OrderBy(u => u).SequenceEqual([4, 8]) && Town(world, 2).Food == 40, $"loads of 8 and 4, exactly 12 ([{string.Join(",", sold)}]; food {Town(world, 2).Food})");
        Check(paid.SequenceEqual([1L, 3L]), $"one from each seller (paid to {string.Join(",", paid)})");
        Check(FoodInStores(world) == 628 && Coins(world) == 250, $"food and coins add up ({FoodInStores(world)}, {Coins(world)})");
    }

    private static void OneSeller()
    {
        // The seller already has coins, so selling changes nothing else the market watches: only the sale itself may uncount the
        // load. While the first load is on the road a member brings 1 food home (stores change all the time in a real world), so
        // the buyer then lacks 19 with 8 on the road. A load still counted after it was sold would cap the second load at 3.
        var (world, seen) = Market(Need, [new(6, 8, false, 300, Coins: 100), new(26, 8, true, 20)]);
        Run(world, 2 * Day, seen, () => Loads(seen) > 0);
        Run(world, 5, seen);
        var t = Town(world, 2);
        world.SetStorageForTest(2, 21, t.Wood, t.Coins);
        Run(world, 15 * Day, seen);
        var sold = Sales(seen, 2);
        Check(sold.SequenceEqual([8, 8, 3]) && Town(world, 2).Food == 40, $"8, 8 and 3 ([{string.Join(",", sold)}]; food {Town(world, 2).Food})");
        Check(Town(world, 1).Food == 281 && Coins(world) == 350, $"food and coins add up ({Town(world, 1).Food}, {Coins(world)})");
    }

    private static void Elsewhere()
    {
        // A second buyer at (26,28) is 20 tiles (Chebyshev) from both sellers too; ties go to the lower id, so both would pick
        // town 2 first. The second seller must not wait for the first load to arrive.
        var (world, seen) = Market(Need, [new(6, 8, false, 300), new(26, 8, true, 36), new(46, 8, false, 300), new(26, 28, true, 20)]);
        Run(world, 12 * Day, seen);
        long firstSale = FirstSaleTick(seen);
        var early = seen.Where(e => e.Kind == EventKinds.TradeLoaded && e.Tick < firstSale).Select(e => e.Actor).ToList();
        var firstBuyers = early.Select(t => seen.First(e => e.Kind == EventKinds.TradeSold && e.Actor == t).Target).OrderBy(b => b).ToList();
        Check(firstBuyers.SequenceEqual([2L, 4L]), $"both sellers set out before the first sale, to different towns ({string.Join(",", firstBuyers)})");
        Check(Sales(seen, 2).Sum() == 4 && Town(world, 2).Food == 40, $"town 2 bought its 4 ([{string.Join(",", Sales(seen, 2))}])");
        Check(Sales(seen, 4).Sum() == 20 && Town(world, 4).Food == 40, $"town 4 bought its 20 ([{string.Join(",", Sales(seen, 4))}]; food {Town(world, 4).Food})");
        Check(FoodInStores(world) == 656 && Coins(world) == 500, $"food and coins add up ({FoodInStores(world)}, {Coins(world)})");
    }

    private static void UsesFood()
    {
        // Short reading sessions: the second seller's members look for work every few ticks while the first load is on the road.
        var (world, seen) = TwoSellers(36, readTicks: 4);
        Run(world, 2 * Day, seen, () => Loads(seen) > 0);
        Run(world, 5, seen);
        Check(Loads(seen) == 1, $"covered: no second load ({Loads(seen)})");
        // Its members eat one: the 4 on the road no longer cover it. The other seller sends the 1 it lacks at once, and a copy
        // saved now (its plans are worked out afresh) decides the same.
        var t = Town(world, 2);
        world.SetStorageForTest(2, 35, t.Wood, t.Coins);
        long t0 = world.LastCompletedTick;
        var copy = Reload(world);
        for (int i = 0; i < 6 * Day; i++)
        {
            Run(world, 1, seen);
            copy.Step();
            Check(copy.StateHash() == world.StateHash(), $"tick {world.LastCompletedTick}: the loaded copy diverges");
        }
        var loads = seen.Where(e => e.Kind == EventKinds.TradeLoaded).Select(e => (e.Tick, Town: e.Target, e.Amount)).ToList();
        Check(loads.Count == 2 && loads[1].Town == 3 && loads[1].Amount == 1 && loads[1].Tick < FirstSaleTick(seen),
            $"the other seller sent the 1 it lacked before the first load arrived (dropped at {t0}; loads {string.Join(",", loads)}; first sale {FirstSaleTick(seen)})");
        var sold = Sales(seen, 2).OrderBy(u => u).ToList();
        Check(sold.SequenceEqual([1, 4]) && Town(world, 2).Food == 40, $"4 and the 1 it lacked ([{string.Join(",", sold)}]; food {Town(world, 2).Food})");
        Check(FoodInStores(world) == 635 && Coins(world) == 250, $"food and coins add up ({FoodInStores(world)}, {Coins(world)})");
    }

    // The wood version of UsesFood: short of 4 wood (26 of 30) with 4 on the road, it then spends 1. Its food is enough.
    private static void UsesWood()
    {
        var (world, seen) = Market(Need, [new(6, 8, false, 300), new(26, 8, true, 40, Wood: 26), new(46, 8, false, 300)], readTicks: 4);
        Run(world, 2 * Day, seen, () => Loads(seen) > 0);
        Run(world, 5, seen);
        Check(Loads(seen) == 1, $"covered: no second load ({Loads(seen)})");
        var t = Town(world, 2);
        world.SetStorageForTest(2, t.Food, 25, t.Coins);
        long t0 = world.LastCompletedTick;
        var copy = Reload(world);
        for (int i = 0; i < 6 * Day; i++)
        {
            Run(world, 1, seen);
            copy.Step();
            Check(copy.StateHash() == world.StateHash(), $"tick {world.LastCompletedTick}: the loaded copy diverges");
        }
        var loads = seen.Where(e => e.Kind == EventKinds.TradeLoaded).Select(e => (e.Tick, Town: e.Target, Kind: (ResourceKind)e.Reason, e.Amount)).ToList();
        Check(loads.Count == 2 && loads[1].Town == 3 && loads[1].Kind == ResourceKind.Wood && loads[1].Amount == 1 && loads[1].Tick < FirstSaleTick(seen),
            $"the other seller sent the 1 wood it lacked before the first load arrived (spent at {t0}; loads {string.Join(",", loads)}; first sale {FirstSaleTick(seen)})");
        var sold = Sales(seen, 2, ResourceKind.Wood).OrderBy(u => u).ToList();
        Check(sold.SequenceEqual([1, 4]) && Town(world, 2).Wood == 30, $"4 and the 1 it lacked ([{string.Join(",", sold)}]; wood {Town(world, 2).Wood})");
        Check(world.ReadSettlements().Sum(s => s.Wood) == 225 && Coins(world) == 250, $"wood and coins add up ({world.ReadSettlements().Sum(s => s.Wood)}, {Coins(world)})");
    }

    // The wood version of Elsewhere: two towns short of wood, both 20 tiles from both sellers.
    private static void ElsewhereWood()
    {
        var (world, seen) = Market(Need, [new(6, 8, false, 300), new(26, 8, true, 40, Wood: 26), new(46, 8, false, 300), new(26, 28, true, 40, Wood: 20)]);
        Run(world, 12 * Day, seen);
        long firstSale = FirstSaleTick(seen);
        var early = seen.Where(e => e.Kind == EventKinds.TradeLoaded && e.Tick < firstSale).Select(e => e.Actor).ToList();
        var firstBuyers = early.Select(t => seen.First(e => e.Kind == EventKinds.TradeSold && e.Actor == t).Target).OrderBy(b => b).ToList();
        Check(firstBuyers.SequenceEqual([2L, 4L]), $"both sellers set out before the first sale, to different towns ({string.Join(",", firstBuyers)})");
        Check(Town(world, 2).Wood == 30 && Town(world, 4).Wood == 30, $"both bought their shortfall (wood {Town(world, 2).Wood}, {Town(world, 4).Wood})");
        Check(world.ReadSettlements().Sum(s => s.Wood) == 246, $"wood adds up ({world.ReadSettlements().Sum(s => s.Wood)})");
    }

    // No town here has trees in reach, so after the first daily timber check all of them are treeless (MKT). While the wood on
    // the road covers the buyer, no town is told a treeless town would buy wood from it, so none would send members to cut wood
    // to sell; once the buyer spends some and is short again, they are.
    private static void CutForSaleCovered()
    {
        var (world, seen) = Market(Need, [new(6, 8, false, 300), new(26, 8, true, 40, Wood: 30), new(46, 8, false, 300)]);
        Run(world, Day + 10, seen);
        Check(Loads(seen) == 0 && !world.HasTreelessWoodBuyerForTest(3), "no wood wanted yet");
        var t = Town(world, 2);
        world.SetStorageForTest(2, t.Food, 26, t.Coins);
        Check(world.HasTreelessWoodBuyerForTest(1) && world.HasTreelessWoodBuyerForTest(3), "short of 4 wood: both sellers are asked for wood");
        Run(world, 2 * Day, seen, () => Loads(seen) > 0);
        Check(Loads(seen) == 1 && !world.HasTreelessWoodBuyerForTest(1) && !world.HasTreelessWoodBuyerForTest(3), "covered by the load on the road: neither is");
        t = Town(world, 2);
        world.SetStorageForTest(2, t.Food, 25, t.Coins);
        Check(world.HasTreelessWoodBuyerForTest(3), "it spends 1, so the load no longer covers it: asked again");
    }

    // The player takes over the first trader on the road and keeps it: the load may never arrive, so it no longer counts, and
    // the other seller sends the 4. A copy loaded while the player holds the trader decides the same.
    private static void Possessed()
    {
        var (world, seen) = TwoSellers(36);
        Run(world, 2 * Day, seen, () => Loads(seen) > 0);
        var first = seen.First(e => e.Kind == EventKinds.TradeLoaded);
        Run(world, 5, seen);
        Check(Loads(seen) == 1, $"covered ({Loads(seen)})");
        world.SubmitCommand(new PossessCommand(W, Player, CommandModes.Player, first.Actor));
        Run(world, 1, seen);
        Check(world.ReadPossession(Player) == first.Actor, "the player holds the first trader");
        var copy = Reload(world);
        for (int i = 0; i < 6 * Day; i++)
        {
            Run(world, 1, seen);
            copy.Step();
            if (i % 20 == 0) Check(copy.StateHash() == world.StateHash(), $"tick {world.LastCompletedTick}: the loaded copy diverges");
        }
        Check(Sales(seen, 2).SequenceEqual([4]) && PaidTo(seen, 2).SequenceEqual([3L]) && Town(world, 2).Food == 40,
            $"the other seller sent the 4 ([{string.Join(",", Sales(seen, 2))}] paid to {string.Join(",", PaidTo(seen, 2))}; food {Town(world, 2).Food})");
        Check(FoodInStores(world) == 632 && Coins(world) == 250, $"food and coins add up, 4 still in the held trader's hands ({FoodInStores(world)}, {Coins(world)})");
    }

    // The player holds the first trader while the other seller, whose members look for work every few ticks, plans a load for
    // the buyer (a held load does not cover it), and hands the trader back before that load is booked. The load on the road
    // counts again, so the plan is dropped: no second load is sent, and the trader delivers. A copy saved while the trader was
    // held, and handed back at the same tick, decides the same.
    private static void HandedBack()
    {
        var (world, seen) = TwoSellers(36, readTicks: 4);
        Run(world, 2 * Day, seen, () => Loads(seen) > 0);
        var first = seen.First(e => e.Kind == EventKinds.TradeLoaded);
        Run(world, 5, seen);
        Check(Loads(seen) == 1, $"covered: no second load ({Loads(seen)})");
        world.SubmitCommand(new PossessCommand(W, Player, CommandModes.Player, first.Actor));
        long held = world.LastCompletedTick + 1;
        // A seller here has no other work (no farm, no trees, full stores): a member of town 3 that starts work as a trader has
        // planned a load for a buyer. It books the load at its store, at the earliest on the next tick.
        bool Planned() => seen.Any(e => e.Kind == EventKinds.ActionStarted && e.Reason == (int)ActionKind.Work && e.Tick >= held
            && world.ReadEntityDetails(W, new EntityId(e.Actor)) is { SettlementId: 3, Job: Job.Trader });
        Run(world, Day, seen, Planned);
        Check(world.ReadPossession(Player) == first.Actor && Planned() && Loads(seen) == 1,
            $"held: the other seller has planned a load for the buyer and not booked it yet (planned: {Planned()}; {Loads(seen)} loads)");
        var copy = Reload(world);
        world.SubmitCommand(new ReleaseCommand(W, Player, CommandModes.Player));
        copy.SubmitCommand(new ReleaseCommand(W, Player, CommandModes.Player));
        Run(world, 1, seen);
        copy.Step();
        Check(world.ReadPossession(Player) == 0, "handed back");
        bool same = copy.StateHash() == world.StateHash();
        Check(Loads(seen) == 1 && same,
            $"tick {world.LastCompletedTick}: handed back, so the other seller's plan is dropped ({Loads(seen)} loads; the copy saved while held {(same ? "agrees" : "differs")})");
        for (int i = 0; i < 6 * Day; i++)
        {
            Run(world, 1, seen);
            copy.Step();
            if (i % 20 == 0) Check(copy.StateHash() == world.StateHash(), $"tick {world.LastCompletedTick}: the loaded copy diverges");
        }
        Check(Loads(seen) == 1 && Sales(seen, 2).SequenceEqual([4]) && PaidTo(seen, 2).SequenceEqual([1L]) && Town(world, 2).Food == 40,
            $"the first trader delivered; no second load ({Loads(seen)} loads; [{string.Join(",", Sales(seen, 2))}] paid to {string.Join(",", PaidTo(seen, 2))}; food {Town(world, 2).Food})");
    }

    private static void TripFails()
    {
        // A wall at x = 16 with one gap at (16,8) stands between the first seller and the buyer; the gap closes while its load is
        // on the road, so the trip fails and the load goes home.
        var walls = Enumerable.Range(1, 32).Where(y => y != 8).Select(y => (16, y)).ToArray();
        var (world, seen) = Market(Need, [new(6, 8, false, 300), new(26, 8, true, 36), new(46, 8, false, 300)], walls);
        Run(world, 2 * Day, seen, () => Loads(seen) > 0);
        var load = seen.First(e => e.Kind == EventKinds.TradeLoaded);
        Check(load.Target == 1, $"the first seller set out ({load.Target})");
        Run(world, 2 * Day, seen, () => world.LivePositionsForTest().First(p => p.Id == load.Actor).X >= 11);
        Check(Loads(seen) == 1, $"covered while the load is on the road ({Loads(seen)})");
        world.SubmitCommand(new SetTerrainCommand(W, God, CommandModes.God, 16, 8, Terrain.Mountain));
        Run(world, 6 * Day, seen);
        Check(seen.Any(e => e.Kind == EventKinds.PathFailed && e.Actor == load.Actor), "the trip failed");
        Check(Sales(seen, 2).SequenceEqual([4]) && PaidTo(seen, 2).SequenceEqual([3L]) && Town(world, 2).Food == 40,
            $"the other seller sent the 4 ([{string.Join(",", Sales(seen, 2))}] paid to {string.Join(",", PaidTo(seen, 2))}; food {Town(world, 2).Food})");
        Check(Town(world, 1).Food == 300, $"the failed load came home ({Town(world, 1).Food})");
        Check(FoodInStores(world) == 636 && Coins(world) == 250, $"food and coins add up ({FoodInStores(world)}, {Coins(world)})");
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
        // Legacy trade: a town buys below its food target (60) and a seller sends a full load (8) to the nearest buyer; goods on
        // the road are not counted. The second seller can sell only once the first load is on the road (it is given food and
        // coins then, which also moves the market): it still sends. 56 + 8 + 8 = 72.
        var (world, seen) = Market(TradeConfig.Default, [new(6, 8, false, 300), new(26, 8, true, 56), new(46, 8, false, 100)]);
        Run(world, 2 * Day, seen, () => Loads(seen) > 0);
        Check(Loads(seen) == 1 && seen.First(e => e.Kind == EventKinds.TradeLoaded).Target == 1, "the first seller set out alone");
        world.SetStorageForTest(3, 300, 100, 100);
        Run(world, 6 * Day, seen);
        var sold = Sales(seen, 2);
        Check(sold.SequenceEqual([8, 8]) && Town(world, 2).Food == 72, $"both sellers sent a load ([{string.Join(",", sold)}]; food {Town(world, 2).Food})");
    }
}
