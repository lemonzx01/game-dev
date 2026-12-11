using System.Collections.Immutable;

namespace FantasyWorld.Simulation;

/// <summary>Read model of one house (R3). Built once Labour reaches LabourNeeded.</summary>
public sealed record HouseView(int Id, int SettlementId, int X, int Y, bool Built, int Labour, int LabourNeeded, int Residents);

internal sealed class House
{
    public int Id;          // index + 1, never removed
    public int SettlementId;
    public int Cell;
    public int Labour;      // person-ticks of work done
    public readonly List<long> Residents = new(); // ascending entity ids; derived from EntityState.HouseId (rebuilt on load)
}

/// <summary>
/// R3 houses and households (SettlementConfig.HouseCost &gt; 0; the realism preset turns it on). A town with unsettled adults
/// (homeless, or grown and still living with a parent) pays wood from storage to start one house at a time; members build it
/// in shifts, and interrupted work keeps the labour done. Households are a couple plus children: a sapient female conceives
/// only with a house, a free bed in it (pregnancies counted) and a town food reserve. Members sleep and take refuge at their
/// house, and children stay near a living parent.
/// </summary>
public sealed partial class SimulationWorld
{
    private const int HouseholdIntervalTicks = 50; // how often grown or homeless adults are matched to free homes
    private const int Householders = 2;            // a couple; the other beds are for their children

    private readonly List<House> houses = new();

    private bool HousingOn => TownCfg.HouseCost > 0;

    private House? HouseOf(EntityState e) => e.HouseId > 0 ? houses[e.HouseId - 1] : null;

    private bool IsBuilt(House h) => h.Labour >= TownCfg.HouseLabourTicks;

    private House? UnfinishedHouse(int settlementId)
    {
        foreach (var h in houses)
            if (h.SettlementId == settlementId && !IsBuilt(h)) return h;
        return null;
    }

    private House? HouseOnCell(int cell)
    {
        foreach (var h in houses)
            if (h.Cell == cell) return h;
        return null;
    }

    /// <summary>Where a member beds down and shelters: their house, or the town centre while they have none.</summary>
    private (int X, int Y) HomeSpot(EntityState e, Settlement s) =>
        HouseOf(e) is { } h ? (h.Cell % options.MapWidth, h.Cell / options.MapWidth) : (s.X, s.Y);

    private long FoodReserve(Settlement s) => (long)TownCfg.BirthFoodReserve * s.Members;

    // ---- Building ------------------------------------------------------------------------------

    /// <summary>
    /// House work comes before ordinary work once the town's food reserve is met. Collecting the wood is shared out: a third of
    /// the members per day, so a town with no wood in reach keeps farming.
    /// </summary>
    private WorkGoal HousingGoal(EntityState e, Settlement s)
    {
        if (!HousingOn || s.Food < FoodReserve(s)) return WorkGoal.None;
        // Offered only when the member can walk there: house work comes first, so a hopeless trip would block all other work.
        if (UnfinishedHouse(s.Id) is { } site) return CanWalk(e.X, e.Y, c => c == site.Cell) ? WorkGoal.Build : WorkGoal.None;
        if (!s.HousingWanted) return WorkGoal.None;
        if (s.Wood < TownCfg.HouseCost)
            return (e.Id.Value + (tick + 1) / options.Calendar.TicksPerDay) % 3 == 0 && CanWalk(e.X, e.Y, HasWood)
                ? WorkGoal.GatherWood : WorkGoal.None;
        return FindHouseSite(s) is >= 0 and var cell && CanWalk(e.X, e.Y, c => c == cell) ? WorkGoal.Build : WorkGoal.None;
    }

    private bool HasWood(int cell) => resources.Find(cell, ResourceKind.Wood) is >= 0 and var n && resources[n].Amount > 0;

    /// <summary>Whether a goal tile can be walked to inside the box the work path search uses (PerceptionRadius around the start).</summary>
    private bool CanWalk(int fromX, int fromY, Func<int, bool> goal) => FirstWalkable(fromX, fromY, MindCfg.PerceptionRadius, goal) >= 0;

