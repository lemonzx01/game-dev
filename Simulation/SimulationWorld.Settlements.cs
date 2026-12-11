using System.Collections.Immutable;
using System.Text;

namespace FantasyWorld.Simulation;

/// <summary>Faction of a sapient species. Values are part of the hash schema. No faction is good or evil by rule.</summary>
public enum Faction { None = 0, Human = 1, Demon = 2 }

/// <summary>A member's current occupation, chosen from what the settlement needs.</summary>
public enum Job { None = 0, Farmer = 1, Gatherer = 2, Woodcutter = 3, Guard = 4, Trader = 5 }

/// <summary>What a Work action is doing; values are part of the hash schema.</summary>
public enum WorkGoal { None = 0, Deliver = 1, Harvest = 2, GatherFood = 3, GatherWood = 4, TradeLoad = 5, TradeTravel = 6, ReturnHome = 7, Build = 8, FetchForChild = 9, FeedChild = 10 }

/// <summary>Settlement tuning (ticks, units). Defaults are provisional.</summary>
public sealed record SettlementConfig(int Radius = 10, int FarmPlots = 6, int CropMax = 10, int CropGrowTicks = 150,
    int CarryCapacity = 4, int FoodTarget = 60, int WoodTarget = 30, int HarvestMinCrop = 3, int WorkScore = 150, int WorkCooldownTicks = 60,
    int HouseCost = 0, int HouseCapacity = 4, int HouseLabourTicks = 200, int HouseShiftTicks = 20, int BirthFoodReserve = 2, int ChildRadius = 4,
    int FoodStockPerMember = 0, bool ParentsFeedChildren = false)
{
    public static SettlementConfig Default { get; } = new();

    internal void Validate()
    {
        foreach (int v in new[] { Radius, CropMax, CropGrowTicks, CarryCapacity, HarvestMinCrop, WorkCooldownTicks })
            ArgumentOutOfRangeException.ThrowIfLessThan(v, 1);
        foreach (int v in new[] { FarmPlots, FoodTarget, WoodTarget, WorkScore })
            ArgumentOutOfRangeException.ThrowIfNegative(v);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(FarmPlots, 32);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(HarvestMinCrop, CropMax);
        // R3: HouseCost 0 turns houses off.
        ArgumentOutOfRangeException.ThrowIfNegative(HouseCost);
        ArgumentOutOfRangeException.ThrowIfNegative(BirthFoodReserve);
        ArgumentOutOfRangeException.ThrowIfNegative(FoodStockPerMember); // R7: 0 = harvest whatever is ripe
        foreach (int v in new[] { HouseLabourTicks, HouseShiftTicks, ChildRadius })
            ArgumentOutOfRangeException.ThrowIfLessThan(v, 1);
        ArgumentOutOfRangeException.ThrowIfLessThan(HouseCapacity, 3);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(HouseCapacity, 32);
    }

    internal void WriteCanonical(BinaryWriter w)
    {
        foreach (int v in new[] { Radius, FarmPlots, CropMax, CropGrowTicks, CarryCapacity, FoodTarget, WoodTarget, HarvestMinCrop, WorkScore, WorkCooldownTicks,
                     HouseCost, HouseCapacity, HouseLabourTicks, HouseShiftTicks, BirthFoodReserve, ChildRadius, FoodStockPerMember })
            w.Write(v);
        w.Write(ParentsFeedChildren);
    }
}

/// <summary>Read model for UIs. Population and job counts are live members.</summary>
public sealed record SettlementView(int Id, string Name, Faction Faction, int X, int Y, int Radius, long Food, long Wood,
    int Population, int Farmers, int Gatherers, int Woodcutters, int CropsReady, long FoundedTick,
    long Coins = 0, int Guards = 0, int TradersOut = 0, int Houses = 0, int Homeless = 0,
    long FoodPrice = 0, long WoodPrice = 0, bool Abandoned = false, int ParentId = 0);

internal sealed class FarmPlot
{
    public int Cell;
    public int Crop;
    public bool GrowScheduled;
}

