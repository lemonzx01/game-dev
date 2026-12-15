namespace FantasyWorld.Simulation;

/// <summary>Queued path search for an entity's Eat/Drink action. Token = the entity's StepToken when queued.</summary>
internal readonly record struct PathRequest(long EntityId, ActionKind Kind, long Token);

/// <summary>
/// ARCHITECTURE §6 path budget: searches are queued and served FIFO after the scheduler each tick. A request
/// starts only when the remaining per-tick node budget covers its worst case (SearchNodeBudget), so a tick never
/// exceeds PathNodeBudgetPerTick and the ordered remainder carries forward. Unreachable goals put the entity on a
/// cooldown for that need (no infinite retries); a path blocked mid-walk is re-planned at most MaxReplans times.
/// </summary>
public sealed partial class SimulationWorld
{
    private readonly Queue<PathRequest> pathQueue = new();
    private Navigation? navigation; // reusable search buffers, created on first use


    private void RequestPath(EntityState e, ActionKind kind)
    {
        e.Mind.StepToken++; // supersedes any pending step of the previous action
        e.Mind.AwaitingPath = true;
        e.Mind.Path = null;
        e.Mind.PathIndex = 0;
        pathQueue.Enqueue(new PathRequest(e.Id.Value, kind, e.Mind.StepToken));
    }

    private bool OnCooldown(in MindState m, ActionKind kind, long now) =>
        (kind switch { ActionKind.Eat => m.NoFoodUntil, ActionKind.Work or ActionKind.Read or ActionKind.Tame => m.NoWorkUntil, _ => m.NoWaterUntil }) > now;

    /// <summary>Whether every step of a path keeps to the animal's leash (stricter outside its grounds than the search).</summary>
    private bool LeashAllows(EntityState e, int[] path)
    {
        if (!AnimalLeashTarget(e, out int hx, out int hy, out int radius)) return true;
        int x = e.X, y = e.Y;
        foreach (int cell in path)
        {
            int nx = cell % options.MapWidth, ny = cell / options.MapWidth;
            if (!StepHonorsLeash(x, y, hx, hy, radius, nx, ny)) return false;
            x = nx;
            y = ny;
        }
        return true;
    }

    /// <summary>
    /// A* toward the foe, which reaches much farther than the nearest-goal search for the same node budget. The last step (onto
    /// the foe) is left off, so a leashed animal may stop beside a foe that stands outside its grounds.
    /// </summary>
    private int[]? PathToFoe(EntityState e, int budget, Func<int, bool>? canVisit, out int expanded)
    {
        expanded = 0;
        if (FindLive(e.Mind.TargetEntity) is not (int i and >= 0)) return null;
        var foe = entities[i];
        int goal = Cell(foe.X, foe.Y);
        var path = navigation!.FindPath(terrain, options.MapWidth, options.MapHeight, e.X, e.Y, foe.X, foe.Y, budget, out expanded,
            canVisit is null ? null : cell => cell == goal || canVisit(cell));
        return path is { Length: > 0 } ? path[..^1] : path;
    }

    private (int X, int Y)? LongRouteGoal(EntityState e) => e.WorkGoal switch
    {
        WorkGoal.TradeTravel when e.TradePartner > 0 && e.TradePartner <= settlements.Count =>
            (settlements[e.TradePartner - 1].X, settlements[e.TradePartner - 1].Y),
        // FIX-R4: someone going indoors out of the cold heads for their house; every other return is to the centre.
        WorkGoal.ReturnHome when SettlementOf(e) is { } home => NeedsShelter(e, tick + 1) ? HomeSpot(e, home) : (home.X, home.Y),
        _ => null,
    };

    /// <summary>
    /// K42: whether this trader's last search for the way home found none, its cooldown having run out just now. Read from the
    /// saved work cooldown, so a loaded world answers as the live one does. Only someone on a trip: the way home is the only
    /// work they search for once the buyer is behind them, while anyone else's cooldown may come from food or wood not found.
    /// </summary>
    private bool LastWayHomeFailed(EntityState e, long now) =>
        e.OnTrip && e.Mind.NoWorkUntil > 0 && now - e.Mind.NoWorkUntil < TownCfg.WorkCooldownTicks;