    /// <summary>The first goal tile in walking order from a start, within a Chebyshev radius of it; -1 if none. No random draws.</summary>
    private int FirstWalkable(int fromX, int fromY, int radius, Func<int, bool> goal)
    {
        var seen = new HashSet<int> { Cell(fromX, fromY) };
        var queue = new Queue<int>();
        queue.Enqueue(Cell(fromX, fromY));
        while (queue.Count > 0)
        {
            int cell = queue.Dequeue();
            if (goal(cell)) return cell;
            int cx = cell % options.MapWidth, cy = cell / options.MapWidth;
            foreach (var (dx, dy) in Neighbours)
            {
                int x = cx + dx, y = cy + dy;
                if (!InBounds(x, y) || Math.Max(Math.Abs(x - fromX), Math.Abs(y - fromY)) > radius) continue;
                int next = Cell(x, y);
                if (TerrainRules.IsPassable(terrain[next]) && seen.Add(next)) queue.Enqueue(next);
            }
        }
        return -1;
    }

    /// <summary>
    /// The first free grass tile in walking order from the town centre (inside the grounds and within a work path of the
    /// centre): at least two tiles out, no plot or resource, and not touching another house. -1 when the town has no room.
    /// The answer follows from the terrain, the farm plots, the resource tiles (which never move) and the houses alone, so a
    /// town keeps it until one of those changes: a full town asks on every member's decision, and each walk over the grounds
    /// compares every tile with every house.
    /// </summary>
    private int FindHouseSite(Settlement s)
    {
        if (s.CachedSiteRevision != houseSiteRevision || HouseSiteCacheOff)
        {
            HouseSiteSearches++;
            s.CachedSite = FirstWalkable(s.X, s.Y, Math.Min(TownCfg.Radius, MindCfg.PerceptionRadius), cell => IsHouseSite(s, cell));
            s.CachedSiteRevision = houseSiteRevision;
        }
        return s.CachedSite;
    }

    // Moves on whenever something FindHouseSite reads changes: a tile's terrain, a new town's plots, a house's tile.
    // Derived (not saved or hashed); a loaded world starts with no answers kept.
    private long houseSiteRevision;

    /// <summary>House-site walks really made (derived, never saved or hashed), and a switch that walks every time (for tests).</summary>
    internal long HouseSiteSearches { get; private set; }
    internal bool HouseSiteCacheOff { get; set; }

    /// <summary>A site that can no longer be walked to from the centre (terrain changed) moves; its wood and labour go with it.</summary>
    private void MoveCutOffSites(long now)
    {
        foreach (var h in houses)
        {
            if (IsBuilt(h)) continue;
            var s = settlements[h.SettlementId - 1];
            if (CanWalk(s.X, s.Y, c => c == h.Cell) || FindHouseSite(s) is not (>= 0 and var cell)) continue;
            h.Cell = cell;
            houseSiteRevision++; // the new tile is taken and the old one is free again
            Emit(new WorldEvent(0, now, EventKinds.HouseMoved, 0, 0, s.Id, cell % options.MapWidth, cell / options.MapWidth, h.Id));
        }
    }

    private bool IsHouseSite(Settlement s, int cell) => IsHouseSite(s.X, s.Y, cell);

    private bool IsHouseSite(int centreX, int centreY, int cell)
    {
        int x = cell % options.MapWidth, y = cell / options.MapWidth;
        if (Math.Max(Math.Abs(x - centreX), Math.Abs(y - centreY)) < 2 || terrain[cell] != Terrain.Grass || PlotAt(cell) is not null) return false;
        if (resources.Find(cell, ResourceKind.Food) >= 0 || resources.Find(cell, ResourceKind.Water) >= 0 || resources.Find(cell, ResourceKind.Wood) >= 0) return false;
        foreach (var h in houses)
            if (Math.Max(Math.Abs(x - h.Cell % options.MapWidth), Math.Abs(y - h.Cell / options.MapWidth)) <= 1) return false;
        return true;
    }

    /// <summary>Pays the wood (an explicit sink recorded in the event) and marks out the site.</summary>
    private void StartHouse(Settlement s, EntityState builder, long now)
    {
        if (UnfinishedHouse(s.Id) is not null || s.Wood < TownCfg.HouseCost || FindHouseSite(s) is not (>= 0 and var cell)) return;
        var before = BuyerSignature(s);
        s.Wood -= TownCfg.HouseCost;
        InvalidateSettlementEconomy(s, before);
        houses.Add(new House { Id = houses.Count + 1, SettlementId = s.Id, Cell = cell });
        houseSiteRevision++; // the tile and the tiles round it are no longer house sites, for any town
        Emit(new WorldEvent(0, now, EventKinds.HouseStarted, 0, builder.Id.Value, s.Id, cell % options.MapWidth, cell / options.MapWidth, (int)ResourceKind.Wood, TownCfg.HouseCost));
    }