internal sealed class Settlement
{
    public int Id;
    public string Name = "";
    public Faction Faction;
    public int X, Y;          // storage / town centre
    public long Food, Wood;   // storage stock, never negative
    public long Coins;        // treasury (T016): founding grant, then only trade payments
    public int Members, Guards, TradersOut;
    public int Books = 1;     // T017: each town keeps one book (Almanac) at its centre
    public long FoundedTick;
    public int LeanDays;            // R5: days in a row the store held less than one unit a member
    public int SpoilRemainder;      // R5: thousandths of a unit of food spoiled but not yet removed
    public long AbandonedTick;      // R5: when the last member left (0 = lived in)
    public bool Abandoned => AbandonedTick > 0;
    public bool HousingWanted;      // R3: unsettled adults at the last household pass
    public bool NoTimber;           // MKT (daily): no trees within reach of the centre; members do not go out for wood
    public int ParentId;            // COL: the town that sent the settlers (0 = founded by god command)
    public long LastColonyTick;     // COL: last colony sent or fruitless site search (0 = never)
    public readonly List<FarmPlot> Plots = new();
    public readonly SortedDictionary<int, long> BlockedBuyers = new(); // buyer settlement id -> cooldown until tick
    // R2 danger alarm state (persisted via WriteDanger/ReadDangerFrom; included in StateHash)
    public long AlarmUntil;
    public long AlarmThreatId;
    public int AlarmThreatX, AlarmThreatY;
    public long AlarmLastSeenTick;
    // Derived runtime cache (not saved or hashed): cleared whenever marketRevision or this town's trade state changes.
    internal long CachedDealRevision = -1;
    internal Settlement? CachedDealPartner;
    internal ResourceKind CachedDealKind;
    // Derived runtime cache (not saved or hashed): the last FindHouseSite answer, good while houseSiteRevision is the one it
    // was found at (-1: nothing kept yet, as in a town just founded or just loaded).
    internal long CachedSiteRevision = -1;
    internal int CachedSite;
}

/// <summary>God tool: found a settlement of a faction at a passable tile, at least two radii from any other settlement.</summary>
public sealed record FoundSettlementCommand(WorldId WorldId, long IssuerId, string Mode, int X, int Y, Faction Faction, string Name)
    : GameCommand(WorldId, IssuerId, Mode)
{
    public override CommandKind Kind => CommandKind.FoundSettlement;
}

/// <summary>
/// T015 settlements. Every unit of food and wood is traceable: wild nodes and crops → carried (Gathered/Harvested) →
/// storage (Deposited) → eaten from storage (EntityAte with Target = settlement id). A carrier that dies loses its load
/// through an explicit CarryLost event. Humans and demons follow exactly the same rules.
/// </summary>
public sealed partial class SimulationWorld
{
    private readonly List<Settlement> settlements = new(); // index = id − 1, never removed
    private IReadOnlyList<SettlementView>? settlementViews; // cached immutable read view for the last completed tick

    private SettlementConfig TownCfg => options.Settlements;

    private Settlement? SettlementOf(EntityState e) => e.SettlementId > 0 ? settlements[e.SettlementId - 1] : null;

    private Faction FactionOf(EntityState e) => SpeciesOf(e)?.Faction ?? Faction.None;

    // ---- Founding and membership ---------------------------------------------------------------

    private CommandReason Found(FoundSettlementCommand c, long now)
    {
        if (!TerrainRules.IsPassable(terrain[Cell(c.X, c.Y)])) return CommandReason.Impassable;
        if (!FarFromTowns(c.X, c.Y)) return CommandReason.TooClose;
        // A plot reaches three tiles from its centre, which is two radii out when the radius is 1: no town on a farm plot.
        if (PlotAt(Cell(c.X, c.Y)) is not null) return CommandReason.Occupied;
        CreateTown(c.Name, c.Faction, c.X, c.Y, now, TradeCfg.StartingCoins, TownCfg.CropMax / 2, parentId: 0);
        return CommandReason.None;
    }

    /// <summary>At least two radii (Chebyshev) from every settlement, ruins included.</summary>
    private bool FarFromTowns(int x, int y)
    {
        foreach (var s in settlements)
            if (Math.Max(Math.Abs(s.X - x), Math.Abs(s.Y - y)) < 2 * TownCfg.Radius) return false;
        return true;
    }