    /// <summary>
    /// K42: the way home, searched from home, when the search from here just failed. A bounded search can find a way one way
    /// round and spend its nodes before finding it the other way round; a trader then walked out and could never walk back.
    /// Passable ground is passable both ways, so the way found from home is walked backwards. It gets twice a route's nodes
    /// (within the tick's budget): whoever failed has wandered a little from where their way out ended.
    /// </summary>
    private int[]? RouteFromHome(EntityState e, (int X, int Y) home, int budget, out int expanded)
    {
        RoutesFromHome++;
        var path = navigation!.FindPath(terrain, options.MapWidth, options.MapHeight, home.X, home.Y, e.X, e.Y, budget, out expanded);
        if (path is null || path.Length == 0) return path;
        var back = new int[path.Length]; // the path leaves out its start (home) and ends here; walked back it ends at home
        for (int i = 0; i < path.Length - 1; i++) back[i] = path[path.Length - 2 - i];
        back[^1] = Cell(home.X, home.Y);
        return back;
    }

    internal long RoutesFromHome { get; private set; }

    internal bool OnTripForTest(long id) => entities[FindLive(id)].OnTrip;

    internal long WorkCooldownForTest(long id) => entities[FindLive(id)].Mind.NoWorkUntil;

    internal void SetWorkCooldownForTest(long id, long until) => entities[FindLive(id)].Mind.NoWorkUntil = until;

    /// <summary>Starts (or starts again) a member's walk home; its route is searched in the next tick. Test only.</summary>
    internal void WalkHomeForTest(long id)
    {
        var e = entities[FindLive(id)];
        e.Mind.Kind = ActionKind.Work;
        e.WorkGoal = WorkGoal.ReturnHome;
        RequestPath(e, ActionKind.Work);
    }

