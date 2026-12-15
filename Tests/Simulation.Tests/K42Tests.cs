using FantasyWorld.Simulation;
using System.Collections.Immutable;
using static FantasyWorld.Simulation.SpeciesCatalog;

/// <summary>
/// K42: a bounded route search can find the way out and spend its nodes on the way back, and the trader then never came home.
/// After a failed search for the way home the next one starts from home, and the way it finds is walked backwards.
/// </summary>
internal static class K42Tests
{
    private const long God = 7;
    private const int Day = 200;
    private static readonly WorldId W = new(1);

    public static (string, Action)[] Cases =>
    [
        ("K42 a trader whose search for the way home spends its nodes walks back the way found from home, with cargo or without; a reload changes nothing", WayBack),
        ("K42 the search from home may use twice a route's nodes", TwiceTheNodes),
        ("K42 the search from home stays within a tick's node budget", WithinTheTick),
        ("K42 someone not on a trip, whose last work search failed, looks for the way home from where they are", OnlyOnATrip),
        ("K42 a cooldown from before the trip is not a failed way home: the first search starts from where they are", OldCooldown),
        ("K42 once the way from home is found, a new way looked for on that walk (for a danger seen) starts from where they are", NewWayOnTheWalk),
        ("K42 the search from home keeps no nodes back for a way round danger, which it does not look for", NoDetourReserve),
        ("K42 where the first search finds the way home none starts from home", NotNeeded),
    ];

    private static void Check(bool ok, string message)
    {
        if (!ok) throw new Exception(message);
    }

    // Ashford (4,12) in a walled yard whose only way out is a lane along the south and east edge, into the far corner of
    // Brook's wide field. From Ashford the lane leaves little to search; from Brook (18,12) the search fills the field first.
    private static string[] Lane() =>
        [.. Enumerable.Range(0, 24).Select(y => new string([.. Enumerable.Range(0, 48).Select(x =>
            x is >= 1 and <= 8 && y is >= 8 and <= 16 || x is >= 12 and <= 43 && y is >= 2 and <= 19 // yard, field
            || x == 4 && y is > 16 and <= 22 || y == 22 && x is >= 4 and <= 46 || x == 46 && y is >= 2 and <= 22
            || y == 2 && x is > 43 and <= 46 ? '.' : '^')]))];

    private static string[] Grass() => [.. Enumerable.Range(0, 24).Select(_ => new string('.', 48))];

    private static SimulationWorld World(int routeNodes, MindConfig? mind = null, string[]? rows = null, BodyConfig? body = null)
    {
        var world = new SimulationWorld(new SimulationOptions
        {
            WorldId = W, Seed = 5, MapWidth = 48, MapHeight = 24, Map = MapOverride.FromRows(rows ?? Lane(), []),
            Species = Default, Calendar = new CalendarConfig(Day, 7),
            Vitals = new VitalsConfig(0, 0, 0, 0, 0, 250_000, 100_000, 4),
            Mind = (mind ?? MindConfig.Default) with { FatiguePerTick = 0 },
            Settlements = SettlementConfig.Default with { Radius = 4, FarmPlots = 0, WoodTarget = 0 },
            Trade = TradeConfig.Default with { RouteNodeBudget = routeNodes },
            Body = body ?? BodyConfig.Default,
            Grants = ImmutableSortedDictionary<long, AuthorityGrant>.Empty.Add(God, AuthorityGrant.God),
        });
        world.SubmitCommand(new FoundSettlementCommand(W, God, CommandModes.God, 4, 12, Faction.Human, "Ashford"));
        world.SubmitCommand(new FoundSettlementCommand(W, God, CommandModes.God, 18, 12, Faction.Human, "Brook"));
        world.Step();
        Check(world.ReadSettlements().Count == 2, "both towns founded");
        world.SetStorageForTest(1, 2000, 0, 0);
        world.SetStorageForTest(2, 0, 0, 100); // short of food, with coins to pay
        for (int i = 0; i < 3; i++)
            world.SubmitCommand(new SpawnEntityCommand(W, God, CommandModes.God, 3 + i, 12, Human, i % 2 == 0 ? Sex.Female : Sex.Male));
        world.Step();
        return world;
    }

    private static int Out(SimulationWorld world) => world.ReadSettlements()[0].TradersOut;