    /// <summary>On site: the first call starts a shift, the second ends it (FinishBuilding credits the labour).</summary>
    private void BuildStep(EntityState e, long now)
    {
        if (e.BuildSince == 0 && SettlementOf(e) is { } s && UnfinishedHouse(s.Id) is { } site && site.Cell == Cell(e.X, e.Y))
        {
            e.BuildSince = now;
            ScheduleStep(e, now + Math.Min(TownCfg.HouseShiftTicks, TownCfg.HouseLabourTicks - site.Labour));
            return;
        }
        FinishAction(e, now);
    }

    /// <summary>Leaving a shift for any reason keeps the ticks worked, on the house.</summary>
    private void FinishBuilding(EntityState e, long now)
    {
        if (e.BuildSince == 0) return;
        long worked = now - e.BuildSince;
        e.BuildSince = 0;
        if (SettlementOf(e) is not { } s || UnfinishedHouse(s.Id) is not { } site || site.Cell != Cell(e.X, e.Y)) return;
        site.Labour = (int)Math.Min(TownCfg.HouseLabourTicks, site.Labour + worked);
        if (!IsBuilt(site)) return;
        Emit(new WorldEvent(0, now, EventKinds.HouseBuilt, 0, e.Id.Value, s.Id, e.X, e.Y, site.Id));
        settlementViews = null;
        TickHouseholds(now);
    }

    // ---- Households ----------------------------------------------------------------------------

    private bool IsGrown(EntityState e, long now) => StageOf(e, now) != LifeStage.Juvenile;

    private static bool LivesWithParent(EntityState e, House h) => h.Residents.Contains(e.MotherId) || h.Residents.Contains(e.FatherId);

    private int PregnantIn(House h)
    {
        int n = 0;
        foreach (long id in h.Residents)
            if (FindLive(id) is int i and >= 0 && entities[i].PregnantUntil != 0) n++;
        return n;
    }

    private int FreeBeds(House h) => TownCfg.HouseCapacity - h.Residents.Count - PregnantIn(h);

    private void MoveInto(EntityState e, House? h)
    {
        HouseOf(e)?.Residents.Remove(e.Id.Value);
        e.HouseId = h?.Id ?? 0;
        if (h is null) return;
        int at = h.Residents.BinarySearch(e.Id.Value);
        if (at < 0) h.Residents.Insert(~at, e.Id.Value);
    }

    /// <summary>Grown residents who head the home (no parent in it); a house takes at most a couple of these.</summary>
    private (int Count, Sex First) HouseholdersOf(House h, long now)
    {
        int n = 0;
        var first = Sex.Unspecified;
        foreach (long id in h.Residents)
        {
            if (FindLive(id) is not (int i and >= 0)) continue;
            var o = entities[i];
            if (o.LifeState != LifeStates.Alive || !IsGrown(o, now) || LivesWithParent(o, h)) continue;
            if (n++ == 0) first = o.Sex;
        }
        return (n, first);
    }

    /// <summary>
    /// Matches unsettled adults to built houses of their town: the homeless first, then grown children still with a parent;
    /// by id. A house with one householder of the other sex is preferred, then one with none. Their own young children move
    /// with them while there is room. Records whether the town still needs a house.
    /// </summary>
    private void TickHouseholds(long now)
    {
        if (!HousingOn) return;
        MoveCutOffSites(now);
        foreach (var s in settlements) s.HousingWanted = false;
        for (int pass = 0; pass < 2; pass++)
            foreach (var e in entities)
            {
                if (e.LifeState != LifeStates.Alive || e.SettlementId == 0 || !IsGrown(e, now)) continue;
                var old = HouseOf(e);
                if (pass == 0 ? old is not null : old is null || !LivesWithParent(e, old)) continue;
                int need = e.PregnantUntil != 0 ? 2 : 1;
                House? best = null;
                int bestRank = int.MaxValue;
                foreach (var h in houses)
                {
                    if (h.SettlementId != e.SettlementId || h == old || !IsBuilt(h) || FreeBeds(h) < need) continue;
                    var (count, sex) = HouseholdersOf(h, now);
                    int rank = count == 0 ? 1 : count < Householders && sex != e.Sex ? 0 : int.MaxValue;
                    if (rank < bestRank) { best = h; bestRank = rank; }
                }
                if (best is null) { settlements[e.SettlementId - 1].HousingWanted = true; continue; }
                MoveInto(e, best);
                if (old is null) continue;
                foreach (long id in old.Residents.ToArray())
                {
                    if (FindLive(id) is not (int i and >= 0)) continue;
                    var child = entities[i];
                    if ((child.MotherId == e.Id.Value || child.FatherId == e.Id.Value) && !IsGrown(child, now) && FreeBeds(best) > 0)
                        MoveInto(child, best);
                }
            }
        if (PeopleMoveTowns) TakeInChildren(now);
    }