    /// <summary>
    /// Farm plot tiles for a centre: grass within 3 (Manhattan) but not the centre, no food or wood node, no plot or house and no
    /// town's centre (ruins too: at radius 1 a town two tiles away is in reach, and a plot on its centre made the save unreadable);
    /// nearest first, then by cell.
    /// </summary>
    private List<int> FreePlotCells(int x0, int y0)
    {
        var candidates = new List<(int Distance, int Cell)>();
        for (int dy = -3; dy <= 3; dy++)
            for (int dx = -3; dx <= 3; dx++)
            {
                int distance = Math.Abs(dx) + Math.Abs(dy);
                int x = x0 + dx, y = y0 + dy;
                if (distance == 0 || distance > 3 || !InBounds(x, y) || terrain[Cell(x, y)] != Terrain.Grass) continue;
                int cell = Cell(x, y);
                if (resources.Find(cell, ResourceKind.Food) >= 0 || resources.Find(cell, ResourceKind.Wood) >= 0) continue;
                if (PlotAt(cell) is not null || HouseOnCell(cell) is not null || settlements.Any(t => t.X == x && t.Y == y)) continue;
                candidates.Add((distance, cell));
            }
        return candidates.OrderBy(p => p.Distance).ThenBy(p => p.Cell).Select(p => p.Cell).ToList();
    }

    /// <summary>
    /// A new town with its farm plots (crops at <paramref name="crop"/>); emits SettlementFounded. The name is kept as a save
    /// reads it back (UTF-8: a lone surrogate becomes U+FFFD), so a reloaded world names its colonies the same.
    /// </summary>
    private Settlement CreateTown(string name, Faction faction, int x, int y, long now, long coins, int crop, int parentId)
    {
        name = System.Text.Encoding.UTF8.GetString(System.Text.Encoding.UTF8.GetBytes(name));
        var town = new Settlement { Id = settlements.Count + 1, Name = name, Faction = faction, X = x, Y = y, FoundedTick = now, Coins = coins, ParentId = parentId };
        foreach (int cell in FreePlotCells(x, y).Take(TownCfg.FarmPlots))
            town.Plots.Add(new FarmPlot { Cell = cell, Crop = crop });
        settlements.Add(town);
        houseSiteRevision++; // its plots take tiles another town may have counted as house sites
        marketRevision++;
        settlementViews = null;
        for (int i = 0; i < town.Plots.Count; i++) ScheduleCrop(town, i, now);
        Emit(new WorldEvent(0, now, EventKinds.SettlementFounded, 0, 0, town.Id, x, y, (int)faction, town.Plots.Count));
        return town;
    }

    /// <summary>A sapient newcomer joins the nearest settlement of its faction within two radii (ties: lower id).</summary>
    private void JoinSettlement(EntityState e, int born = 0)
    {
        var faction = FactionOf(e);
        if (faction == Faction.None) return;
        // R3: a child belongs to the mother's town, wherever it was born.
        Settlement? best = born > 0 && settlements[born - 1] is { Abandoned: false } mothers && mothers.Faction == faction ? mothers : null;
        int bestDistance = int.MaxValue;
        if (best is null) foreach (var s in settlements)
        {
            if (s.Faction != faction || s.Abandoned) continue;
            int d = Math.Max(Math.Abs(s.X - e.X), Math.Abs(s.Y - e.Y));
            if (d <= 2 * TownCfg.Radius && d < bestDistance) { best = s; bestDistance = d; }
        }
        if (best is null) return;
        e.SettlementId = best.Id;
        best.Members++;
        if (TradeCfg.NeedTrade) marketRevision++; // MKT: food need follows the member count
        e.HomeX = best.X;
        e.HomeY = best.Y;
    }

    // ---- Crops ---------------------------------------------------------------------------------

    private (Settlement Town, int Index)? PlotAt(int cell)
    {
        foreach (var s in settlements)
            for (int i = 0; i < s.Plots.Count; i++)
                if (s.Plots[i].Cell == cell) return (s, i);
        return null;
    }