    /// <summary>Runs until a trader of Ashford has loaded; its id.</summary>
    private static long Loaded(SimulationWorld world)
    {
        long cursor = 0;
        for (int i = 0; i < 4 * Day; i++)
        {
            world.Step();
            var page = world.ReadEvents(cursor, 256);
            Check(page.Status == PageStatus.Ok, "event page");
            foreach (var e in page.Records)
                if (e.Kind == EventKinds.TradeLoaded) return e.Actor;
            cursor = page.NextCursor;
        }
        throw new Exception("no trader set out");
    }

    private static (int X, int Y) At(SimulationWorld world, long id)
    {
        var p = world.LivePositionsForTest().First(p => p.Id == id);
        return (p.X, p.Y);
    }

    private static SimulationWorld Reload(SimulationWorld world)
    {
        using var stream = new MemoryStream();
        world.Save(stream);
        stream.Position = 0;
        return SimulationWorld.Load(stream);
    }

    private static void WayBack()
    {
        // Brook pays (the trader walks back with nothing), or cannot by the time the load arrives (it walks back with it).
        foreach (bool pays in new[] { true, false })
        {
            var world = World(300);
            long trader = Loaded(world);
            if (!pays) world.SetStorageForTest(2, 0, 0, 0);
            bool arrived = false, failed = false;
            SimulationWorld? copy = null;
            var last = At(world, trader);
            long cursor = world.ReadEvents(0, 1).LatestSequence;
            for (int i = 0; i < 8 * Day && Out(world) > 0; i++)
            {
                world.Step();
                copy?.Step();
                var at = At(world, trader);
                Check(Math.Abs(at.X - last.X) + Math.Abs(at.Y - last.Y) <= 1, $"one tile a step: {last} to {at}");
                last = at;
                arrived |= at == (18, 12);
                var page = world.ReadEvents(cursor, 256);
                cursor = page.NextCursor;
                failed |= page.Records.Any(e => e.Kind == EventKinds.PathFailed && e.Actor == trader);
                if (failed) copy ??= Reload(world); // in the cooldown between the two searches
            }
            Check(arrived && failed, $"the trader reached Brook and its first search for the way home failed (pays {pays})");
            Check(world.RoutesFromHome == 1, $"one search from home, not {world.RoutesFromHome}");
            Check(Out(world) == 0 && last == (4, 12), $"the trader came home (pays {pays})");
            Check(copy!.StateHash() == world.StateHash(), "a world reloaded between the two searches goes on the same");

            // Days later the failed search is forgotten: from the lane the way home is found at once.
            world.SetStorageForTest(1, 100, 0, 0); // enough to keep, none to sell: no work, so no other search fails
            for (int i = 0; i < 2 * Day; i++) world.Step();
            Strand(world, trader, 4, 20);
            for (int i = 0; i < Day && Out(world) > 0; i++) world.Step();
            Check(Out(world) == 0 && world.RoutesFromHome == 1, $"home from the lane, {world.RoutesFromHome} searches from home in all");
        }
    }

    /// <summary>A member of Ashford at the end of a trade trip, standing at Brook unless told otherwise.</summary>
    private static void Strand(SimulationWorld world, long id = 0, int x = 18, int y = 12)
    {
        if (id == 0) id = world.LivePositionsForTest().Min(p => p.Id);
        world.MoveForTest(id, x, y);
        world.SetTradeStateForTest(id, partner: 0, onTrip: true);
        var town = world.ReadSettlements()[0];
        world.SetSettlementCountersForTest(1, town.Population, town.Guards, 1);
        world.SetStorageForTest(2, 1000, 0, 0); // Brook lacks nothing: nobody else sets out
        Check(Out(world) == 1, "one trader is out");
    }

    private static void TwiceTheNodes()
    {
        // From home the way to Brook takes 150 to 200 nodes: more than a route's 120, within twice that.
        var world = World(120);
        Strand(world);
        long most = 0;
        for (int i = 0; i < 8 * Day && Out(world) > 0; i++)
        {
            world.Step();
            if (world.RoutesFromHome > 0) most = Math.Max(most, world.LastPathExpansions);
        }
        Check(Out(world) == 0, "the trader came home");
        Check(most is > 120 and <= 240, $"the search from home took {most} nodes, {world.RoutesFromHome} from home");
    }

    private static void WithinTheTick()
    {
        var world = World(300, MindConfig.Default with { PathNodeBudgetPerTick = 400, SearchNodeBudget = 200 }, Shut());
        Strand(world);
        long most = 0;
        for (int i = 0; i < 4 * Day; i++)
        {
            world.Step();
            most = Math.Max(most, world.LastPathExpansions);
        }
        Check(world.RoutesFromHome > 1, "the way home was searched from home, more than once");
        Check(most is > 300 and <= 400, $"a tick's searches took {most} nodes of 400");
    }

