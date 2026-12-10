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
        ("K19 FIX-R4 unchanged: an idle wolf four tiles off is close, ranks first and is fled", WolfClose),
        ("K19 a sleeper that notices past flee range ranks only what it can notice", SleeperReach),
        ("K19 with AwareDistance within flee range (the default) a sleeper's scan is everyone's: it ends within the tick on the awake's pick", DefaultSleeperScan),
        ("K19 a sleeper's reach is counted in steps and includes its edge, and nothing past it hides what is within", SleeperReachEdge),
        ("K19 someone walking home to bed or resting awake is not asleep: the reach is a sleeper's only", WalkerToBedIsAwake),
        ("K19 a strong creature busy with a neighbour is still not overlooked (FIX-R4's rule comes first)", StrongBusyIsFled),
        ("K19 a wolf whose target is dead is busy with nobody", DeadTargetIsNotBusy),
        ("K19 a shared pick that matters less by the time a neighbour takes it is scanned again", RankFellThisTick),
        ("K19 a neighbour's shared pick that counts as much as when it was taken is used at once, whatever its rank", SharedPickOfAnyRankIsTaken),
        ("K19 a scan over several ticks whose pick matters less by its end runs again, at night and by day", RankFellMidScan),
        ("K19 a scan over several ticks whose pick matters more by its end is kept, not run again", RankRoseMidScan),
        ("K19 a scan over several ticks ranks its pick again at the distance it was seen at, and is not run again for a step", SeenDistanceIsKept),
        ("K19 a sleeper's reach is asked at the distance its pick was seen at: a pick seen within it is kept", SleeperReachAtSeenDistance),
        ("K19 a pick whose rank keeps changing does not keep a scan from ending: it runs again once", RankSwingStillDecides),
        ("K19 a scan started again because its pick died may still run again once for a pick that counts for less", DeadPickIsNotTheRunAgain),
        ("K19 a scan started again because its pick died keeps the mark that it has run again", DeadPickKeepsTheMark),
        ("K19 the mark that a scan has run again goes with that scan: the next look runs again once too", EachLookRunsAgainOnce),
        ("K19 a neighbour's shared pick that counts for less is not taken, and a scan of one's own goes on where it was", StaleSharedPickLeavesOwnScan),
        ("K19 going to bed starts again a threat scan begun awake, where a sleeper's reach is its own", BedDownRestartsScan),
        ("K19 being woken into a fight starts again a sleeper's threat scan, where a sleeper's reach is its own", WakeIntoFightRestartsScan),
        ("K19 picks pending beside a paused threat scan (a hand-made save) go with the scan when the reach changes", PendingPicksGoWithTheScan),
        ("K19 a think paused in a later scan is not started again when lying down changes the reach", LaterScanIsKeptOnLyingDown),
        ("K19 a sleeper's threat scan paused in a save from before K19, holding a creature beyond its reach, runs again", SleeperScanFromOldSave),
        ("K19 a threat scan paused in a save from before K19 ends as from K19's own, at night and by day; a best outside the format does not load", PreK19PausedScan),
        ("K19 Body off: the nearest is the threat, as before", BodyOff),
        ("K19 live equals saved and loaded across the scan, saved while threat scans are paused", LiveEqualsLoaded),
    ];

    private static void Check(bool ok, string message)
    {
        if (!ok) throw new Exception(message);
    }

    // 48x28 open grass, a town at (12,12) with two townsmen of bravery 500 (K2 courting stays out). Each pen is a one-tile
    // pen: whoever stands in it cannot leave. Mild weather, no needs.
    private static (SimulationWorld World, long Owner, long Other) Village(BodyConfig body, params (int X, int Y)[] pens) =>
        Village(body, MindConfig.Default with { FatiguePerTick = 0 }, pens);

    private static (SimulationWorld World, long Owner, long Other) Village(BodyConfig body, MindConfig mind, params (int X, int Y)[] pens)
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
            Mind = mind,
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

    private static long Spawn(SimulationWorld w, int x, int y, int species, Sex sex = Sex.Unspecified)
    {
        var before = w.LivePositionsForTest().Select(p => p.Id).ToHashSet();
        w.SubmitCommand(new SpawnEntityCommand(W, God, CommandModes.God, x, y, species, sex));
        w.Step();
        return w.LivePositionsForTest().Select(p => p.Id).Single(i => !before.Contains(i));
    }

    // An idle wolf penned at (30,12) and an unhurt dragon penned at (43,12), 13 tiles apart (out of each other's sight). From
    // (35,12) the wolf is 5 tiles off and the dragon 8 (Chebyshev 8, in sight).
    private static (SimulationWorld World, long Owner, long Other, long Wolf, long Dragon) WolfAndDragon(BodyConfig body, MindConfig? mind = null)
    {
        var (world, owner, other) = Village(body, mind ?? MindConfig.Default with { FatiguePerTick = 0 }, (30, 12), (43, 12));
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

    /// <summary>Steps up to <paramref name="ticks"/> times, until the person starts a flight or a fight, and returns everything
    /// it started meanwhile, in order.</summary>
    private static List<(ActionKind Kind, long Target)> StartsUntilReaction(SimulationWorld w, long id, int ticks)
    {
        var all = new List<(ActionKind Kind, long Target)>();
        for (int t = 0; t < ticks && !all.Any(s => s.Kind is ActionKind.Flee or ActionKind.Defend); t++) all.AddRange(StepStarts(w, [id])[id]);
        return all;
    }

    /// <summary>As StartsUntilReaction, and whether the person's paused threat scan was seen to have run again on the way.</summary>
    private static (List<(ActionKind Kind, long Target)> Starts, bool RanAgain) StartsAndRunAgain(SimulationWorld w, long id, int ticks)
    {
        var all = new List<(ActionKind Kind, long Target)>();
        bool ranAgain = false;
        for (int t = 0; t < ticks && !all.Any(s => s.Kind is ActionKind.Flee or ActionKind.Defend); t++)
        {
            all.AddRange(StepStarts(w, [id])[id]);
            ranAgain |= w.ThreatScanRanAgainForTest(id);
        }
        return (all, ranAgain);
    }

    private static bool IsReactionTo((ActionKind Kind, long Target) start, long target) =>
        start.Kind is ActionKind.Flee or ActionKind.Defend && start.Target == target;

    /// <summary>The threat scan's pick now, or (-1, -1, false) if the scan did not end within the tick.</summary>
    private static (long Id, int Distance, bool Overlooked) PickNow(SimulationWorld w, long id, bool keepCache = false)
    {
        try { return w.NearestThreatForTest(id, keepCache); }
        catch (InvalidOperationException) { return (-1, -1, false); }
    }

    /// <summary>Steps once and returns, per person, the actions they started on that tick, with their targets.</summary>
    private static Dictionary<long, List<(ActionKind Kind, long Target)>> StepStarts(SimulationWorld w, long[] ids)
    {
        var started = ids.ToDictionary(i => i, _ => new List<(ActionKind Kind, long Target)>());
        long cursor = w.ReadEvents(0, 1).LatestSequence;
        w.Step();
        while (true)
        {
            var page = w.ReadEvents(cursor, 256);
            Check(page.Status == PageStatus.Ok, "event page");
            if (page.Records.Length == 0) break;
            foreach (var ev in page.Records)
                if (ev.Kind == EventKinds.ActionStarted && started.TryGetValue(ev.Actor, out var list)) list.Add(((ActionKind)ev.Reason, ev.Target));
            cursor = page.Records[^1].EventSequence;
        }
        return started;
    }

    private static byte[] SaveBytes(SimulationWorld w)
    {
        using var ms = new MemoryStream();
        w.Save(ms);
        return ms.ToArray();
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
        var shared = world.NearestThreatForTest(other, keepCache: true);
        Check(shared == (busy, 6, true), $"the neighbour takes it from the shared scan: overlooked ({shared})");
        var theirs = world.NearestThreatForTest(other);
        Check(theirs == (busy, 6, true), $"to a neighbour on the same cell it is busy with someone else: overlooked, as in FIX-R4 ({theirs})");
        world.StartFightForTest(idle, deer);
        var still = world.NearestThreatForTest(owner);
        Check(still == (busy, 6, false), $"a nearer wolf busy with a deer does not hide the one fighting this person ({still})");

        // Real ticks. The wolf now fights the second of the two to think on the cell (the higher id), so that one acts on the
        // pick the first made and shared. Only flights from this wolf count: the neighbour, walking home past the idle wolf it
        // did not note, may flee that one later.
        world.StartFightForTest(busy, other);
        var seen = Reactions(world, [owner, other], 12);
        Check(seen[other].Contains(busy), $"the one it fights flees it, from the shared pick ([{string.Join(",", seen[other])}])");
        Check(!seen[owner].Contains(busy), $"the neighbour does not ([{string.Join(",", seen[owner])}])");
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

    // The edge of FIX-R4's "close": four tiles is close, so the idle wolf ranks 0 and is fled, not overlooked.
    private static void WolfClose()
    {
        var (world, owner, _) = Village(Realistic, (30, 12));
        long wolf = Spawn(world, 30, 12, Wolf);
        world.MoveForTest(owner, 34, 12);
        var t = world.NearestThreatForTest(owner);
        Check(t == (wolf, 4, false), $"four tiles off: close, not overlooked ({t}; wolf {wolf})");
        var seen = Reactions(world, [owner], 12)[owner];
        Check(seen.Contains(wolf), $"fled or fought ([{string.Join(",", seen)}])");
    }

    // AwareDistance 6, past flee range (4). Asleep 5 tiles from a wolf fighting it and 8 from an unhurt dragon: the shared
    // ranked pick is the dragon, which a sleeper cannot notice, so the sleeper ranks only what it can notice and finds the
    // wolf; the awake neighbour on the same cell still sees the dragon first.
    private static void SleeperReach()
    {
        var (world, owner, other, wolf, dragon) = WolfAndDragon(Realistic with { AwareDistance = 6 });
        world.MoveForTest(owner, 35, 12);
        world.MoveForTest(other, 35, 12);
        world.StartFightForTest(wolf, owner);
        world.SetMindForTest(owner, ActionKind.Sleep, resting: true);
        Check(world.IsAsleepForTest(owner), "asleep");
        var awake = world.NearestThreatForTest(other);
        Check(awake == (dragon, 8, false), $"awake: the dragon first ({awake}; wolf {wolf}, dragon {dragon})");
        var asleep = world.NearestThreatForTest(owner, keepCache: true);
        Check(asleep == (wolf, 5, false), $"asleep: the wolf fighting it, within reach, not the neighbour's shared pick ({asleep})");
        asleep = world.NearestThreatForTest(owner);
        awake = world.NearestThreatForTest(other, keepCache: true);
        Check(awake == (dragon, 8, false), $"the sleeper's own pick is not shared with the awake ({awake})");
        bool fled = false;
        for (int t = 0; t < 60 && !fled; t++)
        {
            if (world.ActionOf(wolf) != ActionKind.Defend) world.StartFightForTest(wolf, owner);
            fled = Reactions(world, [owner], 1)[owner].Contains(wolf);
        }
        Check(fled, $"the sleeper reacts to the wolf ({world.ActionOf(owner)})");
    }

    // The default AwareDistance (2) is within flee range, and so is 4, flee range itself. A sleeper's reach is then
    // everyone's: its scan ends within the tick on what the awake neighbour's ends on, the unhurt dragon 8 tiles off (which
    // Think then lets the sleeper sleep through), alone and beside the neighbour's shared pick. A sleeper's own reach here
    // would refuse that pick at every think.
    private static void DefaultSleeperScan()
    {
        foreach (int aware in new[] { 2, 4 })
        {
            var (world, owner, other, wolf, dragon) = WolfAndDragon(Realistic with { AwareDistance = aware });
            world.MoveForTest(owner, 35, 12);
            world.MoveForTest(other, 35, 12);
            world.SetMindForTest(owner, ActionKind.Sleep, resting: true);
            Check(world.IsAsleepForTest(owner), "asleep");
            var asleep = PickNow(world, owner);
            Check(asleep == (dragon, 8, false), $"AwareDistance {aware}, asleep: the scan ends on the dragon, as for the awake ({asleep}; wolf {wolf}, dragon {dragon})");
            var awake = PickNow(world, other);
            Check(awake == (dragon, 8, false), $"AwareDistance {aware}, awake: the dragon ({awake})");
            asleep = PickNow(world, owner, keepCache: true);
            Check(asleep == (dragon, 8, false), $"AwareDistance {aware}, asleep, after the awake neighbour's scan: the dragon again ({asleep})");
        }
    }

    // AwareDistance 6: a wolf fighting a sleeper from exactly 6 tiles is within its reach (an unhurt dragon 8 off is not). An
    // unhurt dragon one tile past the reach, or 5 tiles across but 9 steps away, is beyond it, so it does not hide the wolf.
    private static void SleeperReachEdge()
    {
        foreach (var (dx, dy, where) in new[] { (42, 12, "one tile past the reach (7)"), (40, 16, "5 tiles across but 9 steps away") })
        {
            var (w, o, _) = Village(Realistic with { AwareDistance = 6 }, (30, 12), (dx, dy));
            long wf = Spawn(w, 30, 12, Wolf), dr = Spawn(w, dx, dy, Dragon);
            w.MoveForTest(o, 35, 12);
            w.StartFightForTest(wf, o);
            w.SetMindForTest(o, ActionKind.Sleep, resting: true);
            Check(w.IsAsleepForTest(o), "asleep");
            var pick = w.NearestThreatForTest(o);
            Check(pick == (wf, 5, false), $"an unhurt dragon {where} is beyond a sleeper's reach: the pick is the wolf fighting it at 5 ({pick}; wolf {wf}, dragon {dr})");
            bool reacted = false;
            for (int t = 0; t < 30 && !reacted; t++)
            {
                if (w.ActionOf(wf) != ActionKind.Defend) w.StartFightForTest(wf, o);
                reacted = Reactions(w, [o], 1)[o].Contains(wf);
            }
            Check(reacted, $"and the sleeper reacts to the wolf, the dragon {where} ({w.ActionOf(o)})");
        }

        var (world, owner, _) = Village(Realistic with { AwareDistance = 6 }, (29, 12), (43, 12));
        long wolf = Spawn(world, 29, 12, Wolf), dragon = Spawn(world, 43, 12, Dragon);
        world.MoveForTest(owner, 35, 12);
        world.StartFightForTest(wolf, owner);
        world.SetMindForTest(owner, ActionKind.Sleep, resting: true);
        Check(world.IsAsleepForTest(owner), "asleep");
        var asleep = world.NearestThreatForTest(owner);
        Check(asleep == (wolf, 6, false), $"asleep: the wolf fighting it at exactly 6 ({asleep}; wolf {wolf}, dragon {dragon})");
        bool fled = false;
        for (int t = 0; t < 60 && !fled; t++)
        {
            if (world.ActionOf(wolf) != ActionKind.Defend) world.StartFightForTest(wolf, owner);
            fled = Reactions(world, [owner], 1)[owner].Contains(wolf);
        }
        Check(fled, $"and reacts to it ({world.ActionOf(owner)})");
    }

    // AwareDistance 6: someone walking home to bed is still awake, so the reach is not theirs: the unhurt dragon 8 tiles off
    // is seen first, not the idle wolf 5 off.
    private static void WalkerToBedIsAwake()
    {
        var (world, owner, _, wolf, dragon) = WolfAndDragon(Realistic with { AwareDistance = 6 });
        world.MoveForTest(owner, 35, 12);
        world.SetMindForTest(owner, ActionKind.Sleep, resting: false);
        Check(!world.IsAsleepForTest(owner), "walking to bed, awake");
        var pick = world.NearestThreatForTest(owner);
        Check(pick == (dragon, 8, false), $"the dragon first ({pick}; wolf {wolf}, dragon {dragon})");
        var seen = Reactions(world, [owner], 12)[owner];
        Check(seen.Contains(dragon), $"and flees it ([{string.Join(",", seen)}])");

        var (rw, resting, _, rwolf, rdragon) = WolfAndDragon(Realistic with { AwareDistance = 6 });
        rw.MoveForTest(resting, 35, 12);
        rw.SetMindForTest(resting, ActionKind.Rest, resting: true);
        Check(!rw.IsAsleepForTest(resting), "resting, awake");
        var restPick = rw.NearestThreatForTest(resting);
        Check(restPick == (rdragon, 8, false), $"resting awake: the dragon first ({restPick}; wolf {rwolf}, dragon {rdragon})");
    }

    // FIX-R4's rule that a strong creature is never overlooked comes before K19's "busy with someone else": an unhurt dragon
    // fighting the neighbour is still fled by a bystander 8 tiles off.
    private static void StrongBusyIsFled()
    {
        var (world, owner, other) = Village(Realistic, (43, 12));
        long dragon = Spawn(world, 43, 12, Dragon);
        world.MoveForTest(owner, 35, 12);
        world.StartFightForTest(dragon, other);
        var pick = world.NearestThreatForTest(owner);
        Check(pick == (dragon, 8, false), $"the strong dragon is not overlooked ({pick})");
        bool fled = false;
        for (int t = 0; t < 12 && !fled; t++)
        {
            if (world.ActionOf(dragon) != ActionKind.Defend) world.StartFightForTest(dragon, other);
            fled = Reactions(world, [owner], 1)[owner].Contains(dragon);
        }
        Check(fled, $"the bystander flees it ({world.ActionOf(owner)})");
    }

    // A wolf 5 tiles off fights the neighbour (rank 1: it matters to that one) and a farther one fights this person. Once the
    // neighbour is dead, the nearer wolf is busy with nobody and no longer hides the one that matters.
    private static void DeadTargetIsNotBusy()
    {
        var (world, owner, other) = Village(Realistic, (30, 12), (41, 12));
        long near = Spawn(world, 30, 12, Wolf), far = Spawn(world, 41, 12, Wolf);
        world.MoveForTest(owner, 35, 12);
        world.StartFightForTest(near, other);
        world.StartFightForTest(far, owner);
        var alive = world.NearestThreatForTest(owner);
        Check(alive == (near, 5, true), $"the nearer wolf, busy with the living neighbour, is picked and overlooked, as K19 documents ({alive})");
        world.KillForTest(other);
        var dead = world.NearestThreatForTest(owner);
        Check(dead == (far, 6, false), $"once that one is dead, the wolf fighting this person is picked ({dead}; near {near}, far {far})");
    }

    // Two dragons below strength, penned 6 tiles (D1, at (41,12)) and 7 tiles (D2, at (35,19)) from (35,12). D1 fights A and
    // D2 fights B, both on that cell, and B is a townsman who came later, so the ids run A < D1 < B: on a tick all three
    // think, D1 thinks between A and B.
    private static (SimulationWorld World, long A, long D1, long B, long D2) TwoDragons(MindConfig mind)
    {
        var (world, a, _) = Village(Realistic, mind, (41, 12), (35, 19));
        long d1 = Spawn(world, 41, 12, Dragon), b = Spawn(world, 12, 13, Human, Sex.Male), d2 = Spawn(world, 35, 19, Dragon);
        Check(a < d1 && d1 < b, "ids A < D1 < B");
        world.SetBraveryForTest(b, 500);
        world.SetHealthForTest(d1, 200_000);
        world.SetHealthForTest(d2, 200_000);
        return (world, a, d1, b, d2);
    }

    private static void RankFellThisTick()
    {
        // Hooks: A's scan picks D1, which fights A, and shares it; D1 then stops fighting without any perception change, as a
        // switch in its own Think does. B on the same cell must not take the pick as it was: it is scanned again and finds D2.
        var (world, a, d1, b, d2) = TwoDragons(MindConfig.Default with { FatiguePerTick = 0 });
        world.MoveForTest(a, 35, 12);
        world.MoveForTest(b, 35, 12);
        world.StartFightForTest(d1, a);
        world.StartFightForTest(d2, b);
        var mine = world.NearestThreatForTest(a);
        Check(mine == (d1, 6, false), $"A: the nearer dragon, fighting A ({mine})");
        world.SetMindForTest(d1, ActionKind.Rest, resting: false);
        var theirs = world.NearestThreatForTest(b, keepCache: true);
        Check(theirs == (d2, 7, false), $"B on the same cell and tick: the dragon fighting B, not A's pick as it was ({theirs}; D1 {d1}, D2 {d2})");

        // Real ticks: committed for one tick only, D1 leaves its fight in its own Think, between A's and B's.
        (world, a, d1, b, d2) = TwoDragons(MindConfig.Default with { FatiguePerTick = 0, CommitmentTicks = 1 });
        foreach (var (id, x, y) in new[] { (a, 35, 12), (b, 35, 12), (d1, 41, 12), (d2, 35, 19) }) world.MoveForTest(id, x, y); // all think next tick
        world.StartFightForTest(d1, a);
        world.StartFightForTest(d2, b);
        var started = StepStarts(world, [d1, b]);
        Check(started[d1].Count > 0 && started[d1].All(s => s.Kind != ActionKind.Defend), $"setup: D1 stops fighting in its Think ({string.Join(" ", started[d1])})");
        Check(started[b].Contains((ActionKind.Flee, d2)), $"B flees D2 on that tick ({string.Join(" ", started[b])}; D1 {d1}, D2 {d2})");
    }

    // By day, one candidate a slice: a run takes three ticks (an idle wolf 5 tiles off, A, B). A's scan ends on the wolf, far
    // and harmless (rank 2), and shares it. B, whose look starts on that tick after A's, takes the shared pick at once, as
    // the wolf counts as much as when A's scan took it: B scans nothing itself. (A shared pick is refused only when it
    // counts for less by now. Held against rank 0 alone, every far, harmless pick would be refused, and each neighbour
    // would scan for it again.)
    private static void SharedPickOfAnyRankIsTaken()
    {
        var (world, a, b) = Village(Realistic, MindConfig.Default with { FatiguePerTick = 0, QuerySliceBudget = 1 }, (30, 12));
        while (world.LastCompletedTick < 600) world.Step(); // by day, past the sleep window
        long wolf = Spawn(world, 30, 12, Wolf);
        world.MoveForTest(a, 35, 12); // idle from here, with a think due on the next tick
        world.MoveForTest(b, 35, 12);
        world.ThinkInForTest(b, 3);   // B's look starts on the tick A's scan ends
        bool Remembers(long id) => world.ReadEntityMind(W, new EntityId(id))!.Memories.Any(m => m.Kind == MemoryKind.SawThreat && m.Subject == wolf);
        world.Step();
        world.Step();
        Check(world.ThreatScanForTest(a) == (true, wolf, 2 * (1L << 32) + 5) && world.PausedScanForTest(b) == ScanPhase.None && !Remembers(a) && !Remembers(b),
            $"setup: A's scan is paused on the wolf at rank 2, five tiles off, and B has not looked yet (A {world.ThreatScanForTest(a)}, B {world.PausedScanForTest(b)}; wolf {wolf})");
        world.Step();
        Check(!world.ThreatScanForTest(a).Paused && Remembers(a), $"setup: A's scan ends on the wolf, which A lets be and remembers ({world.ThreatScanForTest(a)})");
        Check(world.PausedScanForTest(b) != ScanPhase.NearestThreat && Remembers(b),
            $"B takes A's pick on that tick and scans nothing itself (B's paused scan: {world.PausedScanForTest(b)}; remembers the wolf: {Remembers(b)})");
    }

    // One candidate per scan slice, so the threat scan spans ticks. It holds P, an unhurt (strong) dragon 7 tiles off, at rank
    // 0; P is then wounded below strength while the scan goes on to Q, a weaker dragon 6 tiles off that fights this person
    // (rank 1, which loses to P's 0). P no longer ranks 0 when the scan ends, so the scan runs again and finds Q, where the
    // pick as it was would be overlooked and leave this person with no threat at all.
    // Run at night and by day: a person who overlooks the pick starts something else first (Sleep at night, Read by day).
    private static void RankFellMidScan()
    {
        RankFellMidScanAt(day: false);
        RankFellMidScanAt(day: true);
    }

    private static void RankFellMidScanAt(bool day)
    {
        string when = day ? "by day" : "at night";
        var (world, owner, _) = Village(Realistic, MindConfig.Default with { FatiguePerTick = 0, QuerySliceBudget = 1 }, (28, 12), (41, 12));
        if (day) while (world.LastCompletedTick < 700) world.Step(); // past the sleep window (ticks 1999 to 499 of 2400)
        long p = Spawn(world, 28, 12, Dragon), q = Spawn(world, 41, 12, Dragon);
        world.SetHealthForTest(q, 200_000);
        world.MoveForTest(owner, 35, 12);
        world.StartFightForTest(q, owner);
        bool wounded = false, ranAgain = false;
        int ticksAfter = 0;
        var after = new List<(ActionKind Kind, long Target)>();
        for (int t = 0; t < 40 && !after.Any(s => s.Kind is ActionKind.Flee or ActionKind.Defend); t++)
        {
            if (world.ActionOf(q) != ActionKind.Defend) world.StartFightForTest(q, owner);
            var started = StepStarts(world, [owner])[owner];
            if (wounded)
            {
                after.AddRange(started);
                ticksAfter++;
                ranAgain |= world.ThreatScanRanAgainForTest(owner);
            }
            if (!wounded && world.ThreatScanForTest(owner) is { Paused: true } scan && scan.BestId == p)
            {
                Check(scan.BestMetric == 7, $"{when}, setup: P held at rank 0 ({scan})");
                world.SetHealthForTest(p, 200_000);
                wounded = true;
            }
        }
        Check(wounded, $"{when}, setup: the paused scan held the strong dragon");
        Check(after.Count > 0 && IsReactionTo(after[0], q), $"{when}: the first thing started after the wound is the reaction to Q, the dragon fighting it ([{string.Join(", ", after)}]; P {p}, Q {q})");
        // The first start alone leans on what an idle person starts meanwhile (Sleep at night, Read by day), so the way there
        // is checked too: the scan was seen to have run again, and the reaction came soon.
        Check(ranAgain, $"{when}: the scan ran again after the wound");
        Check(ticksAfter <= 8, $"{when}: Q is reacted to within 8 ticks of the wound ({ticksAfter})");
    }

    // At night a threat scan, one candidate a slice, is paused while awake on an unhurt dragon 8 tiles off (rank 0); a wolf
    // 5 tiles off fights this person, who then lies down. With AwareDistance 6, past flee range, a sleeper cannot notice the
    // dragon: the scan starts again within the sleeper's reach and finds the wolf. That the scan is dropped is what shows
    // the rule: the reaction itself would come two ticks later without it, as a pick seen beyond the reach is refused at
    // the scan's end anyway (StillRanks). With AwareDistance 2 (the default) or 4 (flee range itself) a sleeper's reach is
    // everyone's, and the paused scan is kept, as on main.
    private static void BedDownRestartsScan()
    {
        foreach (int within in new[] { 2, 4 })
        {
            var (kept, keeper, keptDragon, _) = LiesDownMidScan(within);
            Check(kept.ThreatScanForTest(keeper) == (true, keptDragon, 8), $"AwareDistance {within}, within flee range: the paused scan is kept ({kept.ThreatScanForTest(keeper)})");
        }
        var (world, owner, dragon, wolf) = LiesDownMidScan(6);
        Check(!world.ThreatScanForTest(owner).Paused, $"AwareDistance 6: the scan begun awake is dropped ({world.ThreatScanForTest(owner)})");
        bool fled = false;
        for (int t = 0; t < 10 && !fled; t++)
        {
            if (world.ActionOf(wolf) != ActionKind.Defend) world.StartFightForTest(wolf, owner);
            fled = Reactions(world, [owner], 1)[owner].Contains(wolf);
        }
        Check(fled, $"the sleeper reacts to the wolf fighting it within 10 ticks ({world.ActionOf(owner)}; dragon {dragon})");
    }

    // AwareDistance 6, at night, one candidate a slice, a deer and a sheep in sight and nothing to fear. A think whose
    // threat scan has ended is paused in a later scan (in this world the look over the town's grounds that its guard
    // makes) when its owner lies down. Only a paused threat scan counted what a reach let it, so this one is kept as it
    // is, as on main: the think is not started again.
    private static void LaterScanIsKeptOnLyingDown()
    {
        var (world, owner, _) = Village(Realistic with { AwareDistance = 6 }, MindConfig.Default with { FatiguePerTick = 0, QuerySliceBudget = 1 }, (27, 12), (40, 12));
        while (world.LastCompletedTick < 2050) world.Step(); // night, in the sleep window
        Spawn(world, 27, 12, Deer);
        Spawn(world, 40, 12, Sheep);
        world.MoveForTest(owner, 35, 12);
        bool later = false;
        for (int t = 0; t < 40 && !later; t++)
        {
            world.Step();
            later = world.PausedScanForTest(owner) > ScanPhase.NearestThreat;
        }
        var phase = world.PausedScanForTest(owner);
        Check(later, $"setup: the think is paused in a scan after the threat scan ({phase})");
        world.SetMindForTest(owner, ActionKind.Sleep, resting: false); // walked home to bed
        world.SleepOrReplanForTest(owner);                              // and lies down
        Check(world.IsAsleepForTest(owner), "asleep");
        Check(world.PausedScanForTest(owner) == phase, $"the paused scan is kept ({world.PausedScanForTest(owner)}; was {phase})");
    }

    private static (SimulationWorld World, long Owner, long Dragon, long Wolf) AwakeMidScan(int awareDistance)
    {
        var (world, owner, _) = Village(Realistic with { AwareDistance = awareDistance }, MindConfig.Default with { FatiguePerTick = 0, QuerySliceBudget = 1 }, (27, 12), (40, 12));
        while (world.LastCompletedTick < 2050) world.Step(); // night, in the sleep window
        long dragon = Spawn(world, 27, 12, Dragon), wolf = Spawn(world, 40, 12, Wolf);
        world.MoveForTest(owner, 35, 12);
        world.StartFightForTest(wolf, owner);
        world.Step();
        var scan = world.ThreatScanForTest(owner);
        Check(scan == (true, dragon, 8), $"setup: the awake scan is paused on the dragon, rank 0 at 8 ({scan}; dragon {dragon}, wolf {wolf})");
        return (world, owner, dragon, wolf);
    }

    private static (SimulationWorld World, long Owner, long Dragon, long Wolf) LiesDownMidScan(int awareDistance)
    {
        var (world, owner, dragon, wolf) = AwakeMidScan(awareDistance);
        world.SetMindForTest(owner, ActionKind.Sleep, resting: false); // walked home to bed
        world.SleepOrReplanForTest(owner);                              // and lies down
        Check(world.IsAsleepForTest(owner), "asleep");
        return (world, owner, dragon, wolf);
    }

    // A sleeper (AwareDistance 6) with its own threat scan paused, one candidate a slice, is drawn into a fight: the one
    // waking that does not pass through idle. Awake, its reach is everyone's, so the scan that passed over what the sleeper
    // could not notice is dropped, and the next think starts a new one. With the default AwareDistance 2 the paused scan is
    // kept, as on main. Then what the woken one does: drawn into a fight with the dragon 8 tiles off, which it could not
    // notice asleep, while the wolf 5 off goes on fighting it, the first thing it starts is the reaction to the dragon (a
    // new scan with an awake reach meets it, strong, at rank 0; the sleeper's scan had passed it and would end on the wolf).
    private static void WakeIntoFightRestartsScan()
    {
        var (kept, keeper, _, keptWolf) = LiesDownMidScan(2);
        kept.Step();
        Check(kept.ThreatScanForTest(keeper).Paused && kept.IsAsleepForTest(keeper), $"default reach, setup: asleep, its scan paused ({kept.ThreatScanForTest(keeper)})");
        var before = kept.ThreatScanForTest(keeper);
        kept.StartFightForTest(keeper, keptWolf);
        Check(!kept.IsAsleepForTest(keeper) && kept.ThreatScanForTest(keeper) == before, $"default reach: woken into a fight, the paused scan is kept ({kept.ThreatScanForTest(keeper)}; was {before})");

        var (world, owner, dragon, wolf) = LiesDownMidScan(6);
        world.Step();
        Check(world.ThreatScanForTest(owner).Paused && world.IsAsleepForTest(owner), $"AwareDistance 6, setup: asleep, its own scan paused ({world.ThreatScanForTest(owner)})");
        world.StartFightForTest(owner, wolf);
        Check(!world.IsAsleepForTest(owner), "woken into a fight");
        Check(!world.ThreatScanForTest(owner).Paused, $"AwareDistance 6: the sleeper's scan is dropped ({world.ThreatScanForTest(owner)}; dragon {dragon})");

        var (w2, o2, d2, wf2) = LiesDownMidScan(6);
        w2.Step();
        Check(w2.ThreatScanForTest(o2).Paused && w2.IsAsleepForTest(o2), $"AwareDistance 6, setup: asleep, its own scan paused ({w2.ThreatScanForTest(o2)})");
        w2.StartFightForTest(o2, d2);
        Check(!w2.IsAsleepForTest(o2), "woken into a fight with the dragon");
        var starts = new List<(ActionKind Kind, long Target)>();
        for (int t = 0; t < 10 && !starts.Any(s => s.Kind is ActionKind.Flee or ActionKind.Defend); t++)
        {
            if (w2.ActionOf(wf2) != ActionKind.Defend) w2.StartFightForTest(wf2, o2);
            starts.AddRange(StepStarts(w2, [o2])[o2]);
        }
        Check(starts.Count > 0 && IsReactionTo(starts[0], d2), $"the first thing the woken one starts is the reaction to the dragon, within 10 ticks ([{string.Join(", ", starts)}]; dragon {d2}, wolf {wf2})");
    }

    // A hand-made save may hold picks pending beside a paused threat scan; no build writes one, as the threat scan is a
    // think's first. When lying down or being woken into a fight drops the scan (AwareDistance 6), the picks go with it, as
    // in StartIdle. Left behind, they would be written with the next paused scan in the live world but not in one saved and
    // loaded right then (they are saved only beside a paused scan), and the two would differ.
    private static void PendingPicksGoWithTheScan()
    {
        foreach (bool wake in new[] { false, true })
        {
            string how = wake ? "woken into a fight" : "lying down";
            var (made, owner, dragon, wolf) = wake ? LiesDownMidScan(6) : AwakeMidScan(6);
            if (wake) made.Step();
            Check(made.ThreatScanForTest(owner).Paused && made.IsAsleepForTest(owner) == wake, $"{how}, setup: a threat scan is paused ({made.ThreatScanForTest(owner)})");
            made.SetPendingPicksForTest(owner, wolf, 5, dragon);
            var world = SimulationWorld.Load(new MemoryStream(SaveBytes(made))); // the hand-made save loads
            if (wake) world.StartFightForTest(owner, wolf);
            else
            {
                world.SetMindForTest(owner, ActionKind.Sleep, resting: false);
                world.SleepOrReplanForTest(owner);
            }
            Check(world.IsAsleepForTest(owner) != wake && !world.ThreatScanForTest(owner).Paused, $"{how}: the scan is dropped ({world.ThreatScanForTest(owner)})");
            var twin = SimulationWorld.Load(new MemoryStream(SaveBytes(world)));
            for (int t = 1; t <= 6; t++)
            {
                foreach (var w in new[] { world, twin })
                {
                    if (w.ActionOf(wolf) != ActionKind.Defend) w.StartFightForTest(wolf, owner);
                    w.Step();
                }
                Check(twin.StateHash() == world.StateHash(), $"{how}: the world saved and loaded right after goes on as the live one (tick +{t})");
            }
        }
    }

    // Main's sleepers counted everything in sight and dropped a pick beyond AwareDistance only at the end, so a save from
    // before K19 can hold, for a sleeper, a best the sleeper cannot notice: here the unhurt dragon 8 tiles off (AwareDistance
    // 6), which the wolf fighting the sleeper 5 tiles off cannot beat. It was not seen within the sleeper's reach, so the scan
    // runs again and finds the wolf, where the pick as it was would be dropped and leave the sleeper with no threat at all.
    private static void SleeperScanFromOldSave()
    {
        var (world, owner, dragon, wolf) = LiesDownMidScan(6);
        world.Step();
        Check(world.ThreatScanForTest(owner).Paused && world.IsAsleepForTest(owner), $"setup: asleep, its own scan paused ({world.ThreatScanForTest(owner)})");
        world.SetThreatScanBestMetricForTest(owner, 8, dragon); // as main's save holds it
        var loaded = SimulationWorld.Load(new MemoryStream(SaveBytes(world)));
        Check(loaded.ThreatScanForTest(owner) == (true, dragon, 8), $"setup: loaded holding the dragon at 8 ({loaded.ThreatScanForTest(owner)})");
        var starts = new List<(ActionKind Kind, long Target)>();
        for (int t = 0; t < 10 && !starts.Any(s => IsReactionTo(s, wolf)); t++)
        {
            if (loaded.ActionOf(wolf) != ActionKind.Defend) loaded.StartFightForTest(wolf, owner);
            loaded.SetMindForTest(dragon, ActionKind.Idle, resting: false); // the dragon stays awake: the reach asked is the sleeper's, not the pick's
            starts.AddRange(StepStarts(loaded, [owner])[owner]);
        }
        Check(starts.Count > 0 && IsReactionTo(starts[0], wolf), $"the first thing the sleeper starts is the reaction to the wolf fighting it, within 10 ticks ([{string.Join(", ", starts)}]; dragon {dragon}, wolf {wolf})");
    }

    // AwareDistance 6, one candidate a slice: a sleeper's scan holds a wolf that fights it, seen exactly 6 steps off, when
    // the wolf comes to be 7 steps off (another pen). The reach, like the rank, is asked at the distance the scan saw, the
    // one it compared: the scan is not run again, and the sleeper reacts to the wolf.
    private static void SleeperReachAtSeenDistance()
    {
        var (world, owner, _) = Village(Realistic with { AwareDistance = 6 }, MindConfig.Default with { FatiguePerTick = 0, QuerySliceBudget = 1 }, (29, 12), (35, 19));
        while (world.LastCompletedTick < 2050) world.Step(); // night, in the sleep window
        long wolf = Spawn(world, 29, 12, Wolf);
        world.MoveForTest(owner, 35, 12);
        world.SetMindForTest(owner, ActionKind.Sleep, resting: true);
        world.StartFightForTest(wolf, owner);
        world.Step();
        var scan = world.ThreatScanForTest(owner);
        Check(world.IsAsleepForTest(owner) && scan == (true, wolf, (1L << 32) + 6), $"setup: asleep, its scan holds the wolf at rank 1, six steps off ({scan}; wolf {wolf})");
        world.MoveForTest(wolf, 35, 19);
        var starts = new List<(ActionKind Kind, long Target)>();
        for (int t = 0; t < 12 && !starts.Any(s => s.Kind is ActionKind.Flee or ActionKind.Defend); t++)
        {
            if (world.ActionOf(wolf) != ActionKind.Defend) world.StartFightForTest(wolf, owner);
            starts.AddRange(StepStarts(world, [owner])[owner]);
            Check(!world.ThreatScanRanAgainForTest(owner), $"the scan is not run again ({world.ThreatScanForTest(owner)})");
        }
        Check(starts.Count > 0 && IsReactionTo(starts[0], wolf), $"the sleeper reacts to the wolf it saw within its reach, now seven steps off ([{string.Join(", ", starts)}]; wolf {wolf})");
    }

    // One candidate per scan slice. The scan is paused holding an idle wolf 4 tiles off (close: rank 0) when the wolf comes to
    // be 5 steps off (another pen). A pick is ranked again at the distance it was seen at, the one the scan compared, so the
    // scan is not run again and ends on the wolf, as on main. (Ranked at the distance now, it would run again: with scans
    // over several ticks in a crowd, worlds would then differ from main's.)
    private static void SeenDistanceIsKept()
    {
        var (world, owner, _) = Village(Realistic, MindConfig.Default with { FatiguePerTick = 0, QuerySliceBudget = 1 }, (31, 12), (35, 17));
        long wolf = Spawn(world, 31, 12, Wolf);
        for (int t = 0; t < 60 && world.ThreatScanForTest(owner).Paused; t++) world.Step();
        world.MoveForTest(owner, 35, 12);
        bool held = false;
        for (int t = 0; t < 40 && !held; t++)
        {
            world.Step();
            held = world.ThreatScanForTest(owner) is { Paused: true } s && s.BestId == wolf;
        }
        Check(held && world.ThreatScanForTest(owner).BestMetric == 4, $"setup: the paused scan holds the wolf at rank 0, four tiles off ({world.ThreatScanForTest(owner)}; wolf {wolf})");
        world.MoveForTest(wolf, 35, 17);
        var starts = new List<(ActionKind Kind, long Target)>();
        for (int t = 0; t < 12 && !starts.Any(s => s.Kind is ActionKind.Flee or ActionKind.Defend); t++)
        {
            starts.AddRange(StepStarts(world, [owner])[owner]);
            var scan = world.ThreatScanForTest(owner);
            Check(!(scan.Paused && scan.BestId == 0), $"the scan is not started again ({scan})");
        }
        Check(starts.Count > 0 && IsReactionTo(starts[0], wolf), $"it ends on the wolf as it was seen ([{string.Join(", ", starts)}]; wolf {wolf})");
    }

    // By day, one candidate per scan slice: the scan takes four ticks (the dragon D 7 tiles off, this person, an idle wolf, a
    // deer). D fights this person and its health is forced strong and weak on alternate ticks. In one of the two phases D
    // is taken at rank 0 and ranks 1 when the scan ends, every time: the scan runs again once, the second pick is used as it
    // is, and D is fled. Run again without limit, the scan would never end and this person would never decide. (In the
    // other phase D is taken at rank 1 and the scan ends without running again.) That the scan has run again is kept in the
    // paused scan, so it is saved: a world saved at that moment and loaded goes on as the live one, tick for tick.
    private static void RankSwingStillDecides()
    {
        int restarts = 0;
        foreach (int phase in new[] { 0, 1 })
        {
            var (world, owner, other) = Village(Realistic, MindConfig.Default with { FatiguePerTick = 0, QuerySliceBudget = 1 }, (28, 12), (41, 12), (41, 17));
            world.KillForTest(other);
            while (world.LastCompletedTick < 600) world.Step(); // by day, past the sleep window
            long d = Spawn(world, 28, 12, Dragon);
            Spawn(world, 41, 12, Wolf);
            Spawn(world, 41, 17, Deer);
            world.MoveForTest(owner, 35, 12);
            var starts = new List<(ActionKind Kind, long Target)>();
            SimulationWorld? twin = null;
            bool heldD = false;
            int seen = 0;
            for (int t = 0; t < 16 && !starts.Any(s => s.Kind is ActionKind.Flee or ActionKind.Defend); t++)
            {
                foreach (var w in twin is null ? new[] { world } : [world, twin])
                {
                    if (w.ActionOf(d) != ActionKind.Defend) w.StartFightForTest(d, owner);
                    w.SetHealthForTest(d, (t + phase) % 2 == 0 ? 1_000_000 : 200_000);
                }
                starts.AddRange(StepStarts(world, [owner])[owner]);
                if (twin is not null)
                {
                    twin.Step();
                    Check(twin.StateHash() == world.StateHash(), $"phase {phase}: the world saved and loaded just after the scan ran again goes on as the live one (tick {world.LastCompletedTick})");
                }
                var scan = world.ThreatScanForTest(owner);
                if (heldD && scan == (true, 0, long.MaxValue))
                {
                    seen++;
                    Check(world.ThreatScanRanAgainForTest(owner), $"phase {phase}: the scan that started again is marked as having run again");
                    Check(Loads(world), $"phase {phase}: a world saved just after the scan ran again loads");
                    twin ??= SimulationWorld.Load(new MemoryStream(SaveBytes(world)));
                }
                heldD = scan.Paused && scan.BestId == d;
            }
            Check(seen <= 1, $"phase {phase}: the scan runs again at most once ({seen})");
            Check(starts.Count > 0 && IsReactionTo(starts[0], d), $"phase {phase}: the first thing started is the reaction to the dragon, within 16 ticks ([{string.Join(", ", starts)}]; D {d}; run again {seen})");
            restarts += seen;
        }
        Check(restarts >= 1, "setup: in one phase the pick's rank had fallen when the scan ended, and it ran again");
    }

    // By day, one candidate a slice. The scan's first pick, a wolf X 3 tiles off, dies while the scan goes on, so the scan
    // starts again, as on main. That is not the one run-again: the new scan holds P, a strong dragon 7 tiles off, which is
    // then wounded, and it runs again once more and finds Q, the weak dragon 6 tiles off that fights this person.
    private static void DeadPickIsNotTheRunAgain()
    {
        var (world, owner, _) = Village(Realistic, MindConfig.Default with { FatiguePerTick = 0, QuerySliceBudget = 1 }, (28, 12), (41, 12), (35, 9));
        while (world.LastCompletedTick < 700) world.Step(); // by day, past the sleep window
        long p = Spawn(world, 28, 12, Dragon), q = Spawn(world, 41, 12, Dragon), x = Spawn(world, 35, 9, Wolf);
        world.SetHealthForTest(q, 200_000);
        world.MoveForTest(owner, 35, 12);
        world.StartFightForTest(q, owner);
        bool killed = false, wounded = false;
        var after = new List<(ActionKind Kind, long Target)>();
        for (int t = 0; t < 40 && !after.Any(s => s.Kind is ActionKind.Flee or ActionKind.Defend); t++)
        {
            if (world.ActionOf(q) != ActionKind.Defend) world.StartFightForTest(q, owner);
            var started = StepStarts(world, [owner])[owner];
            if (wounded) after.AddRange(started);
            var scan = world.ThreatScanForTest(owner);
            if (!killed && scan.Paused && scan.BestId == x)
            {
                world.KillForTest(x);
                killed = true;
            }
            else if (killed && !wounded && scan.Paused && scan.BestId == p)
            {
                Check(!world.ThreatScanRanAgainForTest(owner), "the scan started again for the dead pick is not marked as having run again");
                world.SetHealthForTest(p, 200_000);
                wounded = true;
            }
        }
        Check(killed && wounded, $"setup: the first pick died mid-scan, and the new scan held the strong dragon when it was wounded (killed {killed}, wounded {wounded})");
        Check(after.Count > 0 && IsReactionTo(after[0], q), $"the first thing started after the wound is the reaction to Q, the dragon fighting it ([{string.Join(", ", after)}]; P {p}, Q {q}, X {x})");
    }

    // Two townsfolk, A and B, stand on one cell, so they share a scan. One candidate a slice, so a run takes five ticks: the
    // dragon D 7 tiles off, A, B, an idle wolf, a deer. D fights A. B's look starts two ticks after A's, and D's health is set
    // tick by tick so that each of them takes D strong (rank 0) and ends its first run with D weak (rank 1): both scans run
    // again. A's second run ends with D weak too, so A uses that pick as it is and shares it. B, in the middle of its own
    // second run, does not take it, as D counts for less than the pick says. B's scan goes on where it was, mark and all, and
    // ends two ticks later with D strong: B flees D then. (Taking A's pick, B would let D be: weak, and not after B.
    // Starting over, B's scan would lose its mark and end two ticks later still.)
    private static void StaleSharedPickLeavesOwnScan()
    {
        var (world, a, b) = Village(Realistic, MindConfig.Default with { FatiguePerTick = 0, QuerySliceBudget = 1 }, (28, 12), (41, 12), (41, 17));
        while (world.LastCompletedTick < 600) world.Step(); // by day, past the sleep window
        long d = Spawn(world, 28, 12, Dragon);
        Spawn(world, 41, 12, Wolf);
        Spawn(world, 41, 17, Deer);
        world.MoveForTest(a, 35, 12); // idle from here, with a think due on the next tick
        world.MoveForTest(b, 35, 12);
        world.ThinkInForTest(b, 3);   // B's look starts two ticks after A's
        // Strong on the ticks a run takes D (A: 0 and 5; B: 2 and 7) and when B's second run ends (11); weak when the other runs end (4, 6, 9).
        var strong = new HashSet<int> { 0, 2, 5, 7, 11 };
        var startsA = new List<(ActionKind Kind, long Target)>();
        var startsB = new List<(int Tick, ActionKind Kind, long Target)>();
        for (int t = 0; t <= 11; t++)
        {
            if (world.ActionOf(d) != ActionKind.Defend) world.StartFightForTest(d, a);
            world.SetHealthForTest(d, strong.Contains(t) ? 1_000_000 : 200_000);
            var started = StepStarts(world, [a, b]);
            if (t <= 9) startsA.AddRange(started[a]);
            startsB.AddRange(started[b].Select(s => (t, s.Kind, s.Target)));
            var (sa, sb) = (world.ThreatScanForTest(a), world.ThreatScanForTest(b));
            string at = $"tick {t}: A {sa}, B {sb}; D {d}";
            if (t == 0) Check(sa == (true, d, 7) && !sb.Paused, $"setup: A's first run takes D strong ({at})");
            if (t == 2) Check(sb == (true, d, 7), $"setup: B's first run takes D strong, two ticks after A's ({at})");
            if (t == 4) Check(sa == (true, 0, long.MaxValue) && world.ThreatScanRanAgainForTest(a), $"setup: A's scan runs again ({at})");
            if (t == 6) Check(sb == (true, 0, long.MaxValue) && world.ThreatScanRanAgainForTest(b), $"setup: B's scan runs again ({at})");
            if (t == 8) Check(sa == (true, d, 7) && sb == (true, d, 7) && world.ThreatScanRanAgainForTest(b), $"setup: both second runs hold D at rank 0 ({at})");
            if (t == 9)
            {
                Check(!sa.Paused && startsA.Count > 0 && IsReactionTo(startsA[0], d), $"setup: A's second run ends with D weak, and A uses its pick as it is ({at}; A started [{string.Join(", ", startsA)}])");
                Check(sb == (true, d, 7) && world.ThreatScanRanAgainForTest(b), $"B's own scan goes on where it was, still marked as having run again ({at})");
            }
        }
        Check(startsB.Count > 0 && startsB[0].Tick == 11 && IsReactionTo((startsB[0].Kind, startsB[0].Target), d),
            $"B does not take A's pick: the first thing it starts is the reaction to D, when its own scan ends on tick 11 ([{string.Join(", ", startsB)}]; D {d})");
    }

    // By day, one candidate a slice: a run takes four ticks (the dragon D1 7 tiles off, this person, the dragon D2 6 tiles
    // off, a deer). D2 fights this person and is weak (rank 1) until D1 is gone. D1 is strong when a run takes it and weak
    // by the run's end, so the scan runs again. In that second run D1 dies while the scan holds it, and the scan starts
    // again for the dead pick, as on main, still marked as having run again. In the third run D2 is strong when taken and
    // weak by the end: that pick is used as it is, and D2 is fled. With the mark lost at the dead pick, the scan would run
    // a fourth time.
    private static void DeadPickKeepsTheMark()
    {
        var (world, owner, other) = Village(Realistic, MindConfig.Default with { FatiguePerTick = 0, QuerySliceBudget = 1 }, (28, 12), (41, 12), (41, 17));
        world.KillForTest(other);
        while (world.LastCompletedTick < 600) world.Step(); // by day, past the sleep window
        long d1 = Spawn(world, 28, 12, Dragon), d2 = Spawn(world, 41, 12, Dragon);
        Spawn(world, 41, 17, Deer);
        world.MoveForTest(owner, 35, 12);
        int restarts = 0;
        bool killed = false, markedFirst = false, markedSecond = false;
        var starts = new List<(ActionKind Kind, long Target)>();
        for (int t = 0; t < 40 && !starts.Any(s => s.Kind is ActionKind.Flee or ActionKind.Defend); t++)
        {
            if (world.ActionOf(d2) != ActionKind.Defend) world.StartFightForTest(d2, owner);
            var before = world.ThreatScanForTest(owner);
            bool holdsD1 = before.Paused && before.BestId == d1, holdsD2 = before.Paused && before.BestId == d2;
            if (!killed && restarts == 1 && holdsD1)
            {
                world.KillForTest(d1);
                killed = true;
            }
            else if (!killed) world.SetHealthForTest(d1, holdsD1 ? 200_000 : 1_000_000);
            world.SetHealthForTest(d2, restarts >= 2 && !holdsD2 ? 1_000_000 : 200_000);
            starts.AddRange(StepStarts(world, [owner])[owner]);
            var scan = world.ThreatScanForTest(owner);
            if (before.Paused && before.BestId != 0 && scan == (true, 0, long.MaxValue))
            {
                restarts++;
                if (restarts == 1) markedFirst = world.ThreatScanRanAgainForTest(owner);
                if (restarts == 2) markedSecond = world.ThreatScanRanAgainForTest(owner);
            }
        }
        Check(killed, "setup: D1 died while the second run held it");
        Check(markedFirst, "setup: the scan ran again for D1, which counted for less");
        Check(markedSecond, "the scan started again for the dead pick is still marked as having run again");
        Check(restarts == 2, $"the scan starts again twice, for the pick that counted for less and for the dead one, and not a third time ({restarts})");
        Check(starts.Count > 0 && IsReactionTo(starts[0], d2), $"the first thing started is the reaction to D2, the third run's pick used as it is ([{string.Join(", ", starts)}]; D1 {d1}, D2 {d2})");
    }

    // By day, one candidate a slice, the person penned so that it stays where it is. An idle dragon 7 tiles off is strong when
    // a run takes it and weak by the run's end, look after look. Each look runs again once and then lets the dragon be
    // (weak, far, and after nobody). The mark that a scan has run again goes with that scan: the next look runs again too.
    private static void EachLookRunsAgainOnce()
    {
        var (world, owner, other) = Village(Realistic, MindConfig.Default with { FatiguePerTick = 0, QuerySliceBudget = 1 }, (35, 12), (28, 12), (41, 12), (41, 17));
        world.KillForTest(other);
        while (world.LastCompletedTick < 600) world.Step(); // by day, past the sleep window
        long d = Spawn(world, 28, 12, Dragon);
        Spawn(world, 41, 12, Wolf);
        Spawn(world, 41, 17, Deer);
        world.MoveForTest(owner, 35, 12);
        for (int t = 0; t < 60 && world.ThreatScanForTest(owner).Paused; t++) world.Step();
        world.ThinkInForTest(owner, 1);
        var perLook = new List<int>();
        int restarts = 0;
        for (int t = 0; t < 300 && perLook.Count < 3; t++)
        {
            var before = world.ThreatScanForTest(owner);
            world.SetHealthForTest(d, before.Paused && before.BestId == d ? 200_000 : 1_000_000);
            var started = StepStarts(world, [owner])[owner];
            Check(!started.Any(s => s.Kind is ActionKind.Flee or ActionKind.Defend), $"the dragon, weak when each scan ends, is let be ([{string.Join(", ", started)}])");
            var scan = world.ThreatScanForTest(owner);
            if (before.Paused && before.BestId != 0 && scan == (true, 0, long.MaxValue)) restarts++;
            if (before.Paused && !scan.Paused)
            {
                perLook.Add(restarts);
                restarts = 0;
            }
        }
        Check(perLook.Count == 3 && perLook.All(n => n == 1), $"three looks in a row, each running again exactly once ([{string.Join(", ", perLook)}])");
    }

    // One candidate per scan slice. The scan is paused holding an idle wolf 5 tiles off (rank 2) before it reaches an unhurt
    // dragon 8 tiles off (rank 0). A save from before K19 holds a bare distance there, which reads as rank 0, so the wolf would
    // keep the lead and then be overlooked. It no longer ranks when the scan ends, so the scan runs again and finds the
    // dragon, as from K19's own save. A paused best outside the format (a rank 0-2 above a distance, or nothing yet) does not
    // load; the check is of the format only, so a well-formed but wrong best still loads, as on main.
    private static void PreK19PausedScan()
    {
        PreK19PausedScanAt(day: true);
        var (world, owner) = PreK19PausedScanAt(day: false);
        foreach (long good in new[] { 0L, 2 * (1L << 32) + int.MaxValue })
        {
            world.SetThreatScanBestMetricForTest(owner, good);
            Check(Loads(world), $"a paused threat scan holding a best at {good} (a rank 0-2 above a distance) loads");
        }
        PreK19DamagedSaves(world, owner);
    }

    // Run at night and by day: a person who overlooks the dragon starts something else first (Sleep at night, Read by day).
    private static (SimulationWorld World, long Owner) PreK19PausedScanAt(bool day)
    {
        string when = day ? "by day" : "at night";
        var (world, owner, _, wolf, dragon) = WolfAndDragon(Realistic, MindConfig.Default with { FatiguePerTick = 0, QuerySliceBudget = 1 });
        if (day) while (world.LastCompletedTick < 700) world.Step(); // past the sleep window (ticks 1999 to 499 of 2400)
        for (int t = 0; t < 60 && world.ThreatScanForTest(owner).Paused; t++) world.Step();
        world.MoveForTest(owner, 35, 12);
        bool held = false;
        for (int t = 0; t < 40 && !held; t++)
        {
            world.Step();
            held = world.ThreatScanForTest(owner) is { Paused: true } s && s.BestId == wolf;
        }
        Check(held, $"{when}, setup: the paused scan holds the idle wolf ({world.ThreatScanForTest(owner)}; wolf {wolf})");
        Check(world.ThreatScanForTest(owner).BestMetric == 2 * (1L << 32) + 5, $"{when}, setup: at rank 2 ({world.ThreatScanForTest(owner)})");
        byte[] own = SaveBytes(world);
        world.SetThreatScanBestMetricForTest(owner, 5); // as a save from before K19 holds it: the bare distance
        byte[] old = SaveBytes(world);
        foreach (var (name, bytes, again) in new[] { ("its own", own, false), ("a pre-K19", old, true) })
        {
            var (starts, ranAgain) = StartsAndRunAgain(SimulationWorld.Load(new MemoryStream(bytes)), owner, 12);
            Check(starts.Count > 0 && IsReactionTo(starts[0], dragon), $"{when}, from {name} save: the first thing started is the reaction to the dragon, within 12 ticks ([{string.Join(", ", starts)}]; wolf {wolf}, dragon {dragon})");
            // The first start alone leans on what an idle person starts meanwhile, so the way there is checked too.
            Check(ranAgain == again, $"{when}, from {name} save: the scan {(again ? "runs again (the wolf it held at a bare distance no longer ranks)" : "ends without running again")}");
        }
        return (world, owner);
    }

    private static void PreK19DamagedSaves(SimulationWorld world, long owner)
    {
        foreach (long bad in new[] { -5L, (1L << 31) + 5, 3 * (1L << 32) + 5, long.MaxValue })
        {
            world.SetThreatScanBestMetricForTest(owner, bad);
            Check(!Loads(world), $"a paused threat scan holding a best at {bad} does not load");
        }

        // A scan paused before it has a best holds nothing there (long.MaxValue); anything else does not load either. The
        // wolf has a higher id than the owner and shares the owner's scan bucket, so the first slice meets only the owner.
        var (w2, o2, _) = Village(Realistic, MindConfig.Default with { FatiguePerTick = 0, QuerySliceBudget = 1 }, (32, 12));
        Spawn(w2, 32, 12, Wolf);
        for (int t = 0; t < 60 && w2.ThreatScanForTest(o2).Paused; t++) w2.Step();
        w2.MoveForTest(o2, 35, 12);
        w2.Step();
        Check(w2.ThreatScanForTest(o2) == (true, 0, long.MaxValue), $"setup: paused before it has a best ({w2.ThreatScanForTest(o2)})");
        Check(Loads(w2), "a scan paused before it has a best loads");
        foreach (long bad in new[] { 0L, 5L })
        {
            w2.SetThreatScanBestMetricForTest(o2, bad);
            Check(!Loads(w2), $"a paused threat scan with no best but a metric of {bad} does not load");
        }
    }

    private static bool Loads(SimulationWorld w)
    {
        try { SimulationWorld.Load(new MemoryStream(SaveBytes(w))); return true; }
        catch (SaveFormatException) { return false; }
    }

    // One candidate per scan slice. The scan is paused holding an idle wolf 5 tiles off (rank 2) when the wolf turns on this
    // person (rank 1). A pick that matters more by the end is kept, not scanned for again: the scan ends on its own and the
    // wolf is fled without a new scan first.
    private static void RankRoseMidScan()
    {
        var (world, owner, _) = Village(Realistic, MindConfig.Default with { FatiguePerTick = 0, QuerySliceBudget = 1 }, (30, 12));
        long wolf = Spawn(world, 30, 12, Wolf);
        for (int t = 0; t < 60 && world.ThreatScanForTest(owner).Paused; t++) world.Step();
        world.MoveForTest(owner, 35, 12);
        bool held = false;
        for (int t = 0; t < 40 && !held; t++)
        {
            world.Step();
            held = world.ThreatScanForTest(owner) is { Paused: true } s && s.BestId == wolf;
        }
        Check(held && world.ThreatScanForTest(owner).BestMetric == 2 * (1L << 32) + 5, $"setup: the paused scan holds the idle wolf at rank 2 ({world.ThreatScanForTest(owner)}; wolf {wolf})");
        world.StartFightForTest(wolf, owner);
        bool fled = false;
        for (int t = 0; t < 6 && !fled; t++)
        {
            fled = StepStarts(world, [owner])[owner].Any(s => s.Kind is ActionKind.Flee or ActionKind.Defend && s.Target == wolf);
            var scan = world.ThreatScanForTest(owner);
            Check(!(scan.Paused && scan.BestId == 0), $"the scan is not started again ({scan})");
        }
        Check(fled, $"the wolf is fled ({world.ActionOf(owner)})");
    }

    private static void BodyOff()
    {
        var (world, owner, _, wolf, _) = WolfAndDragon(BodyConfig.Default);
        world.MoveForTest(owner, 35, 12);
        var t = world.NearestThreatForTest(owner);
        Check(t == (wolf, 5, false), $"Body off: the nearest, the wolf, is the threat ({t})");
    }

    // One candidate per scan slice, so a threat scan spans ticks and its best so far (rank above distance) is saved.
    private static void LiveEqualsLoaded()
    {
        var (world, owner, other, _, _) = WolfAndDragon(Realistic, MindConfig.Default with { FatiguePerTick = 0, QuerySliceBudget = 1 });
        world.MoveForTest(owner, 35, 12);
        world.MoveForTest(other, 35, 12);
        SimulationWorld? twin = null;
        int paused = 0, rankedPaused = 0;
        for (int t = 1; t <= 60; t++)
        {
            world.Step();
            twin?.Step();
            if (twin is not null && t % 5 == 0) Check(twin.StateHash() == world.StateHash(), $"tick {world.LastCompletedTick}: live and loaded diverge");
            if (t > 12) continue;
            foreach (long id in new[] { owner, other })
            {
                var scan = world.ThreatScanForTest(id);
                if (!scan.Paused) continue;
                paused++;
                if (scan.BestMetric is >= 1L << 32 and < long.MaxValue) rankedPaused++;
            }
            using var ms = new MemoryStream();
            world.Save(ms);
            var loaded = SimulationWorld.Load(new MemoryStream(ms.ToArray()));
            Check(loaded.StateHash() == world.StateHash(), $"tick {world.LastCompletedTick}: hash after load");
            if (t == 3) twin = loaded;
        }
        Check(paused > 0 && rankedPaused > 0, $"saved while a threat scan was paused ({paused}), with a ranked best so far ({rankedPaused})");
    }
}