    private void ScheduleCrop(Settlement s, int index, long now)
    {
        var plot = s.Plots[index];
        if (plot.GrowScheduled || plot.Crop >= TownCfg.CropMax || s.Abandoned) return;
        plot.GrowScheduled = true;
        var (interval, _) = CropGrowth(plot.Cell, now);
        scheduler.Schedule(now + interval, 10, 0, new WorkItem(WorkKind.CropGrow, s.Id, index), isRequired: true);
    }

    // Seasonal like wild plants (T012): base interval × 100 / growth %, dormant in winter or on cold tiles.
    private (long Interval, bool Grows) CropGrowth(int cell, long now)
    {
        int percent = WeatherGrowth(options.Climate.GrowthPercent(WorldTime.From(now, options.Calendar).Season), now);
        if (percent == 0 || GroundTemperatureAt(cell, now) < options.Climate.MinGrowthTemperature) return (TownCfg.CropGrowTicks, false);
        return (Math.Max(1, (long)TownCfg.CropGrowTicks * 100 / percent), true);
    }

    private void RunCropGrow(WorkItem item, long now)
    {
        var s = settlements[(int)item.Subject - 1];
        var plot = s.Plots[(int)item.Token];
        plot.GrowScheduled = false;
        if (s.Abandoned) return; // R5: nobody tends a ruin
        if (CropGrowth(plot.Cell, now).Grows) plot.Crop = Math.Min(TownCfg.CropMax, plot.Crop + 1);
        ScheduleCrop(s, (int)item.Token, now);
    }

    // ---- Work ----------------------------------------------------------------------------------

    /// <summary>
    /// RD (Body on): urgency for a town member away from the town centre to walk back to it because its water or food search
    /// found nothing within perception (towns are founded by water and keep food in store). The gate is distance from the
    /// centre, not the grounds: water search reaches 8 tiles but the grounds reach 10, and members died of thirst inside them.
    /// Kept while already heading home and still in need. Traders on a trip are left to the trade rules. 0 when not applicable.
    /// </summary>
    private int HomeForNeedsScore(EntityState e, long thirst, long hunger, ActionKind current, long now)
    {
        if (!BodyCfg.Enabled || e.OnTrip || e.TradePartner != 0 || SettlementOf(e) is not { } home) return 0;
        if (Math.Max(Math.Abs(e.X - home.X), Math.Abs(e.Y - home.Y)) <= AtTownCentre) return 0;
        bool goingHome = current == ActionKind.Work && e.WorkGoal == WorkGoal.ReturnHome;
        int score = 0;
        if (thirst >= MindCfg.DrinkStartNeed && (e.Mind.NoWaterUntil > now || goingHome)) score = (int)(thirst * 12 / 10_000);
        if (hunger >= MindCfg.EatStartNeed && (e.Mind.NoFoodUntil > now || goingHome)) score = Math.Max(score, (int)(hunger / 1_000));
        return score;
    }

    private const int AtTownCentre = 1;

    /// <summary>What the settlement needs from this member now (deterministic priority), or None.</summary>
    private WorkGoal PlanWork(EntityState e)
    {
        if (SettlementOf(e) is not { } s || StageOf(e, tick + 1) == LifeStage.Juvenile || e.Job == Job.Guard) return WorkGoal.None;
        int far = Math.Max(Math.Abs(e.X - s.X), Math.Abs(e.Y - s.Y));
        if (e.CarryAmount > 0 && e.TradePartner == 0 && !e.OnTrip && e.CarryKind == ResourceKind.Food && HungryChild(e, e.X, e.Y) is not null)
            return WorkGoal.FeedChild; // R7: food in hand goes to a hungry child first
        if (e.CarryAmount > 0)
            return e.TradePartner != 0 ? WorkGoal.TradeTravel : (e.OnTrip || far > MindCfg.PerceptionRadius) ? WorkGoal.ReturnHome : WorkGoal.Deliver;
        if (e.OnTrip || far > TownCfg.Radius) return WorkGoal.ReturnHome;
        if (s.Food > 0 && HungryChild(e, s.X, s.Y) is not null) // R7; a store the short search cannot reach: walk home first
            return CanWalk(e.X, e.Y, c => c == Cell(s.X, s.Y)) ? WorkGoal.FetchForChild : WorkGoal.ReturnHome;
        if (HousingGoal(e, s) is not WorkGoal.None and var housing) return housing;
        if (!StoreIsFull(s))
            foreach (var p in s.Plots)
                if (p.Crop >= TownCfg.HarvestMinCrop) return WorkGoal.Harvest;
        if (s.Food < TownCfg.FoodTarget) return WorkGoal.GatherFood;
        // MKT: a town with no trees in reach does not keep sending members after wood (it buys wood and can still export food).
        if (s.Wood < TownCfg.WoodTarget && !(TradeCfg.NeedTrade && s.NoTimber)) return WorkGoal.GatherWood;
        if (TradeDeal(s) is not null) return WorkGoal.TradeLoad;
        if (CutForSale(e, s)) return WorkGoal.GatherWood; // MKT
        return WorkGoal.None;
    }

