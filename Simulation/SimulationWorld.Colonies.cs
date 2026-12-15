namespace FantasyWorld.Simulation;

/// <summary>
/// COL daughter towns (off by default; the realism preset turns it on; needs houses, R3). A town whose grounds are full sends
/// some of its unsettled adults to found a colony: at most <see cref="Couples"/> pairs, with their young children, their share
/// of the parent's food (at most <see cref="FoodPerSettler"/> a person) and coins, and <see cref="WoodCarried"/> wood for a
/// first house, all moved from the parent. A town tries at most once every <see cref="CooldownDays"/> (counted from its
/// founding, its last colony or its last fruitless site search), only in spring and summer, and while fewer than
/// <see cref="MaxTowns"/> towns are lived in. <see cref="SiteChecksPerDay"/> bounds the long-route path checks of one search.
/// </summary>
public sealed record ColonyConfig(bool Enabled = false, int MinMembers = 30, int Couples = 3, int FoodPerSettler = 10,
    int WoodCarried = 20, int CooldownDays = 28, int MaxTowns = 8, int SiteChecksPerDay = 3)
{
    public static ColonyConfig Default { get; } = new();
    public static ColonyConfig Realistic { get; } = new(Enabled: true);

    internal void Validate()
    {
        foreach (int v in new[] { Couples, CooldownDays, MaxTowns, SiteChecksPerDay })
            ArgumentOutOfRangeException.ThrowIfLessThan(v, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(Couples, 32);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(MaxTowns, 64);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(SiteChecksPerDay, 48);
        // The parent keeps people: it needs more members than the most adults a colony can take.
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(MinMembers, 2 * Couples);
        ArgumentOutOfRangeException.ThrowIfNegative(FoodPerSettler);
        ArgumentOutOfRangeException.ThrowIfNegative(WoodCarried);
    }

    internal void WriteCanonical(BinaryWriter w)
    {
        w.Write(Enabled);
        foreach (int v in new[] { MinMembers, Couples, FoodPerSettler, WoodCarried, CooldownDays, MaxTowns, SiteChecksPerDay })
            w.Write(v);
    }
}

public sealed partial class SimulationWorld
{
    private const int MaxTownNameChars = 32; // what a god-founded name may have (Admit)

    private ColonyConfig ColonyCfg => options.Colonies;

    /// <summary>R5 rules for people who moved town (migration) apply equally to colonists.</summary>
    private bool PeopleMoveTowns => EconomyCfg.MigrateAfterLeanDays > 0 || ColonyCfg.Enabled;

    // Work counters of the last site search, for the bounded-work test (derived, never saved or hashed).
    internal int LastColonyFloodCells { get; private set; }
    internal int LastColonyFloodBox { get; private set; } // cells of the flood fill's box, cut to the map
    internal int LastColonyCandidates { get; private set; }
    internal int LastColonyPathChecks { get; private set; }
    internal int LastColonySiteCells { get; private set; } // cells the site checks looked at: plot room, house site, water, tree

    /// <summary>Once a day, after migration: each lived-in town in id order whose grounds are full may send settlers.</summary>
    private void TickColonies(long now)
    {
        if (!ColonyCfg.Enabled || !HousingOn) return;
        if (WorldTime.From(now, options.Calendar).Season is not (Season.Spring or Season.Summer)) return;
        int lived = settlements.Count(s => !s.Abandoned);
        for (int i = 0, n = settlements.Count; i < n && lived < ColonyCfg.MaxTowns; i++)
            if (ReadyToSettle(settlements[i], now) && SendSettlers(settlements[i], now)) lived++;
    }

    /// <summary>Cheap gates first; the house-site search last.</summary>
    private bool ReadyToSettle(Settlement s, long now) =>
        !s.Abandoned && s.Members >= ColonyCfg.MinMembers && s.AlarmUntil <= now && s.Wood >= ColonyCfg.WoodCarried
        && now - Math.Max(s.FoundedTick, s.LastColonyTick) >= (long)ColonyCfg.CooldownDays * options.Calendar.TicksPerDay
        && GroundsFull(s);

    /// <summary>Unsettled adults at the last household pass, no house going up and no site left for one.</summary>
    private bool GroundsFull(Settlement s) => s.HousingWanted && UnfinishedHouse(s.Id) is null && FindHouseSite(s) < 0;

    /// <summary>
    /// Founds a colony when a pair of settlers exists, someone stays and a site exists. A town that would empty tries again the
    /// next day; a fruitless site search counts for the cooldown.
    /// </summary>
    private bool SendSettlers(Settlement parent, long now)
    {
        var settlers = PickSettlers(parent, now);
        if (settlers.Count == 0) return false;
        var moving = WithYoungChildren(settlers, parent, now);
        if (moving.Count >= parent.Members) return false;
        if (FindColonySite(parent) is not var (x, y))
        {
            parent.LastColonyTick = now;
            return false;
        }
        // Nothing from nothing: the settlers (children too) take their share of the stores, rounded down, so those who stay keep
        // at least their share a head (more food when the FoodPerSettler cap applies), and WoodCarried wood for a first house.
        long Share(long stock) => (long)((Int128)stock * moving.Count / parent.Members);
        long food = Math.Min((long)ColonyCfg.FoodPerSettler * moving.Count, Share(parent.Food)), wood = ColonyCfg.WoodCarried;
        long coins = Share(parent.Coins);
        var colony = CreateTown(ColonyName(parent), parent.Faction, x, y, now, coins: 0, crop: 0, parentId: parent.Id);
        var before = BuyerSignature(parent);
        parent.Food -= food;
        parent.Wood -= wood;
        parent.Coins -= coins;
        parent.LastColonyTick = now;
        InvalidateSettlementEconomy(parent, before);
        colony.Food = food;
        colony.Wood = wood;
        colony.Coins = coins;
        if (food > 0) Emit(new WorldEvent(0, now, EventKinds.ColonySupplied, 0, parent.Id, colony.Id, x, y, (int)ResourceKind.Food, food));
        if (wood > 0) Emit(new WorldEvent(0, now, EventKinds.ColonySupplied, 0, parent.Id, colony.Id, x, y, (int)ResourceKind.Wood, wood));
        long sequence = Emit(new WorldEvent(0, now, EventKinds.ColonyFounded, 0, parent.Id, colony.Id, x, y, moving.Count, coins), critical: true);
        milestones.Add(new WorldEvent(sequence, now, EventKinds.ColonyFounded, 0, parent.Id, colony.Id, x, y, moving.Count, coins));
        foreach (var e in moving) MoveTo(e, parent, colony, now);
        return true;
    }

    /// <summary>The settlers and their young children (R5's rule: with the mother, or with the father if she is not in the town).</summary>
    private List<EntityState> WithYoungChildren(List<EntityState> settlers, Settlement parent, long now)
    {
        var moving = new List<EntityState>();
        var taken = new HashSet<long>();
        foreach (var adult in settlers)
        {
            moving.Add(adult);
            taken.Add(adult.Id.Value);
            foreach (var child in entities)
                if (!taken.Contains(child.Id.Value) && CanEmigrate(child, parent, now) && !IsGrown(child, now)
                    && (child.MotherId == adult.Id.Value || (child.FatherId == adult.Id.Value && !IsMemberOf(child.MotherId, parent))))
                {
                    moving.Add(child);
                    taken.Add(child.Id.Value);
                }
        }
        return moving;
    }

    /// <summary>
    /// Unsettled grown members (homeless, or grown and still with a parent) who can leave and are neither pregnant nor old,
    /// paired female and male in id order, at most Couples pairs: the women, then the men. Empty when no pair exists.
    /// </summary>
    private List<EntityState> PickSettlers(Settlement s, long now)
    {
        var females = new List<EntityState>();
        var males = new List<EntityState>();
        foreach (var e in entities)
        {
            if (females.Count >= ColonyCfg.Couples && males.Count >= ColonyCfg.Couples) break;
            if (!CanEmigrate(e, s, now) || !IsGrown(e, now) || e.PregnantUntil != 0) continue;
            // The old stay: an old woman conceives no more, the old have at most a fifth of their lives left, and by id the
            // oldest would go first.
            if (StageOf(e, now) == LifeStage.Elder) continue;
            if (HouseOf(e) is { } home && !LivesWithParent(e, home)) continue; // settled in a home of their own
            if (e.Sex == Sex.Female && females.Count < ColonyCfg.Couples) females.Add(e);
            else if (e.Sex == Sex.Male && males.Count < ColonyCfg.Couples) males.Add(e);
        }
        int pairs = Math.Min(females.Count, males.Count);
        var settlers = new List<EntityState>(2 * pairs);
        settlers.AddRange(females.Take(pairs));
        settlers.AddRange(males.Take(pairs));
        return settlers;
    }

    /// <summary>
    /// The first good site on three square rings round the parent (Chebyshev 2R, 2R+R/2, 3R), nearest ring first, 16 a ring
    /// clockwise from north. One flood fill over the box of radius 3R+1 (cut to the map) marks what can be walked to from the
    /// centre; the first site passing every check must also pass the long-route path check the settlers' walk uses (at most
    /// SiteChecksPerDay of those). Null when there is none.
    /// </summary>
    private (int X, int Y)? FindColonySite(Settlement parent)
    {
        LastColonyFloodCells = LastColonyFloodBox = LastColonyCandidates = LastColonyPathChecks = LastColonySiteCells = 0;
        // Every ring point has a coordinate 2R or more from the parent's, so none is on the map when 2R reaches its longer side.
        if (2L * TownCfg.Radius >= Math.Max(options.MapWidth, options.MapHeight)) return null;
        int r = TownCfg.Radius, box = 3 * r + 1;
        int x0 = Math.Max(0, parent.X - box), y0 = Math.Max(0, parent.Y - box);
        int width = Math.Min(options.MapWidth - 1, parent.X + box) - x0 + 1, height = Math.Min(options.MapHeight - 1, parent.Y + box) - y0 + 1;
        var walkable = new bool[width * height];
        LastColonyFloodBox = walkable.Length;
        int Index(int x, int y) => (y - y0) * width + (x - x0);
        var queue = new Queue<int>();
        walkable[Index(parent.X, parent.Y)] = true;
        queue.Enqueue(Cell(parent.X, parent.Y));
        int flooded = 0;
        while (queue.Count > 0)
        {
            int cell = queue.Dequeue();
            flooded++;
            int cx = cell % options.MapWidth, cy = cell / options.MapWidth;
            foreach (var (dx, dy) in Neighbours)
            {
                int x = cx + dx, y = cy + dy;
                if (!InBounds(x, y) || Math.Max(Math.Abs(x - parent.X), Math.Abs(y - parent.Y)) > box) continue;
                int next = Cell(x, y);
                if (!TerrainRules.IsPassable(terrain[next]) || walkable[Index(x, y)]) continue;
                walkable[Index(x, y)] = true;
                queue.Enqueue(next);
            }
        }
        LastColonyFloodCells = flooded;
        int budget = (int)Math.Min(TradeCfg.RouteNodeBudget, MindCfg.PathNodeBudgetPerTick);
        foreach (int d in new[] { 2 * r, 2 * r + r / 2, 3 * r })
            foreach (var (dx, dy) in Ring(d))
            {
                // Once the path checks are spent no later site can be chosen: the search ends rather than check one for nothing.
                if (LastColonyPathChecks >= ColonyCfg.SiteChecksPerDay) return null;
                int x = parent.X + dx, y = parent.Y + dy;
                LastColonyCandidates++;
                if (!InBounds(x, y) || !walkable[Index(x, y)] || !IsColonySite(x, y)) continue;
                LastColonyPathChecks++;
                navigation ??= new Navigation(terrain.Length);
                if (navigation.FindPath(terrain, options.MapWidth, options.MapHeight, parent.X, parent.Y, x, y, budget, out _) is not null)
                    return (x, y);
            }
        return null;
    }

    /// <summary>16 points on the square ring at Chebyshev distance d, clockwise from north (y grows southward).</summary>
    private static IEnumerable<(int Dx, int Dy)> Ring(int d)
    {
        int h = d / 2;
        return [(0, -d), (h, -d), (d, -d), (d, -h), (d, 0), (d, h), (d, d), (h, d),
                (0, d), (-h, d), (-d, d), (-d, h), (-d, 0), (-d, -h), (-d, -d), (-h, -d)];
    }

    /// <summary>
    /// Grass two radii from every town (ruins too), with room for the farm plots and for the settlers' first house, and water
    /// and a tree within a walk. No town's centre, plot or house is on the site itself (centres are 2R away, plots within 3 of
    /// their centre, houses within the radius); FreePlotCells and IsHouseSite skip those already near it.
    /// </summary>
    private bool IsColonySite(int x, int y)
    {
        if (terrain[Cell(x, y)] != Terrain.Grass || !FarFromTowns(x, y)) return false;
        var plots = FreePlotCells(x, y);
        LastColonySiteCells += 49; // the 7 x 7 square FreePlotCells looks at
        if (plots.Count < TownCfg.FarmPlots) return false;
        var own = plots.Take(TownCfg.FarmPlots).ToHashSet();
        // A house site as FindHouseSite will look for one once the colony exists (not on its own plots), and one no other town
        // can ever take before the settlers build; water as drinkers find it (a tile beside a stocked water node); trees as
        // MKT's timber check does.
        int reach = ColonyHouseReach;
        return Walk(x, y, Math.Min(TownCfg.Radius, MindCfg.PerceptionRadius),
                c => !own.Contains(c) && Math.Max(Math.Abs(c % options.MapWidth - x), Math.Abs(c / options.MapWidth - y)) < reach
                    && IsHouseSite(x, y, c))
            && Walk(x, y, MindCfg.PerceptionRadius, c => CanConsumeAt(c, ResourceKind.Water))
            && Walk(x, y, MindCfg.PerceptionRadius, HasWood);
    }

    /// <summary>
    /// How close to a colony's centre its first house site must be so that no other town can ever take it: every other centre is
    /// 2R or more away, its houses stand within min(R, PerceptionRadius) of it and each keeps the tiles round it, and its plots
    /// (within 3) reach no further. Every house site in FindHouseSite's walk is that close when R > PerceptionRadius.
    /// </summary>
    private int ColonyHouseReach => 2 * TownCfg.Radius - Math.Min(TownCfg.Radius, MindCfg.PerceptionRadius) - 1;

    /// <summary>FirstWalkable for a site check, counting the cells it looks at.</summary>
    private bool Walk(int x, int y, int radius, Func<int, bool> goal) =>
        FirstWalkable(x, y, radius, c => { LastColonySiteCells++; return goal(c); }) >= 0;

    /// <summary>The root town's name and the next number of its line ("Ashford II"), cut to fit a god-founded name's length.</summary>
    private string ColonyName(Settlement parent)
    {
        var root = RootOf(parent);
        int line = settlements.Count(t => RootOf(t) == root); // the root and every colony descended from it
        string suffix = " " + Roman(line + 1);
        int keep = Math.Min(root.Name.Length, MaxTownNameChars - suffix.Length);
        if (keep > 0 && char.IsHighSurrogate(root.Name[keep - 1])) keep--;
        return root.Name[..keep].TrimEnd() + suffix;
    }

    private Settlement RootOf(Settlement s)
    {
        while (s.ParentId > 0) s = settlements[s.ParentId - 1];
        return s;
    }

    internal bool ScanPausedForTest(long id) => entities[FindLive(id)].Mind.ScanPhase != ScanPhase.None;

    internal void LookRoundInForTest(long id, int steps) => ScheduleThink(entities[FindLive(id)], tick + steps);

    internal long LastColonyTickForTest(int settlementId) => settlements[settlementId - 1].LastColonyTick;

    internal string ColonyNameForTest(int settlementId) => ColonyName(settlements[settlementId - 1]);

    internal static string RomanForTest(int n) => Roman(n);

    /// <summary>Sets a town's colony state (and founding tick) as a save would carry it, valid or not (for the load checks).</summary>
    internal void SetColonyStateForTest(int settlementId, int parentId, long lastColonyTick, long? foundedTick = null)
    {
        settlements[settlementId - 1].ParentId = parentId;
        settlements[settlementId - 1].LastColonyTick = lastColonyTick;
        if (foundedTick is { } founded) settlements[settlementId - 1].FoundedTick = founded;
    }

    /// <summary>A town alarm with no threat that lasts until the given tick (it is cleared then, as a lost threat is).</summary>
    internal void HoldAlarmForTest(int settlementId, long until)
    {
        var town = settlements[settlementId - 1];
        town.AlarmUntil = until;
        town.AlarmLastSeenTick = until;
    }

    private static string Roman(int n)
    {
        var text = new System.Text.StringBuilder();
        foreach (var (value, numeral) in new[] { (1000, "M"), (900, "CM"), (500, "D"), (400, "CD"), (100, "C"), (90, "XC"),
                     (50, "L"), (40, "XL"), (10, "X"), (9, "IX"), (5, "V"), (4, "IV"), (1, "I") })
            for (; n >= value; n -= value) text.Append(numeral);
        return text.ToString();
    }
}