    // A wall along x = 10 and y = 6 leaves each town more than 400 tiles and no way between them: each search spends what it has.
    private static string[] Shut() =>
        [.. Enumerable.Range(0, 24).Select(y => new string([.. Enumerable.Range(0, 48).Select(x => x == 10 && y >= 6 || y == 6 && x >= 10 ? '^' : '.')]))];

    private static void OnlyOnATrip()
    {
        var world = World(2000);
        world.SetStorageForTest(1, 0, 0, 0); // short of food, with none to find: every search for work fails
        world.SetStorageForTest(2, 0, 0, 0);
        long failed = 0, cursor = 0;
        bool away = false;
        for (int i = 0; i < 4 * Day; i++)
        {
            world.Step();
            var page = world.ReadEvents(cursor, 256);
            cursor = page.NextCursor;
            foreach (var e in page.Records)
            {
                if (e.Kind != EventKinds.PathFailed || away) continue;
                failed++;
                world.MoveForTest(e.Actor, 46, 10); // far down the lane: the next work is the way home
                away = true;
            }
        }
        Check(failed > 0, "a search for work failed");
        Check(world.RoutesFromHome == 0, $"{world.RoutesFromHome} searches from home");
    }

    private static void OldCooldown()
    {
        // A work cooldown that ran out just before they loaded (a search that failed, an animal fed), and a buyer close by.
        var world = World(2000, rows: Grass());
        var ids = world.LivePositionsForTest().Select(p => p.Id).ToList();
        for (int i = 0; i < Day && Out(world) == 0; i++)
        {
            foreach (long id in ids) world.SetWorkCooldownForTest(id, world.LastCompletedTick);
            world.Step();
        }
        long trader = ids.Single(world.OnTripForTest);
        Check(world.WorkCooldownForTest(trader) == 0, "loading forgets the cooldown");
        world.MoveForTest(trader, 17, 12); // beside the buyer: sold and on the way home within the old window
        for (int i = 0; i < 4 * Day && Out(world) > 0; i++) world.Step();
        Check(Out(world) == 0 && world.RoutesFromHome == 0, $"home, {world.RoutesFromHome} searches from home");
    }

    private static void NewWayOnTheWalk()
    {
        var world = World(300);
        Strand(world);
        long trader = world.LivePositionsForTest().Min(p => p.Id);
        world.SetWorkCooldownForTest(trader, world.LastCompletedTick + 1); // the first search has just failed
        world.WalkHomeForTest(trader);
        world.Step();
        Check(world.RoutesFromHome == 1 && world.WorkCooldownForTest(trader) == 0, $"the way found from home ends the failure ({world.RoutesFromHome} from home, cooldown {world.WorkCooldownForTest(trader)})");
        world.MoveForTest(trader, 4, 20); // the lane: from here a plain search finds the way, so none starts from home again
        world.WalkHomeForTest(trader);
        for (int i = 0; i < Day && Out(world) > 0; i++) world.Step();
        Check(Out(world) == 0 && world.RoutesFromHome == 1, $"a new way looked for within the window starts from here ({world.RoutesFromHome})");
    }

    private static void NoDetourReserve()
    {
        // Two traders who both remember a danger search from home in one tick of 500 nodes: 240 at most for each. Kept for a
        // way round danger, another 240 would leave the second waiting for the next tick.
        var world = World(120, MindConfig.Default with { PathNodeBudgetPerTick = 500 }, body: BodyConfig.Realistic with { GuardsKeepWatch = false });
        var ids = world.LivePositionsForTest().Select(p => p.Id).OrderBy(i => i).Where((_, n) => n != 1).ToList(); // the two women: a pair would stop to mate
        foreach (long id in ids) Strand(world, id);
        foreach (long id in ids)
        {
            world.RememberDangerForTest(id, 30, 10);
            world.SetWorkCooldownForTest(id, world.LastCompletedTick + 1);
            world.WalkHomeForTest(id);
        }
        world.Step();
        Check(world.RoutesFromHome == 2 && world.PendingPathRequests == 0, $"both search in the same tick ({world.RoutesFromHome}, {world.LastPathExpansions} nodes)");
    }

    private static void NotNeeded()
    {
        var world = World(2000, rows: Grass());
        Loaded(world);
        for (int i = 0; i < 4 * Day && Out(world) > 0; i++) world.Step();
        Check(Out(world) == 0, "the trader came home");
        Check(world.RoutesFromHome == 0, "no search from home");
    }
}
