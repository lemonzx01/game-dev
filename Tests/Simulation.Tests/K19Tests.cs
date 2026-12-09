using FantasyWorld.Simulation;
using System.Collections.Immutable;
using static FantasyWorld.Simulation.SpeciesCatalog;

/// <summary>
/// K19 (Body on): a feared creature that is distant and harmless no longer hides a farther one that matters. The shared
/// threat scan ranks what matters first; FIX-R4's per-person check still overlooks the harmless. Measured with
/// Tests/WorldReport: docs/reports/K19-hidden-threat.md.
/// </summary>
internal static class K19Tests
{
    private const long God = 7;
    private static readonly WorldId W = new(1);
    private static readonly BodyConfig Realistic = BodyConfig.Realistic with { GuardsKeepWatch = false };

    public static (string, Action)[] Cases =>
    [
        ("K19 an idle wolf nearer than a dragon no longer hides the dragon", DragonBehindWolf),
        ("K19 two townsfolk on one cell (shared scan) both flee the dragon", SharedCell),
        ("K19 a wolf fighting this person outranks a nearer idle one or one busy with a deer; to a neighbour it is still overlooked", BusyWolf),
        ("K19 FIX-R4 unchanged: an idle wolf alone five tiles off is left alone and remembered", WolfAlone),
        ("K19 Body off: the nearest is the threat, as before", BodyOff),
        ("K19 live equals saved and loaded across the scan", LiveEqualsLoaded),
    ];

    private static void Check(bool ok, string message)
    {
        if (!ok) throw new Exception(message);
    }

    // 48x28 open grass, a town at (12,12) with two townsmen of bravery 500 (K2 courting stays out). Each pen is a one-tile
    // pen: whoever stands in it cannot leave. Mild weather, no needs.
    private static (SimulationWorld World, long Owner, long Other) Village(BodyConfig body, params (int X, int Y)[] pens)
    {
        const int width = 48, height = 28;
        var rows = Enumerable.Range(0, height).Select(y => y == 0 || y == height - 1 ? new string('^', width) : "^" + new string('.', width - 2) + "^").ToArray();
        foreach (var (px, py) in pens)
            for (int y = py - 1; y <= py + 1; y++)
                rows[y] = new string(rows[y].Select((c, x) => Math.Abs(x - px) <= 1 && (x, y) != (px, py) ? '^' : c).ToArray());
        var climate = ClimateConfig.Default with { SpringTemperature = 12, SummerTemperature = 12, DailySwing = 0 };
        var weather = WeatherConfig.Realistic with { SpringWetPerMille = 0, SummerWetPerMille = 0, SummerDroughtPerMille = 0 };
        var world = new SimulationWorld(new SimulationOptions
        {
            WorldId = W, Seed = 17, MapWidth = width, MapHeight = height, Map = MapOverride.FromRows(rows, []),
            Species = Default, Climate = climate, Weather = weather, Calendar = new CalendarConfig(2400, 1),
            Vitals = new VitalsConfig(0, 0, 0, 0, 200, 250_000, 100_000, 4),
            Mind = MindConfig.Default with { FatiguePerTick = 0 },
            Settlements = SettlementConfig.Default with { FarmPlots = 0, FoodTarget = 0, WoodTarget = 0, HouseCost = 20 },
            Body = body,
            Magic = MagicConfig.Default with { MinScholarshipLevel = 10 },
            Grants = ImmutableSortedDictionary<long, AuthorityGrant>.Empty.Add(God, AuthorityGrant.God),
        });
        world.SubmitCommand(new FoundSettlementCommand(W, God, CommandModes.God, 12, 12, Faction.Human, "Homestead"));
        foreach (int x in new[] { 12, 13 }) world.SubmitCommand(new SpawnEntityCommand(W, God, CommandModes.God, x, 12, Human, Sex.Male));
        world.Step();
        world.SetStorageForTest(1, 200, 100, 0);
        var ids = world.LivePositionsForTest().Select(p => p.Id).OrderBy(i => i).ToArray();
        Check(ids.Length == 2, "two townsmen");
        foreach (long id in ids) world.SetBraveryForTest(id, 500);
        for (int t = 0; t < 20; t++) world.Step();
        return (world, ids[0], ids[1]);
    }

    private static long Spawn(SimulationWorld w, int x, int y, int species)
    {
        var before = w.LivePositionsForTest().Select(p => p.Id).ToHashSet();
        w.SubmitCommand(new SpawnEntityCommand(W, God, CommandModes.God, x, y, species));
        w.Step();
        return w.LivePositionsForTest().Select(p => p.Id).Single(i => !before.Contains(i));
    }

    // An idle wolf penned at (30,12) and an unhurt dragon penned at (43,12), 13 tiles apart (out of each other's sight). From
    // (35,12) the wolf is 5 tiles off and the dragon 8 (Chebyshev 8, in sight).
    private static (SimulationWorld World, long Owner, long Other, long Wolf, long Dragon) WolfAndDragon(BodyConfig body)
    {
        var (world, owner, other) = Village(body, (30, 12), (43, 12));
        long wolf = Spawn(world, 30, 12, Wolf), dragon = Spawn(world, 43, 12, Dragon);
        return (world, owner, other, wolf, dragon);
    }