    private void ProcessPaths(long now)
    {
        long remaining = MindCfg.PathNodeBudgetPerTick;
        long longBudget = Math.Min(TradeCfg.RouteNodeBudget, MindCfg.PathNodeBudgetPerTick);
        LastPathExpansions = 0;
        LastPathsServed = 0;
        routeSearchesLeft = TradeCfg.RouteSearchesPerTick;
        while (pathQueue.Count > 0)
        {
            var request = pathQueue.Peek();
            int i = FindLive(request.EntityId);
            var e = i >= 0 ? entities[i] : null;
            // Stale: entity died, switched action (e.g. fled) or already re-requested.
            if (e is null || e.LifeState != LifeStates.Alive || !e.Mind.AwaitingPath || e.Mind.Kind != request.Kind || e.Mind.StepToken != request.Token)
            {
                pathQueue.Dequeue();
                continue;
            }
            // Long trade/return routes share the per-tick node budget and count all expansions.
            bool toBed = request.Kind == ActionKind.Sleep && IsLongWalkToBed(e, now);
            bool longRoute = toBed || request.Kind == ActionKind.Work && IsLongRoute(e.WorkGoal);
            bool fromHome = longRoute && !toBed && e.WorkGoal == WorkGoal.ReturnHome && LastWayHomeFailed(e, now); // K42
            long budget = fromHome ? Math.Min(2 * longBudget, MindCfg.PathNodeBudgetPerTick) : longRoute ? longBudget : MindCfg.SearchNodeBudget;
            // FIX-R4: a walk home keeps clear of remembered danger and falls back to the plain route; start it only with
            // room for both searches, so the fallback is not starved by what ran earlier in the tick.
            (int X, int Y)? goal = !longRoute ? null : toBed ? HomeSpot(e, SettlementOf(e)!) : LongRouteGoal(e);
            var detour = !fromHome && goal is { } to && (toBed || e.WorkGoal == WorkGoal.ReturnHome) ? WayRoundDanger(e, to, now) : null;
            // The detour only ever gets what the tick has beyond one full plain search; with nothing beyond, no detour.
            long around = detour is null ? 0 : Math.Min(budget, MindCfg.PathNodeBudgetPerTick - budget);
            if (around <= 0) detour = null;
            long need = budget + around;
            if (remaining < need || (longRoute && routeSearchesLeft == 0)) break;
            pathQueue.Dequeue();
            if (longRoute) routeSearchesLeft--;
            navigation ??= new Navigation(terrain.Length);
            int expanded;
            int[]? path;
            if (longRoute)
            {
                if (goal is { } home && fromHome)
                    path = RouteFromHome(e, home, (int)budget, out expanded);
                else if (goal is { } g)
                {
                    path = navigation.FindPath(terrain, options.MapWidth, options.MapHeight, e.X, e.Y, g.X, g.Y,
                        (int)(detour is null ? budget : around), out expanded, detour);
                    if (path is null && detour is not null)
                    {
                        path = navigation.FindPath(terrain, options.MapWidth, options.MapHeight, e.X, e.Y, g.X, g.Y, (int)budget, out int more);
                        expanded += more;
                    }
                }
                else
                {
                    expanded = 0;
                    path = null;
                }
            }
            else
            {
                Func<int, bool>? canVisit = null;
                int w = options.MapWidth;
                if (AnimalLeashTarget(e, out int hx, out int hy, out int leashRadius))
                {
                    int limit = Math.Max(leashRadius, Math.Max(Math.Abs(e.X - hx), Math.Abs(e.Y - hy)));
                    canVisit = cell => Math.Max(Math.Abs(cell % w - hx), Math.Abs(cell / w - hy)) <= limit;
                }
                bool avoidDanger = request.Kind == ActionKind.Work
                    && e.WorkGoal is WorkGoal.Harvest or WorkGoal.GatherFood or WorkGoal.GatherWood
                    && HasRecentDangerMemory(e, now);
                if (request.Kind == ActionKind.Defend) path = PathToFoe(e, (int)budget, canVisit, out expanded); // K18
                else path = navigation.FindNearest(terrain, options.MapWidth, options.MapHeight, e.X, e.Y,
                    MindCfg.PerceptionRadius, (int)budget,
                    cell => request.Kind switch
                    {
                        ActionKind.Eat => CanEatAt(e, cell),
                        ActionKind.Work => IsWorkGoal(e, cell) && (!avoidDanger || !RemembersDangerNear(e, cell % w, cell / w, now)),
                        ActionKind.Read => SettlementOf(e) is { } home && cell == Cell(home.X, home.Y),
                        ActionKind.Sleep => SettlementOf(e) is { } town && (cell % w, cell / w) == HomeSpot(e, town),
                        _ => CanConsumeAt(cell, ResourceKind.Water),
                    }, out expanded, canVisit);
            }
            if (request.Kind == ActionKind.Defend && path is not null && !LeashAllows(e, path)) path = null; // K18: it could never walk it
            remaining -= expanded;
            LastPathExpansions += expanded;
            LastPathsServed++;
            e.Mind.AwaitingPath = false;
            if (path is null)
            {
                if (request.Kind == ActionKind.Work && e.WorkGoal == WorkGoal.TradeTravel && e.TradePartner != 0)
                    FailTradeOutbound(e, now); // immediate ReturnHome with cargo; deal suppressed for cooldown
                else if (request.Kind == ActionKind.Defend)
                {
                    e.UnreachableFoe = e.Mind.TargetEntity; // K18
                    e.UnreachableUntil = now + 3 * MindCfg.UnreachableCooldownTicks; // a foe is left longer than a meal
                }
                else if (request.Kind == ActionKind.Eat) e.Mind.NoFoodUntil = now + MindCfg.UnreachableCooldownTicks;
                else if (request.Kind is ActionKind.Work or ActionKind.Read) e.Mind.NoWorkUntil = now + TownCfg.WorkCooldownTicks;
                else if (request.Kind == ActionKind.Sleep) { SleepOrReplan(e, now); continue; } // FIX-R3 #3/#7: sleep here if still due; keep serving the queue
                else e.Mind.NoWaterUntil = now + MindCfg.UnreachableCooldownTicks;
                Emit(new WorldEvent(0, now, EventKinds.PathFailed, 0, e.Id.Value, 0, e.X, e.Y, (int)request.Kind));
                FinishAction(e, now);
                continue;
            }
            if (fromHome) e.Mind.NoWorkUntil = 0; // K42: found; a new way looked for on this walk starts from here again, clear of danger
            e.Mind.Path = path;
            e.Mind.PathIndex = 0;
            ScheduleStep(e, now + (path.Length == 0 ? 1 : MoveTicks(e)));
        }
    }