    private bool IsWorkGoal(EntityState e, int cell)
    {
        var s = SettlementOf(e)!;
        switch (e.WorkGoal)
        {
            case WorkGoal.Deliver:
                return cell == Cell(s.X, s.Y);
            case WorkGoal.Harvest:
                foreach (var p in s.Plots)
                    if (p.Cell == cell && p.Crop >= TownCfg.HarvestMinCrop) return true;
                return false;
            case WorkGoal.GatherFood:
                return CanConsumeAt(cell, ResourceKind.Food) && PlotAt(cell) is null;
            case WorkGoal.GatherWood:
                int n = resources.Find(cell, ResourceKind.Wood);
                return n >= 0 && resources[n].Amount > 0;
            case WorkGoal.TradeLoad:
            case WorkGoal.ReturnHome:
            case WorkGoal.FetchForChild:
                return cell == Cell(s.X, s.Y);
            case WorkGoal.FeedChild:
                return HungryChild(e, cell % options.MapWidth, cell / options.MapWidth, 1) is not null;
            case WorkGoal.Build:
                return UnfinishedHouse(s.Id) is { } site && site.Cell == cell;
            case WorkGoal.TradeTravel:
                var partner = settlements[e.TradePartner - 1];
                return cell == Cell(partner.X, partner.Y);
            default:
                return false;
        }
    }

    /// <summary>Arrived at the work tile: deliver, harvest or gather. Stock only moves, never appears.</summary>
    private void DoWork(EntityState e, long now)
    {
        var s = SettlementOf(e);
        if (s is null) return;
        int cell = Cell(e.X, e.Y), capacity = TownCfg.CarryCapacity;
        switch (e.WorkGoal)
        {
            case WorkGoal.Deliver when cell == Cell(s.X, s.Y) && e.CarryAmount > 0:
                var beforeDeliver = BuyerSignature(s);
                if (e.CarryKind == ResourceKind.Food) s.Food += e.CarryAmount; else s.Wood += e.CarryAmount;
                InvalidateSettlementEconomy(s, beforeDeliver);
                Emit(new WorldEvent(0, now, EventKinds.Deposited, 0, e.Id.Value, s.Id, s.X, s.Y, (int)e.CarryKind, e.CarryAmount));
                e.CarryAmount = 0;
                e.CarryKind = 0;
                break;
            case WorkGoal.Harvest:
                if (PlotAt(cell) is not { } hit || hit.Town != s || s.Plots[hit.Index].Crop <= 0) break;
                var plot = s.Plots[hit.Index];
                int crop = (int)Math.Min(plot.Crop, (long)capacity + Level(e, Skill.Farming) / 2); // skilled farmers bring more
                if (crop <= 0) break;
                plot.Crop -= crop;
                Load(e, ResourceKind.Food, crop);
                ScheduleCrop(s, hit.Index, now);
                Emit(new WorldEvent(0, now, EventKinds.Harvested, 0, e.Id.Value, s.Id, e.X, e.Y, (int)ResourceKind.Food, crop));
                GainXp(e, Skill.Farming, (long)crop * SkillCfg.XpPerHarvestUnit, now);
                break;
            case WorkGoal.FetchForChild when cell == Cell(s.X, s.Y) && e.CarryAmount == 0:
                FetchForChild(e, s, now);
                break;
            case WorkGoal.FeedChild when e.CarryAmount > 0 && e.CarryKind == ResourceKind.Food:
                FeedChild(e, now);
                break;
            case WorkGoal.TradeLoad:
                LoadTrade(e, s, now);
                break;
            case WorkGoal.TradeTravel when e.TradePartner != 0:
                SellTrade(e, s, now);
                break;
            case WorkGoal.ReturnHome:
                EndTrip(e, s, now);
                if (BodyCfg.Enabled) e.Mind.NoWaterUntil = e.Mind.NoFoodUntil = 0; // RD: home again, look for water and food at once
                break;
            case WorkGoal.GatherFood:
            case WorkGoal.GatherWood:
                var kind = e.WorkGoal == WorkGoal.GatherFood ? ResourceKind.Food : ResourceKind.Wood;
                int node = resources.Find(cell, kind);
                if (node < 0 || resources[node].Amount <= 0) break;
                ref var stock = ref resources[node];
                var skill = kind == ResourceKind.Food ? Skill.Foraging : Skill.Woodcutting;
                int take = (int)Math.Min(stock.Amount, (long)capacity + Level(e, skill) / 2);
                if (take <= 0) break;
                stock.Amount -= take;
                Load(e, kind, take);
                ScheduleRegrowth(node, now);
                Emit(new WorldEvent(0, now, EventKinds.Gathered, 0, e.Id.Value, s.Id, e.X, e.Y, (int)kind, take));
                GainXp(e, skill, (long)take * SkillCfg.XpPerGatherUnit, now);
                break;
        }
    }