    // R5 (and COL): a child who arrived with a parent had no house to move from; they join the parent's once there is a bed.
    private void TakeInChildren(long now)
    {
        foreach (var child in entities)
        {
            if (child.LifeState != LifeStates.Alive || child.SettlementId == 0 || child.HouseId != 0 || IsGrown(child, now)) continue;
            var house = HouseAt(child.MotherId) ?? HouseAt(child.FatherId);
            if (house is not null) MoveInto(child, house);

            House? HouseAt(long parent) =>
                parent > 0 && FindLive(parent) is int i and >= 0 && entities[i] is { LifeState: LifeStates.Alive } p
                && p.SettlementId == child.SettlementId && HouseOf(p) is { } h && FreeBeds(h) > 0 ? h : null;
        }
    }

    /// <summary>
    /// With housing on, a sapient female conceives only with a house that keeps a free bed for the child (pregnancies already
    /// counted) and while the town holds its food reserve. People without a town therefore have no children.
    /// </summary>
    private bool HousingAllowsBirth(EntityState e)
    {
        if (!HousingOn || !IsSapient(SpeciesOf(e))) return true;
        return SettlementOf(e) is { } s && HouseOf(e) is { } h && FreeBeds(h) > 0 && s.Food >= FoodReserve(s);
    }

    /// <summary>Couples share a house: at conception an unsettled father of the same town moves in if there is still a bed.</summary>
    private void JoinMother(EntityState father, EntityState mother, long now)
    {
        if (!HousingOn || HouseOf(mother) is not { } h || father.SettlementId != mother.SettlementId || father.HouseId == h.Id) return;
        if (HouseOf(father) is { } old && !LivesWithParent(father, old)) return;
        if (HouseholdersOf(h, now).Count < Householders && FreeBeds(h) > 0) MoveInto(father, h);
    }

    // ---- Children ------------------------------------------------------------------------------

    /// <summary>A young townsperson farther than ChildRadius from a living parent (mother first) walks back to them.</summary>
    private int[]? FollowParentPath(EntityState e, long now)
    {
        if (!HousingOn || e.SettlementId == 0 || !IsSapient(SpeciesOf(e)) || StageOf(e, now) != LifeStage.Juvenile) return null;
        var parent = Parent(e.MotherId) ?? Parent(e.FatherId);
        if (parent is null || Math.Max(Math.Abs(parent.X - e.X), Math.Abs(parent.Y - e.Y)) <= TownCfg.ChildRadius) return null;
        var path = new List<int>();
        int x = e.X, y = e.Y;
        while (path.Count < 2 * TownCfg.ChildRadius && Math.Max(Math.Abs(parent.X - x), Math.Abs(parent.Y - y)) > 1)
        {
            int best = -1, bestDistance = Math.Abs(parent.X - x) + Math.Abs(parent.Y - y);
            foreach (var (dx, dy) in Neighbours)
            {
                int nx = x + dx, ny = y + dy;
                int d = Math.Abs(parent.X - nx) + Math.Abs(parent.Y - ny);
                if (d >= bestDistance || !InBounds(nx, ny) || !TerrainRules.IsPassable(terrain[Cell(nx, ny)]) || !WithinLeash(e, nx, ny)) continue;
                best = Cell(nx, ny);
                bestDistance = d;
            }
            if (best < 0) break;
            path.Add(best);
            x = best % options.MapWidth;
            y = best / options.MapWidth;
        }
        return path.Count == 0 ? null : path.ToArray();

        EntityState? Parent(long id) =>
            id > 0 && FindLive(id) is int i and >= 0 && entities[i] is { LifeState: LifeStates.Alive } p && p.SettlementId == e.SettlementId && !p.OnTrip ? p : null;
    }

