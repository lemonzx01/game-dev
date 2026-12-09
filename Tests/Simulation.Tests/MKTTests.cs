using FantasyWorld.Simulation;
using System.Collections.Immutable;
using static FantasyWorld.Simulation.SpeciesCatalog;

/// <summary>
/// MKT need-driven trade: a town buys food when it is short for its members and wood below its stock target; a seller keeps what it
/// needs and sells one load above that; a load never exceeds the buyer's shortfall; a town with trees cuts a little extra to sell
/// while a buyer exists; a town with no trees in reach stops sending members out for wood.
/// </summary>
internal static class MKTTests
{
    private const long God = 7;
    private const int Day = 200;
    private static readonly WorldId W = new(1);
    private static readonly TradeConfig Need = TradeConfig.Default with { NeedTrade = true, FoodBuyPerMember = 4, FoodKeepPerMember = 7, CutForSaleEvery = 3 };

    public static (string, Action)[] Cases =>
    [
        ("MKT a town with no trees in reach buys wood and builds a house, also across save and load", TreelessTownBuildsWithBoughtWood),
        ("MKT a town that cannot pay buys no wood; a town with trees cuts its own and may also buy", WhoBuysWood),
        ("MKT a lean town buys food up to its need; the seller keeps its own", LeanTownBuysFood),
        ("MKT towns with full stores do not trade food", RichTownsDoNotTrade),
        ("MKT a town with trees cuts extra wood only while a town with no trees wants it", CutForSale),
        ("MKT the realism preset turns need-driven trade on; bad settings are refused", PresetAndValidation),
    ];

    private static void Check(bool ok, string message)
    {
        if (!ok) throw new Exception(message);
    }

    // 56x28 open grass (like R5Tests.Open); towns at (12,12) and (36,12). No needs rise and nothing grows. `trees` puts wood nodes
    // on forest tiles beside a town centre (index 0 or 1).
    private static SimulationWorld Open(TradeConfig trade, int houseCost = 20, int[]? trees = null)
    {
        const int width = 56, height = 28;
        (int X, int Y)[] towns = [(12, 12), (36, 12)];
        var rows = Enumerable.Range(0, height).Select(y => y == 0 || y == height - 1 ? new string('^', width) : "^" + new string('.', width - 2) + "^").ToArray();
        var resources = new List<ResourcePlacement>();
        foreach (int t in trees ?? [])
            for (int k = 0; k < 4; k++)
            {
                int x = towns[t].X - 3 + k * 2, y = towns[t].Y - 4;
                rows[y] = rows[y][..x] + "T" + rows[y][(x + 1)..];
                resources.Add(new ResourcePlacement(x, y, ResourceKind.Wood, 50));
            }
        var world = new SimulationWorld(new SimulationOptions
        {
            WorldId = W, Seed = 5, MapWidth = width, MapHeight = height, Map = MapOverride.FromRows(rows, [.. resources]),
            Species = Default, Calendar = new CalendarConfig(Day, 7),
            Vitals = new VitalsConfig(0, 0, 0, 0, 0, 250_000, 100_000, 4),
            Mind = MindConfig.Default with { FatiguePerTick = 0 },
            Settlements = SettlementConfig.Default with { FarmPlots = 0, FoodTarget = 60, WoodTarget = 30, HouseCost = houseCost },
            Economy = EconomyConfig.Realistic with { FoodSpoilPerMille = 0, MigrateAfterLeanDays = 0 },
            Trade = trade,
            Magic = MagicConfig.Default with { MinScholarshipLevel = 10 },
            Grants = ImmutableSortedDictionary<long, AuthorityGrant>.Empty.Add(God, AuthorityGrant.God),
        });
        for (int i = 0; i < towns.Length; i++)
            world.SubmitCommand(new FoundSettlementCommand(W, God, CommandModes.God, towns[i].X, towns[i].Y, i == 0 ? Faction.Human : Faction.Demon, $"Town{i + 1}"));
        world.Step();
        Check(world.ReadSettlements().Count == towns.Length, "towns founded");
        return world;
    }