    private static void Load(EntityState e, ResourceKind kind, int amount)
    {
        e.CarryKind = kind;
        e.CarryAmount = amount;
    }

    /// <summary>A member at the town centre eats from storage (Target = settlement id marks storage meals).</summary>
    private bool EatFromStorage(EntityState e, long now)
    {
        if (SettlementOf(e) is not { } s || e.X != s.X || e.Y != s.Y || s.Food <= 0) return false;
        var c = options.Vitals;
        var v = e.Vitals.At(now, c);
        if (v.Hunger == 0) return false;
        int units = (int)Math.Min(Math.Min((v.Hunger + c.FoodPerUnit - 1) / c.FoodPerUnit, c.MaxUnitsPerAct), s.Food);
        var beforeEat = BuyerSignature(s);
        s.Food -= units;
        InvalidateSettlementEconomy(s, beforeEat);
        e.Vitals = new VitalsAnchor(now, Math.Max(0, v.Hunger - units * c.FoodPerUnit), v.Thirst, v.Health);
        ScheduleDeath(e);
        Emit(new WorldEvent(0, now, EventKinds.EntityAte, 0, e.Id.Value, s.Id, s.X, s.Y, (int)ResourceKind.Food, units));
        return true;
    }

    /// <summary>Death while carrying: the load is lost through an explicit sink event.</summary>
    private void DropCarry(EntityState e, long now)
    {
        if (e.CarryAmount <= 0) return;
        Emit(new WorldEvent(0, now, EventKinds.CarryLost, 0, e.Id.Value, e.SettlementId, e.X, e.Y, (int)e.CarryKind, e.CarryAmount));
        e.CarryAmount = 0;
        e.CarryKind = 0;
    }

    private static Job JobFor(WorkGoal goal, Job current) => goal switch
    {
        WorkGoal.Harvest => Job.Farmer,
        WorkGoal.GatherFood => Job.Gatherer,
        WorkGoal.GatherWood or WorkGoal.Build => Job.Woodcutter,
        WorkGoal.TradeLoad or WorkGoal.TradeTravel => Job.Trader,
        _ => current, // delivering or returning keeps the job that produced the trip
    };

    // ---- Canonical encoding, reads -------------------------------------------------------------

    private void WriteSettlements(BinaryWriter w)
    {
        w.Write((uint)settlements.Count);
        foreach (var s in settlements)
        {
            w.Write(s.Id);
            byte[] name = Encoding.UTF8.GetBytes(s.Name);
            w.Write((uint)name.Length);
            w.Write(name);
            w.Write((int)s.Faction);
            w.Write(s.X); w.Write(s.Y);
            w.Write(s.Food); w.Write(s.Wood);
            w.Write(s.FoundedTick);
            w.Write(s.Coins); w.Write(s.Members); w.Write(s.Guards); w.Write(s.TradersOut); w.Write(s.Books);
            w.Write(s.LeanDays); w.Write(s.SpoilRemainder); w.Write(s.AbandonedTick);
            w.Write(s.NoTimber);
            w.Write(s.ParentId); w.Write(s.LastColonyTick); // COL (schema 33)
            w.Write((uint)s.Plots.Count);
            foreach (var p in s.Plots) { w.Write(p.Cell); w.Write(p.Crop); w.Write(p.GrowScheduled); }
            w.Write((uint)s.BlockedBuyers.Count);
            foreach (var (partner, until) in s.BlockedBuyers) { w.Write(partner); w.Write(until); }
        }
    }