    // ---- Canonical encoding and reads ----------------------------------------------------------

    private void WriteHouses(BinaryWriter w)
    {
        w.Write((uint)houses.Count);
        foreach (var h in houses) { w.Write(h.SettlementId); w.Write(h.Cell); w.Write(h.Labour); }
        foreach (var s in settlements) w.Write(s.HousingWanted);
    }

    private void ReadHousesFrom(BinaryReader r)
    {
        int n = Count(r, terrain.Length);
        Require(n == 0 || HousingOn, "Houses in a world without housing.");
        var unfinished = new HashSet<int>();
        var cells = new HashSet<int>();
        foreach (var s in settlements)
        {
            cells.Add(Cell(s.X, s.Y));
            foreach (var p in s.Plots) cells.Add(p.Cell);
        }
        for (int i = 0; i < n; i++)
        {
            var h = new House { Id = i + 1, SettlementId = r.ReadInt32(), Cell = r.ReadInt32(), Labour = r.ReadInt32() };
            Require(h.SettlementId >= 1 && h.SettlementId <= settlements.Count && h.Cell >= 0 && h.Cell < terrain.Length
                    && terrain[h.Cell] == Terrain.Grass && h.Labour >= 0 && h.Labour <= TownCfg.HouseLabourTicks && cells.Add(h.Cell),
                "House invalid.");
            Require(IsBuilt(h) || unfinished.Add(h.SettlementId), "A town has two unfinished houses.");
            houses.Add(h);
        }
        foreach (var s in settlements)
        {
            s.HousingWanted = r.ReadBoolean();
            Require(!s.HousingWanted || HousingOn, "Housing wanted without housing.");
        }
    }

    /// <summary>Restored members rejoin their houses (in ascending id order, as at runtime).</summary>
    private void RestoreResident(EntityState e)
    {
        if (e.HouseId == 0) return;
        Require(e.HouseId > 0 && e.HouseId <= houses.Count, "Entity lives in an unknown house.");
        var h = houses[e.HouseId - 1];
        Require(e.LifeState == LifeStates.Alive && e.SettlementId == h.SettlementId && IsBuilt(h) && h.Residents.Count < TownCfg.HouseCapacity,
            "Resident does not fit the house.");
        h.Residents.Add(e.Id.Value);
    }

    /// <summary>All houses of a settlement, finished or not (for renderers, reports and tests).</summary>
    public IReadOnlyList<HouseView> ReadHouses(int settlementId)
    {
        CheckAccess();
        return houses.Where(h => h.SettlementId == settlementId)
            .Select(h => new HouseView(h.Id, h.SettlementId, h.Cell % options.MapWidth, h.Cell / options.MapWidth, IsBuilt(h),
                h.Labour, TownCfg.HouseLabourTicks, h.Residents.Count))
            .ToImmutableArray();
    }

    internal int HouseIdOf(long id) => entities[FindLive(id)].HouseId;
    internal long BuildSinceOf(long id) => FindLive(id) is int i and >= 0 ? entities[i].BuildSince : 0;
    internal long SpawnChildForTest(int x, int y, long mother, Sex sex = Sex.Unspecified, long father = 0) =>
        SpawnEntity(x, y, entities[FindLive(mother)].Species, tick, sex, mother, father, born: true);

    /// <summary>A house of a town at a tile, finished (the town's households fill it at their next pass) or just started.</summary>
    internal int AddHouseForTest(int settlementId, int x, int y, bool built = true)
    {
        houses.Add(new House { Id = houses.Count + 1, SettlementId = settlementId, Cell = Cell(x, y), Labour = built ? TownCfg.HouseLabourTicks : 0 });
        houseSiteRevision++;
        settlementViews = null;
        return houses.Count;
    }

    /// <summary>Where a town would start its next house; null when it has no room (for tests).</summary>
    internal (int X, int Y)? HouseSiteForTest(int settlementId) =>
        FindHouseSite(settlements[settlementId - 1]) is >= 0 and var cell ? (cell % options.MapWidth, cell / options.MapWidth) : null;
}
