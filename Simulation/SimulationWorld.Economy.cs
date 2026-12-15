namespace FantasyWorld.Simulation;

/// <summary>
/// R5 economy and migration. Everything is off by default (the realism preset turns it on): FoodSpoilPerMille is the share of
/// stored food lost each day, the price percents bound a town's price around TradeConfig's base, MigrateAfterLeanDays is how long
/// a store must stay short before hungry members leave (0 = never), and AbandonEmptyTowns turns a town that lost its last member
/// into ruins.
/// </summary>
public sealed record EconomyConfig(int FoodSpoilPerMille = 0, int PriceFloorPercent = 100, int PriceCeilingPercent = 100,
    int MigrateAfterLeanDays = 0, int MaxMigrantsPerDay = 3, bool AbandonEmptyTowns = false)
{
    public static EconomyConfig Default { get; } = new();
    public static EconomyConfig Realistic { get; } = new(FoodSpoilPerMille: 20, PriceFloorPercent: 50, PriceCeilingPercent: 300,
        MigrateAfterLeanDays: 2, AbandonEmptyTowns: true);

    internal void Validate()
    {
        ArgumentOutOfRangeException.ThrowIfNegative(FoodSpoilPerMille);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(FoodSpoilPerMille, 1000);
        ArgumentOutOfRangeException.ThrowIfLessThan(PriceFloorPercent, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(PriceFloorPercent, 100);
        ArgumentOutOfRangeException.ThrowIfLessThan(PriceCeilingPercent, 100);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(PriceCeilingPercent, 10_000);
        ArgumentOutOfRangeException.ThrowIfNegative(MigrateAfterLeanDays);
        ArgumentOutOfRangeException.ThrowIfLessThan(MaxMigrantsPerDay, 1);
    }

    internal void WriteCanonical(BinaryWriter w)
    {
        foreach (int v in new[] { FoodSpoilPerMille, PriceFloorPercent, PriceCeilingPercent, MigrateAfterLeanDays, MaxMigrantsPerDay })
            w.Write(v);
        w.Write(AbandonEmptyTowns);
    }
}

public sealed partial class SimulationWorld
{
    private EconomyConfig EconomyCfg => options.Economy;

    /// <summary>
    /// A town's price for a good: the base price scaled by target over stock, held between the floor and the ceiling. Derived from
    /// the stock, never saved.
    /// </summary>
    private long Price(Settlement s, ResourceKind kind)
    {
        long basePrice = TradeCfg.Price(kind);
        long stock = kind == ResourceKind.Wood ? s.Wood : s.Food;
        long target = Math.Max(1, kind == ResourceKind.Wood ? TownCfg.WoodTarget : TownCfg.FoodTarget);
        long floor = Math.Max(1, basePrice * EconomyCfg.PriceFloorPercent / 100);
        long ceiling = Math.Max(floor, basePrice * EconomyCfg.PriceCeilingPercent / 100);
        return Math.Clamp(basePrice * target / Math.Max(1, stock), floor, ceiling);
    }

    /// <summary>
    /// Once a day: stores spoil, towns with no trees in reach are marked (MKT), lean towns are counted and their hungry members
    /// may leave, then towns whose grounds are full may send settlers (COL).
    /// </summary>
    private void TickEconomy(long now)
    {
        foreach (var s in settlements) Spoil(s, now);
        if (TradeCfg.NeedTrade) foreach (var s in settlements) UpdateNoTimber(s); // MKT
        if (EconomyCfg.MigrateAfterLeanDays > 0)
            foreach (var s in settlements)
            {
                s.LeanDays = s.Members > 0 && s.Food < s.Members ? Math.Min(s.LeanDays + 1, EconomyCfg.MigrateAfterLeanDays) : 0;
                if (s.Members > 0 && s.LeanDays >= EconomyCfg.MigrateAfterLeanDays) Emigrate(s, now);
            }
        TickColonies(now); // COL
    }

    private void Spoil(Settlement s, long now)
    {
        if (EconomyCfg.FoodSpoilPerMille == 0) return;
        if (s.Food <= 0) { s.SpoilRemainder = 0; return; }
        // Split so that a huge store cannot overflow.
        long thousandths = s.Food % 1000 * EconomyCfg.FoodSpoilPerMille + s.SpoilRemainder;
        long lost = Math.Min(s.Food, s.Food / 1000 * EconomyCfg.FoodSpoilPerMille + thousandths / 1000);
        s.SpoilRemainder = (int)(thousandths % 1000);
        if (lost == 0) return;
        var before = BuyerSignature(s);
        s.Food -= lost;
        InvalidateSettlementEconomy(s, before);
        Emit(new WorldEvent(0, now, EventKinds.FoodSpoiled, 0, 0, s.Id, s.X, s.Y, (int)ResourceKind.Food, (int)Math.Min(lost, int.MaxValue)));
    }

    // ---- Migration -------------------------------------------------------------------------------

    /// <summary>
    /// Hungry grown members of a lean town move to a better-fed town of their faction that they can walk to, a few a day, by id.
    /// People on a trade trip, carrying goods or in a building shift finish that first, and with housing on a pregnant member
    /// stays until the birth. Young children go with their mother, or with their father if the mother is not in the town.
    /// </summary>
    private void Emigrate(Settlement from, long now)
    {
        List<Settlement>? targets = null;
        foreach (var t in settlements)
            if (t != from && !t.Abandoned && t.Faction == from.Faction && t.Members > 0 && t.Food >= 2L * (t.Members + 1)
                && (Int128)t.Food * (from.Members + 1) > (Int128)from.Food * (t.Members + 1))
                (targets ??= new()).Add(t);
        if (targets is null) return;
        // Best fed per head first, then the lower id.
        targets.Sort((a, b) =>
        {
            int byFood = ((Int128)b.Food * (a.Members + 1)).CompareTo((Int128)a.Food * (b.Members + 1));
            return byFood != 0 ? byFood : a.Id.CompareTo(b.Id);
        });
        int moved = 0, searches = 4 * EconomyCfg.MaxMigrantsPerDay; // way checks a town may spend in a day
        foreach (var e in entities)
        {
            if (moved >= EconomyCfg.MaxMigrantsPerDay || searches <= 0) break;
            if (!CanEmigrate(e, from, now) || (HousingOn && e.PregnantUntil != 0) || !IsGrown(e, now) || e.Vitals.At(now, options.Vitals).Hunger < MindCfg.EatStartNeed) continue;
            Settlement? to = null;
            foreach (var t in targets)
                if (searches-- > 0 && CanReach(e, t)) { to = t; break; }
            if (to is null) continue;
            moved++;
            MoveTo(e, from, to, now);
            foreach (var child in entities)
                if ((child.MotherId == e.Id.Value || (child.FatherId == e.Id.Value && !IsMemberOf(child.MotherId, from)))
                    && CanEmigrate(child, from, now) && !IsGrown(child, now))
                    MoveTo(child, from, to, now);
        }
        AbandonIfEmpty(from, now);
    }

    private static bool CanEmigrate(EntityState e, Settlement from, long now) =>
        e.LifeState == LifeStates.Alive && e.PossessedBy == 0 && e.SettlementId == from.Id && !e.OnTrip && e.TradePartner == 0 && e.CarryAmount == 0 && e.BuildSince == 0;

    private bool IsMemberOf(long id, Settlement s) =>
        id > 0 && FindLive(id) is int i and >= 0 && entities[i].LifeState == LifeStates.Alive && entities[i].SettlementId == s.Id;

    // The same node limit as the long walk that will take them there.
    private bool CanReach(EntityState e, Settlement town)
    {
        navigation ??= new Navigation(terrain.Length);
        return navigation.FindPath(terrain, options.MapWidth, options.MapHeight, e.X, e.Y, town.X, town.Y,
            (int)Math.Min(TradeCfg.RouteNodeBudget, MindCfg.PathNodeBudgetPerTick), out _) is not null;
    }

    private void MoveTo(EntityState e, Settlement from, Settlement to, long now)
    {
        // Whatever they were doing belonged to the old town, except the night's sleep: a sleeper sleeps on, and someone on the
        // way to bed goes to bed where they were going, beside those who sleep on, rather than walk to the new town alone in
        // the dark. Both set out on waking. (A way to bed still to be searched is searched for the new town: ProcessPaths.)
        // Whoever keeps their sleep drops a scan paused in the middle, as FinishAction does: what it passed over as their own
        // town's (its tamed wolf) is now another's. Its next tick starts a new one.
        if (e.Mind.Kind != ActionKind.Sleep) FinishAction(e, now);
        else ClearScanState(ref e.Mind);
        MoveInto(e, null);
        from.Members--;
        if (e.Job == Job.Guard) from.Guards--;
        e.Job = Job.None;
        e.WorkGoal = WorkGoal.None;
        e.SettlementId = to.Id;
        to.Members++;
        e.HomeX = to.X;
        e.HomeY = to.Y;
        perceptionVersion++;
        marketRevision++;
        settlementViews = null;
        Emit(new WorldEvent(0, now, EventKinds.Migrated, 0, e.Id.Value, to.Id, e.X, e.Y, from.Id));
    }

    internal void SetPregnantForTest(long id, long until) => entities[FindLive(id)].PregnantUntil = until;
    internal void SetFatherForTest(long id, long father) => entities[FindLive(id)].FatherId = father;

    // ---- Ruins -----------------------------------------------------------------------------------

    /// <summary>
    /// Called after a member dies or leaves. The town's tile, houses and stores stay; it takes no newcomers, trades nothing and
    /// grows no crops.
    /// </summary>
    private void AbandonIfEmpty(Settlement s, long now)
    {
        if (!EconomyCfg.AbandonEmptyTowns || s.Members != 0 || s.Abandoned) return;
        s.AbandonedTick = now;
        s.LeanDays = 0;
        s.HousingWanted = false;
        s.NoTimber = false;
        marketRevision++;
        settlementViews = null;
        long sequence = Emit(new WorldEvent(0, now, EventKinds.SettlementAbandoned, 0, 0, s.Id, s.X, s.Y), critical: true);
        milestones.Add(new WorldEvent(sequence, now, EventKinds.SettlementAbandoned, 0, 0, s.Id, s.X, s.Y));
    }
}