    private static void Spawn(SimulationWorld w, int x, int y, int count, int species)
    {
        for (int i = 0; i < count; i++)
            w.SubmitCommand(new SpawnEntityCommand(W, God, CommandModes.God, x + i % 4, y + i / 4, species, i % 2 == 0 ? Sex.Female : Sex.Male));
        w.Step();
    }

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

    private static long Sold(List<WorldEvent> seen, int buyer, ResourceKind kind) =>
        seen.Where(e => e.Kind == EventKinds.TradeSold && e.Target == buyer && e.Reason == (int)kind).Sum(e => (long)e.Amount);

    private static void TreelessTownBuildsWithBoughtWood()
    {
        var world = Open(Need);
        world.SetStorageForTest(1, 500, 100, 0);
        world.SetStorageForTest(2, 200, 0, 250);
        Spawn(world, 12, 13, 3, Human);
        Spawn(world, 36, 13, 2, Demon);
        var seen = new List<WorldEvent>();
        bool started = false;
        SimulationWorld? copy = null;
        var copySeen = new List<WorldEvent>();
        for (int t = 0; t < 40 * Day && !started; t++)
        {
            Run(world, 1, seen);
            started = seen.Any(e => e.Kind == EventKinds.HouseStarted && e.Target == 2);
            // Save once, while the first wood load is on the road; the copy must live the same life.
            if (copy is null && seen.Any(e => e.Kind == EventKinds.TradeLoaded && e.Reason == (int)ResourceKind.Wood) && Sold(seen, 2, ResourceKind.Wood) == 0)
                copy = Reload(world);
        }
        Check(copy is not null, "a wood load set out");
        Check(started, $"town 2 started a house with bought wood (bought {Sold(seen, 2, ResourceKind.Wood)}, wood {Town(world, 2).Wood}, coins {Town(world, 2).Coins})");
        Check(Sold(seen, 2, ResourceKind.Wood) >= 20, "it bought at least a house's worth");
        Check(!seen.Any(e => e.Kind == EventKinds.TradeSold && e.Target == 2 && e.Reason == (int)ResourceKind.Wood && e.Amount > 8), "loads stay within LoadUnits");
        Check(Town(world, 1).Coins + Town(world, 2).Coins == 250, "coins only move between the towns");
        Check(Town(world, 1).Wood >= 30, "the seller kept its own wood");
        long buildTicks = 0;
        for (; buildTicks < 20 * Day && !seen.Any(e => e.Kind == EventKinds.HouseBuilt && e.Target == 2); buildTicks++) Run(world, 1, seen);
        Check(seen.Any(e => e.Kind == EventKinds.HouseBuilt && e.Target == 2), "and finished it");
        // Once stocked to its target the town stops buying wood.
        Run(world, 5 * Day, seen);
        long bought = Sold(seen, 2, ResourceKind.Wood);
        Run(world, 5 * Day, seen);
        Check(Town(world, 2).Wood <= 30 && Sold(seen, 2, ResourceKind.Wood) == bought, $"no wood past its target ({Town(world, 2).Wood})");

        // The reloaded copy, run as long, ends in the same state.
        long target = world.LastCompletedTick;
        while (copy!.LastCompletedTick < target) copy.Step();
        Check(copy.StateHash() == world.StateHash(), "save mid-trip continues identically");
    }