    /// <summary>Called when the next path cell became impassable (e.g. God SetTerrain).</summary>
    private void OnPathBlocked(EntityState e, long now)
    {
        if (e.Mind.Kind is ActionKind.Eat or ActionKind.Drink or ActionKind.Work or ActionKind.Read or ActionKind.Sleep && e.Mind.Replans < MindCfg.MaxReplans)
        {
            e.Mind.Replans++;
            RequestPath(e, e.Mind.Kind);
            return;
        }
        if (e.Mind.Kind == ActionKind.Work && e.WorkGoal == WorkGoal.TradeTravel && e.TradePartner != 0)
        {
            FailTradeOutbound(e, now);
            Emit(new WorldEvent(0, now, EventKinds.PathFailed, 0, e.Id.Value, 0, e.X, e.Y, (int)e.Mind.Kind));
        }
        if (e.Mind.Kind == ActionKind.Wander) { StartIdle(e, now); return; }
        FinishAction(e, now);
    }

    private void WritePathQueue(BinaryWriter w)
    {
        w.Write((uint)pathQueue.Count);
        foreach (var r in pathQueue)
        {
            w.Write(r.EntityId);
            w.Write((int)r.Kind);
            w.Write(r.Token);
        }
    }

    // ---- God terrain tool -----------------------------------------------------------------------

    private CommandReason ApplyTerrain(SetTerrainCommand c)
    {
        int cell = Cell(c.X, c.Y);
        foreach (var kind in new[] { ResourceKind.Food, ResourceKind.Water, ResourceKind.Wood })
            if (resources.Find(cell, kind) >= 0) return CommandReason.HasResource;
        foreach (var s in settlements)
            if (s.X == c.X && s.Y == c.Y && !TerrainRules.IsPassable(c.Terrain)) return CommandReason.Occupied;
        if (PlotAt(cell) is not null && c.Terrain != Terrain.Grass) return CommandReason.Occupied;
        if (HouseOnCell(cell) is not null && c.Terrain != Terrain.Grass) return CommandReason.Occupied;
        if (!TerrainRules.IsPassable(c.Terrain) && NearbyIds(c.X, c.Y, 0).Count > 0) return CommandReason.Occupied;
        terrain[cell] = c.Terrain;
        map = new MapView(options.MapWidth, options.MapHeight, System.Collections.Immutable.ImmutableArray.Create(terrain));
        return CommandReason.None;
    }

    // ---- Queries and test hooks -----------------------------------------------------------------

    /// <summary>Living entity ids within a Chebyshev radius, ascending by id (grid query + exact filter).</summary>
    internal List<long> NearbyIds(int x, int y, int radius)
    {
        var result = new List<long>();
        grid.Query(x, y, radius, id =>
        {
            var e = entities[FindLive(id)];
            if (e.LifeState == LifeStates.Alive && Math.Max(Math.Abs(e.X - x), Math.Abs(e.Y - y)) <= radius) result.Add(id);
        });
        result.Sort();
        return result;
    }

    internal IEnumerable<(long Id, int X, int Y)> LivePositionsForTest() =>
        entities.Where(e => e.LifeState == LifeStates.Alive).Select(e => (e.Id.Value, e.X, e.Y));

    internal long LastPathExpansions { get; private set; }
    internal int LastPathsServed { get; private set; }
    internal int PendingPathRequests => pathQueue.Count;

    /// <summary>Path-queue backlog for the T014 benchmark (read-only diagnostics).</summary>
    public int PendingPathRequestsForBenchmark { get { CheckAccess(); return pathQueue.Count; } }

    /// <summary>Pending discretionary decisions (read-only diagnostics for benchmarks/profiling).</summary>
    public int PendingDecisionsForBenchmark { get { CheckAccess(); return scheduler.DiscretionaryCount; } }

    /// <summary>Decisions already overdue at the next tick, including stale entries (diagnostics, O(n)).</summary>
    public int OverdueDecisionsForBenchmark { get { CheckAccess(); return scheduler.OverdueDiscretionary(tick + 1); } }
}