    /// <summary>Steps and collects, per person, the targets of the flights and fights they start.</summary>
    private static Dictionary<long, List<long>> Reactions(SimulationWorld w, long[] ids, int ticks)
    {
        var seen = ids.ToDictionary(i => i, _ => new List<long>());
        long cursor = w.ReadEvents(0, 1).LatestSequence;
        for (int t = 0; t < ticks; t++)
        {
            w.Step();
            while (true)
            {
                var page = w.ReadEvents(cursor, 256);
                Check(page.Status == PageStatus.Ok, "event page");
                if (page.Records.Length == 0) break;
                foreach (var ev in page.Records)
                    if (ev.Kind == EventKinds.ActionStarted && seen.TryGetValue(ev.Actor, out var list) && ev.Reason is (int)ActionKind.Flee or (int)ActionKind.Defend)
                        list.Add(ev.Target);
                cursor = page.Records[^1].EventSequence;
            }
        }
        return seen;
    }

    private static void DragonBehindWolf()
    {
        var (world, owner, _, wolf, dragon) = WolfAndDragon(Realistic);
        world.MoveForTest(owner, 35, 12);
        var seen = Reactions(world, [owner], 12)[owner];
        Check(seen.Contains(dragon), $"reacts to the dragon 8 tiles off behind an idle wolf 5 tiles off ([{string.Join(",", seen)}]; wolf {wolf}, dragon {dragon})");
        Check(world.ActionOf(owner) is ActionKind.Flee or ActionKind.Defend, $"still on guard ({world.ActionOf(owner)})");
    }

    private static void SharedCell()
    {
        var (world, owner, other, _, dragon) = WolfAndDragon(Realistic);
        world.MoveForTest(owner, 35, 12);
        world.MoveForTest(other, 35, 12);
        var seen = Reactions(world, [owner, other], 12);
        foreach (long id in new[] { owner, other })
            Check(seen[id].Contains(dragon), $"{id} reacts to the dragon ([{string.Join(",", seen[id])}])");
    }

    private static void BusyWolf()
    {
        var (world, owner, other) = Village(Realistic, (30, 12), (41, 12), (8, 24));
        long idle = Spawn(world, 30, 12, Wolf), busy = Spawn(world, 41, 12, Wolf), deer = Spawn(world, 8, 24, Deer);
        world.MoveForTest(owner, 35, 12);
        world.MoveForTest(other, 35, 12);
        var before = world.NearestThreatForTest(owner);
        Check(before == (idle, 5, true), $"both wolves idle: the nearer is the one seen, and it is overlooked ({before}; idle {idle}, busy {busy})");
        world.StartFightForTest(busy, owner);
        var mine = world.NearestThreatForTest(owner);
        Check(mine == (busy, 6, false), $"the wolf fighting this person comes first and is not overlooked ({mine})");
        var theirs = world.NearestThreatForTest(other);
        Check(theirs == (busy, 6, true), $"to a neighbour on the same cell it is busy with someone else: overlooked, as in FIX-R4 ({theirs})");
        world.StartFightForTest(idle, deer);
        var still = world.NearestThreatForTest(owner);
        Check(still == (busy, 6, false), $"a nearer wolf busy with a deer does not hide the one fighting this person ({still})");
    }

    private static void WolfAlone()
    {
        var (world, owner, _) = Village(Realistic, (30, 12));
        long wolf = Spawn(world, 30, 12, Wolf);
        world.MoveForTest(owner, 35, 12);
        var seen = Reactions(world, [owner], 12)[owner];
        Check(seen.Count == 0, $"left alone ([{string.Join(",", seen)}])");
        Check(world.ReadEntityMind(W, new EntityId(owner))!.Memories.Any(m => m.Kind == MemoryKind.SawThreat && m.Subject == wolf), "and remembered");
    }

    private static void BodyOff()
    {
        var (world, owner, _, wolf, _) = WolfAndDragon(BodyConfig.Default);
        world.MoveForTest(owner, 35, 12);
        var t = world.NearestThreatForTest(owner);
        Check(t == (wolf, 5, false), $"Body off: the nearest, the wolf, is the threat ({t})");
    }

    private static void LiveEqualsLoaded()
    {
        var (world, owner, other, _, _) = WolfAndDragon(Realistic);
        world.MoveForTest(owner, 35, 12);
        world.MoveForTest(other, 35, 12);
        SimulationWorld? twin = null;
        for (int t = 1; t <= 60; t++)
        {
            world.Step();
            twin?.Step();
            if (twin is not null && t % 5 == 0) Check(twin.StateHash() == world.StateHash(), $"tick {world.LastCompletedTick}: live and loaded diverge");
            if (t > 12) continue;
            using var ms = new MemoryStream();
            world.Save(ms);
            var loaded = SimulationWorld.Load(new MemoryStream(ms.ToArray()));
            Check(loaded.StateHash() == world.StateHash(), $"tick {world.LastCompletedTick}: hash after load");
            if (t == 3) twin = loaded;
        }
    }
}