    private static void WhoBuysWood()
    {
        // Cannot pay: no load, no house.
        var broke = Open(Need);
        broke.SetStorageForTest(1, 500, 100, 0);
        broke.SetStorageForTest(2, 200, 0, 0);
        Spawn(broke, 12, 13, 3, Human);
        Spawn(broke, 36, 13, 2, Demon);
        var seen = new List<WorldEvent>();
        Run(broke, 10 * Day, seen);
        Check(!seen.Any(e => e.Kind == EventKinds.TradeLoaded && e.Reason == (int)ResourceKind.Wood), "no wood for a town that cannot pay");
        Check(!seen.Any(e => e.Kind == EventKinds.HouseStarted && e.Target == 2), "and no house");

        // Trees in reach: the town cuts its own wood and may also buy from a neighbour with spare.
        var wooded = Open(Need, trees: [1]);
        wooded.SetStorageForTest(1, 500, 100, 0);
        wooded.SetStorageForTest(2, 200, 0, 250);
        Spawn(wooded, 12, 13, 3, Human);
        Spawn(wooded, 36, 13, 2, Demon);
        seen.Clear();
        Run(wooded, 20 * Day, seen, () => seen.Any(e => e.Kind == EventKinds.HouseStarted && e.Target == 2));
        Check(seen.Any(e => e.Kind == EventKinds.HouseStarted && e.Target == 2), "it starts a house");
        Run(wooded, 20 * Day, seen, () => seen.Any(e => e.Kind == EventKinds.HouseBuilt && e.Target == 2));
        Check(seen.Any(e => e.Kind == EventKinds.HouseBuilt && e.Target == 2), "and finishes it");
        Check(Town(wooded, 1).Wood >= 30, "the seller kept its own wood");
        Check(seen.Any(e => e.Kind == EventKinds.Gathered && e.Target == 2 && e.Reason == (int)ResourceKind.Wood), "its members still cut wood");
    }

    private static void LeanTownBuysFood()
    {
        // One seller sends one load at a time, each capped at what the buyer still lacks: 8 + 8 + 4 fills 20 to exactly 40. The
        // seller has no wood and no trees in reach: it does not chase wood that is not there, so it still exports its food.
        var world = Open(Need, houseCost: 0);
        world.SetStorageForTest(1, 300, 0, 0);
        world.SetStorageForTest(2, 20, 100, 250);
        Spawn(world, 12, 13, 3, Human);
        Spawn(world, 36, 13, 10, Demon); // needs 4 x 10 = 40, has 20
        var seen = new List<WorldEvent>();
        Run(world, 15 * Day, seen);
        var sold = seen.Where(e => e.Kind == EventKinds.TradeSold && e.Target == 2 && e.Reason == (int)ResourceKind.Food).Select(e => e.Amount).ToList();
        Check(sold.SequenceEqual([8, 8, 4]) && Town(world, 2).Food == 40, $"bought exactly its shortfall ({string.Join(",", sold)}; food {Town(world, 2).Food})");
        Check(Town(world, 1).Food == 280 && Town(world, 1).Coins + Town(world, 2).Coins == 250, "the seller's food and the coins add up");

        // 30 food for 5 members is enough (4 each): no trade.
        var fed = Open(Need, houseCost: 0);
        fed.SetStorageForTest(1, 300, 100, 0);
        fed.SetStorageForTest(2, 30, 100, 250);
        Spawn(fed, 12, 13, 3, Human);
        Spawn(fed, 36, 13, 5, Demon);
        seen.Clear();
        Run(fed, 5 * Day, seen);
        Check(!seen.Any(e => e.Kind == EventKinds.TradeLoaded), "a fed town buys nothing");

        // A big seller keeps 7 a member: 10 members keep 70, so 75 food sells nothing; at 90 it sells down to no less than 70.
        var big = Open(Need, houseCost: 0);
        big.SetStorageForTest(1, 75, 100, 0);
        big.SetStorageForTest(2, 0, 100, 250);
        Spawn(big, 12, 13, 10, Human);
        Spawn(big, 36, 13, 10, Demon);
        seen.Clear();
        Run(big, 5 * Day, seen);
        Check(!seen.Any(e => e.Kind == EventKinds.TradeLoaded), "a seller near its own keep sells nothing");
        big.SetStorageForTest(1, 90, 100, 0);
        Run(big, 15 * Day, seen);
        Check(seen.Any(e => e.Kind == EventKinds.TradeSold && e.Target == 2), "with a load to spare it sells");
        Check(Town(big, 1).Food >= 70, $"and keeps 7 a member ({Town(big, 1).Food})");
    }

