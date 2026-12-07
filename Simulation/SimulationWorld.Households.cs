namespace FantasyWorld.Simulation;

/// <summary>
/// R7 stores and households. A town stops harvesting once its store holds enough (crops stay in the field), and a parent takes
/// food to a hungry child of their own household: from what they already carry, or fetched from the store. Nothing here is saved:
/// the errand is the work goal plus the carried food, and the child is looked up again at each step.
/// </summary>
public sealed partial class SimulationWorld
{
    /// <summary>Enough food: past the level that allows trade, and FoodStockPerMember for everyone.</summary>
    private bool StoreIsFull(Settlement s) => TownCfg.FoodStockPerMember > 0
        && s.Food >= Math.Max((long)(TradeCfg.SurplusFactor + 1) * TownCfg.FoodTarget, (long)TownCfg.FoodStockPerMember * s.Members);

    /// <summary>A parent starts out before the child is hungry enough to set off alone.</summary>
    private long ChildFeedNeed => MindCfg.EatStartNeed * 3 / 4;

    /// <summary>
    /// The hungriest young child of this parent's household within <paramref name="reach"/> of (x, y), ties by lower id. The mother
    /// does the errand; the father only when she cannot.
    /// </summary>
    private EntityState? HungryChild(EntityState parent, int x, int y, int reach = -1)
    {
        if (!TownCfg.ParentsFeedChildren || HouseOf(parent) is not { } house) return null;
        if (reach < 0) reach = MindCfg.PerceptionRadius;
        long now = tick + 1, worst = 0;
        EntityState? found = null;
        foreach (long id in house.Residents)
        {
            if (FindLive(id) is not (int i and >= 0)) continue;
            var child = entities[i];
            if (child.LifeState != LifeStates.Alive || child.SettlementId != parent.SettlementId || IsGrown(child, now)) continue;
            if (child.MotherId != parent.Id.Value && !(child.FatherId == parent.Id.Value && !CanRunErrands(child.MotherId, parent.SettlementId))) continue;
            if (Math.Max(Math.Abs(child.X - x), Math.Abs(child.Y - y)) > reach) continue;
            if (reach == 1 && Math.Abs(child.X - x) + Math.Abs(child.Y - y) > 1) continue; // handing over needs to be beside the child
            long hunger = child.Vitals.At(now, options.Vitals).Hunger;
            if (hunger < ChildFeedNeed || hunger <= worst) continue;
            // No errand to a child that cannot be walked to: it would fail again and again and block all other work.
            if (reach != 1 && !CanWalk(x, y, c => Math.Abs(c % options.MapWidth - child.X) + Math.Abs(c / options.MapWidth - child.Y) <= 1)) continue;
            found = child;
            worst = hunger;
        }
        return found;
    }

    private bool CanRunErrands(long id, int settlementId) =>
        id > 0 && FindLive(id) is int i and >= 0 && entities[i] is { LifeState: LifeStates.Alive, OnTrip: false, PossessedBy: 0 } p
        && p.SettlementId == settlementId && p.Job != Job.Guard;

    private int UnitsToFill(long hunger)
    {
        var c = options.Vitals;
        return (int)Math.Min((hunger + c.FoodPerUnit - 1) / c.FoodPerUnit, c.MaxUnitsPerAct);
    }

    private void FetchForChild(EntityState e, Settlement s, long now)
    {
        if (HungryChild(e, s.X, s.Y) is not { } child) return;
        int units = (int)Math.Min(Math.Min(UnitsToFill(child.Vitals.At(now, options.Vitals).Hunger), TownCfg.CarryCapacity), s.Food);
        if (units <= 0) return;
        var before = BuyerSignature(s);
        s.Food -= units;
        InvalidateSettlementEconomy(s, before);
        Load(e, ResourceKind.Food, units);
        Emit(new WorldEvent(0, now, EventKinds.FoodFetched, 0, e.Id.Value, s.Id, s.X, s.Y, (int)ResourceKind.Food, units));
    }

    private void FeedChild(EntityState e, long now)
    {
        if (HungryChild(e, e.X, e.Y, 1) is not { } child) return; // it moved on; plan again
        var c = options.Vitals;
        var v = child.Vitals.At(now, c);
        int units = Math.Min(UnitsToFill(v.Hunger), e.CarryAmount);
        if (units <= 0) return;
        e.CarryAmount -= units;
        if (e.CarryAmount == 0) e.CarryKind = 0;
        child.Vitals = new VitalsAnchor(now, Math.Max(0, v.Hunger - units * c.FoodPerUnit), v.Thirst, v.Health);
        ScheduleDeath(child);
        Emit(new WorldEvent(0, now, EventKinds.ChildFed, 0, e.Id.Value, child.Id.Value, child.X, child.Y, (int)ResourceKind.Food, units));
    }
}