    private void ReadSettlements(BinaryReader r, Func<BinaryReader, int, int> count)
    {
        int n = count(r, 100_000);
        var seenPlotCells = new HashSet<int>();
        var centreCells = new HashSet<int>();
        for (int i = 0; i < n; i++)
        {
            var s = new Settlement { Id = r.ReadInt32() };
            uint rawNameLength = r.ReadUInt32();
            if (rawNameLength is < 1u or > 128u) throw new InvalidDataException("Settlement name length invalid.");
            int nameLength = (int)rawNameLength;
            s.Name = Encoding.UTF8.GetString(r.ReadBytes(nameLength));
            s.Faction = (Faction)r.ReadInt32();
            s.X = r.ReadInt32(); s.Y = r.ReadInt32();
            s.Food = r.ReadInt64(); s.Wood = r.ReadInt64();
            s.FoundedTick = r.ReadInt64();
            s.Coins = r.ReadInt64(); s.Members = r.ReadInt32(); s.Guards = r.ReadInt32(); s.TradersOut = r.ReadInt32(); s.Books = r.ReadInt32();
            if (s.Coins < 0 || s.Members < 0 || s.Guards < 0 || s.TradersOut < 0 || s.Books is < 0 or > 1000)
                throw new InvalidDataException("Settlement counters invalid.");
            s.LeanDays = r.ReadInt32(); s.SpoilRemainder = r.ReadInt32(); s.AbandonedTick = r.ReadInt64();
            s.NoTimber = r.ReadBoolean();
            if (s.LeanDays < 0 || s.SpoilRemainder is < 0 or > 999 || s.AbandonedTick < 0 || s.AbandonedTick > tick
                || (s.Abandoned && s.Members != 0) || (s.NoTimber && (!TradeCfg.NeedTrade || s.Abandoned)))
                throw new InvalidDataException("Settlement economy state invalid.");
            s.ParentId = r.ReadInt32(); s.LastColonyTick = r.ReadInt64();
            if (s.ParentId < 0 || s.ParentId > i || s.LastColonyTick < 0 || s.LastColonyTick > tick
                || ((s.ParentId > 0 || s.LastColonyTick > 0) && !ColonyCfg.Enabled)
                || (s.ParentId > 0 && settlements[s.ParentId - 1].Faction != s.Faction))
                throw new InvalidDataException("Settlement colony state invalid.");
            // The order of things. A town is founded in a tick that has been (the first is tick 1) and tries for a colony only
            // after its cooldown, so later than that. A colony is founded by a try of its parent: the parent is the older
            // town, its last try is that one or a later one, and it was no ruin before that tick, since a ruin sends no
            // settlers and is never lived in again. A parent that empties in the founding tick itself is allowed: a test
            // that kills its last people between ticks stamps the tick just completed.
            var parent = s.ParentId > 0 ? settlements[s.ParentId - 1] : null;
            if (s.FoundedTick < 1 || s.FoundedTick > tick || (s.LastColonyTick > 0 && s.LastColonyTick <= s.FoundedTick)
                || (parent is not null && (parent.FoundedTick >= s.FoundedTick || parent.LastColonyTick < s.FoundedTick
                    || (parent.Abandoned && parent.AbandonedTick < s.FoundedTick))))
                throw new InvalidDataException("Settlement colony state invalid.");
            if (s.Id != i + 1 || s.Faction is not (Faction.Human or Faction.Demon) || !InBounds(s.X, s.Y)
                || !TerrainRules.IsPassable(terrain[Cell(s.X, s.Y)]) || s.Food < 0 || s.Wood < 0)
                throw new InvalidDataException("Settlement invalid.");
            int centreCell = Cell(s.X, s.Y);
            if (!centreCells.Add(centreCell) || seenPlotCells.Contains(centreCell))
                throw new InvalidDataException("Settlement centre overlaps another settlement or plot.");
            int plots = count(r, 32);
            for (int k = 0; k < plots; k++)
            {
                var p = new FarmPlot { Cell = r.ReadInt32(), Crop = r.ReadInt32(), GrowScheduled = r.ReadBoolean() };
                if (p.Cell < 0 || p.Cell >= terrain.Length || terrain[p.Cell] != Terrain.Grass
                    || p.Crop < 0 || p.Crop > TownCfg.CropMax || (p.GrowScheduled && p.Crop >= TownCfg.CropMax))
                    throw new InvalidDataException("Farm plot invalid.");
                if (centreCells.Contains(p.Cell) || !seenPlotCells.Add(p.Cell))
                    throw new InvalidDataException("Farm plot overlaps centre or another plot.");
                s.Plots.Add(p);
            }
            uint blockedCount = r.ReadUInt32();
            if (blockedCount > (uint)n) throw new InvalidDataException("Blocked buyers count invalid.");
            int lastPartner = 0;
            for (int k = 0; k < (int)blockedCount; k++)
            {
                int partner = r.ReadInt32();
                long until = r.ReadInt64();
                if (partner <= lastPartner || partner > n || partner == s.Id || until <= tick)
                    throw new InvalidDataException("Blocked buyer entry invalid.");
                s.BlockedBuyers.Add(partner, until);
                lastPartner = partner;
            }
            settlements.Add(s);
        }
    }