    private static void RichTownsDoNotTrade()
    {
        var world = Open(Need, houseCost: 0);
        world.SetStorageForTest(1, 300, 100, 250);
        world.SetStorageForTest(2, 300, 100, 250);
        Spawn(world, 12, 13, 10, Human);
        Spawn(world, 36, 13, 10, Demon);
        var seen = new List<WorldEvent>();
        long scans = world.TradeDealScans;
        Run(world, 10 * Day, seen);
        Check(!seen.Any(e => e.Kind == EventKinds.TradeLoaded), "towns with full stores do not trade");
        Check(world.TradeDealScans - scans <= 4, $"idle towns keep their deal cached ({world.TradeDealScans - scans} scans)");
    }

    private static void CutForSale()
    {
        // The seller starts at its wood target; only wood cut beyond that can be sold. Several members gathering at once can
        // overshoot the target a little by themselves, so the same world with cutting for sale switched off is the control.
        (long Sold, bool Housed, long Highest) Trade(bool buyer, int cutEvery, bool buyerHasTrees = false, int buyerMembers = 2)
        {
            var world = Open(Need with { CutForSaleEvery = cutEvery }, trees: buyerHasTrees ? [0, 1] : [0]);
            world.SetStorageForTest(1, 500, 30, 0);
            world.SetStorageForTest(2, 200, 0, buyer ? 250 : 0);
            Spawn(world, 12, 13, 4, Human);
            if (buyerMembers > 0) Spawn(world, 36, 13, buyerMembers, Demon);
            var seen = new List<WorldEvent>();
            long highest = 0;
            for (int t = 0; t < 25 * Day; t++)
            {
                Run(world, 1, seen);
                highest = Math.Max(highest, Town(world, 1).Wood);
            }
            Check(Town(world, 1).Coins + Town(world, 2).Coins == (buyer ? 250 : 0), "coins only move");
            return (Sold(seen, 2, ResourceKind.Wood), seen.Any(e => e.Kind == EventKinds.HouseStarted && e.Target == 2), highest);
        }
        var cutting = Trade(true, 3);
        var notCutting = Trade(true, 0);
        Check(cutting.Sold >= 20 && cutting.Housed, $"the town with trees cut and sold a house's worth ({cutting.Sold})");
        Check(notCutting.Sold < cutting.Sold, $"cutting for sale is what supplied it ({notCutting.Sold} without, {cutting.Sold} with)");
        // With nobody to sell to, the seller lives exactly as if cutting for sale were off.
        var noBuyer = Trade(false, 3);
        var noBuyerNoCutting = Trade(false, 0);
        Check(noBuyer.Sold == 0 && !noBuyer.Housed, "no buyer, no wood sold");
        Check(noBuyer.Highest == noBuyerNoCutting.Highest, $"no buyer, no extra cutting ({noBuyer.Highest} vs {noBuyerNoCutting.Highest})");
        // A buyer with trees in reach gets no extra cutting, even one that stays a buyer (an empty town cannot cut for itself).
        var woodedBuyer = Trade(true, 3, buyerHasTrees: true, buyerMembers: 0);
        var woodedBuyerNoCutting = Trade(true, 0, buyerHasTrees: true, buyerMembers: 0);
        Check(woodedBuyer == woodedBuyerNoCutting, $"no extra cutting for a buyer with trees ({woodedBuyer} vs {woodedBuyerNoCutting})");
    }

    private static void PresetAndValidation()
    {
        var plain = new SimulationOptions { WorldId = W, Seed = 1 };
        var real = Realism.Apply(plain);
        Check(!plain.Trade.NeedTrade && real.Trade.NeedTrade && real.Trade.FoodKeepPerMember > real.Trade.FoodBuyPerMember, "preset");
        bool refused = false;
        try { _ = new SimulationWorld(plain with { Trade = Need with { FoodKeepPerMember = 4 } }); }
        catch (ArgumentOutOfRangeException) { refused = true; }
        Check(refused, "keeping no more than the buy level is refused");
    }
}