    internal int SettlementAggregationCount { get; private set; }
    internal long SettlementAggregationEntityScans { get; private set; }

    public IReadOnlyList<SettlementView> ReadSettlements()
    {
        CheckAccess();
        if (settlementViews is not null) return settlementViews;
        SettlementAggregationCount++;
        if (settlements.Count == 0) return settlementViews = ImmutableArray<SettlementView>.Empty;
        var pop = new int[settlements.Count];
        var farmers = new int[settlements.Count];
        var gatherers = new int[settlements.Count];
        var woodcutters = new int[settlements.Count];
        var homeless = new int[settlements.Count];
        SettlementAggregationEntityScans += entities.Count;
        foreach (var e in entities)
        {
            if (e.LifeState != LifeStates.Alive || e.SettlementId <= 0) continue;
            int idx = e.SettlementId - 1;
            pop[idx]++;
            if (HousingOn && e.HouseId == 0) homeless[idx]++;
            switch (e.Job)
            {
                case Job.Farmer: farmers[idx]++; break;
                case Job.Gatherer: gatherers[idx]++; break;
                case Job.Woodcutter: woodcutters[idx]++; break;
            }
        }
        var views = ImmutableArray.CreateBuilder<SettlementView>(settlements.Count);
        for (int i = 0; i < settlements.Count; i++)
        {
            var s = settlements[i];
            int ready = 0;
            foreach (var p in s.Plots) if (p.Crop >= TownCfg.HarvestMinCrop) ready++;
            views.Add(new SettlementView(s.Id, s.Name, s.Faction, s.X, s.Y, TownCfg.Radius, s.Food, s.Wood,
                pop[i], farmers[i], gatherers[i], woodcutters[i], ready, s.FoundedTick, s.Coins, s.Guards, s.TradersOut,
                houses.Count(h => h.SettlementId == s.Id && IsBuilt(h)), homeless[i],
                Price(s, ResourceKind.Food), Price(s, ResourceKind.Wood), s.Abandoned, s.ParentId));
        }
        return settlementViews = views.MoveToImmutable();
    }

    /// <summary>Farm plot cells and crop levels of a settlement (for renderers and tests).</summary>
    public IReadOnlyList<(int X, int Y, int Crop)> ReadFarmPlots(int settlementId)
    {
        CheckAccess();
        if (settlementId < 1 || settlementId > settlements.Count) return [];
        return settlements[settlementId - 1].Plots.Select(p => (p.Cell % options.MapWidth, p.Cell / options.MapWidth, p.Crop)).ToList();
    }
}
