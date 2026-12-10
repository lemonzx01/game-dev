namespace FantasyWorld.Simulation;

/// <summary>Trade and guard tuning (units, coins, ticks). Defaults are provisional.</summary>
public sealed record TradeConfig(int StartingCoins = 100, int FoodPrice = 2, int WoodPrice = 3, int LoadUnits = 8,
    int SurplusFactor = 2, int MaxTradersOut = 1, int RouteSearchesPerTick = 2,
    int MembersPerGuard = 8, long GuardDamage = 350_000, int DefendScore = 4000,
    int RouteNodeBudget = 2000, int UnreachableCooldownTicks = 300,
    bool NeedTrade = false, int FoodBuyPerMember = 0, int FoodKeepPerMember = 0, int CutForSaleEvery = 0)
{
    public static TradeConfig Default { get; } = new();

    internal void Validate()
    {
        foreach (int v in new[] { FoodPrice, WoodPrice, LoadUnits, SurplusFactor, MaxTradersOut, RouteSearchesPerTick, MembersPerGuard, DefendScore, RouteNodeBudget, UnreachableCooldownTicks })
            ArgumentOutOfRangeException.ThrowIfLessThan(v, 1);
        ArgumentOutOfRangeException.ThrowIfNegative(StartingCoins);
        ArgumentOutOfRangeException.ThrowIfLessThan(GuardDamage, 1);
        ArgumentOutOfRangeException.ThrowIfNegative(FoodBuyPerMember);
        ArgumentOutOfRangeException.ThrowIfNegative(FoodKeepPerMember);
        ArgumentOutOfRangeException.ThrowIfNegative(CutForSaleEvery);
        if (NeedTrade)
        {
            // MKT: a town buys below FoodBuyPerMember a member and sells only above FoodKeepPerMember, so no town both buys and sells.
            ArgumentOutOfRangeException.ThrowIfLessThan(FoodBuyPerMember, 1);
            ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(FoodKeepPerMember, FoodBuyPerMember);
        }
    }

    internal void WriteCanonical(BinaryWriter w)
    {
        foreach (long v in new long[] { StartingCoins, FoodPrice, WoodPrice, LoadUnits, SurplusFactor, MaxTradersOut, RouteSearchesPerTick, MembersPerGuard, GuardDamage, DefendScore, RouteNodeBudget, UnreachableCooldownTicks,
                     FoodBuyPerMember, FoodKeepPerMember, CutForSaleEvery })
            w.Write(v);
        w.Write(NeedTrade);
    }

    /// <summary>The base price; a town's own price follows its stock (EconomyConfig, R5).</summary>
    internal int Price(ResourceKind kind) => kind == ResourceKind.Wood ? WoodPrice : FoodPrice;
}

/// <summary>
/// T016 trade and guards.
/// Trade: a settlement with a surplus (≥ SurplusFactor × target) sends one trader with up to LoadUnits of the good to the
/// nearest other settlement that needs it and can pay. MKT (NeedTrade, the realism preset): need follows each town instead of the
/// fixed targets. A town buys food below FoodBuyPerMember a member and sells it only above FoodKeepPerMember a member (and
/// LoadUnits more); it buys wood below WoodTarget, as before, and sells wood once it has a load above max(WoodTarget,
/// HouseCost) instead of twice the target; a load never exceeds the buyer's shortfall. While a town with no trees in reach wants
/// wood, members of a town with trees in reach cut a little extra to sell it (CutForSaleEvery). A town with no trees in reach (NoTimber, daily)
/// stops sending members out for wood: it buys what it needs and can still export food. On arrival the buyer's storage gains exactly the units sold and
/// pays price × units, which the seller's settlement receives; unsold units are carried home and deposited. Coins only
/// move between settlements (the founding grant is the God-given start). Events: TradeLoaded, TradeSold, TradePaid.
/// Guards: one per MembersPerGuard members (at least one). A guard sees threats (species its people fear) inside the town
/// radius, defends instead of fleeing, and kills with GuardDamage (DeathCause.Combat).
/// </summary>
public sealed partial class SimulationWorld
{
    private TradeConfig TradeCfg => options.Trade;
    private int routeSearchesLeft;
    private long marketRevision = 1;
    private long buyersCacheRevision = -1;
    private readonly List<Settlement> foodBuyers = new();
    private readonly List<Settlement> woodBuyers = new();
    private long inboundRevision = -1;
    private long[] inboundFood = [], inboundWood = [];

    // ---- Trade planning ------------------------------------------------------------------------

    internal long TradeDealScans { get; private set; }

    /// <summary>
    /// What cached trade plans read from a town: whether it needs each good, can pay for it, and (K40) whether goods on the road
    /// already cover the need. A change to any of it moves the market revision, so cached deals never act on a stale view.
    /// </summary>
    private (bool NeedFood, bool NeedWood, bool CanPayFood, bool CanPayWood, bool FoodCovered, bool WoodCovered) BuyerSignature(Settlement s) =>
        (s.Food < BuyLevel(s, ResourceKind.Food), s.Wood < BuyLevel(s, ResourceKind.Wood),
         s.Coins >= Price(s, ResourceKind.Food), s.Coins >= Price(s, ResourceKind.Wood),
         Covered(s, ResourceKind.Food), Covered(s, ResourceKind.Wood));

    private static long Stock(Settlement s, ResourceKind kind) => kind == ResourceKind.Wood ? s.Wood : s.Food;

    /// <summary>
    /// K40, need-driven trade: the goods on the road to a town already bring it up to its buy level, so no seller sends it more.
    /// With nothing on the road it is simply "does not need it".
    /// </summary>
    private bool Covered(Settlement p, ResourceKind kind) => TradeCfg.NeedTrade && Stock(p, kind) + Inbound(p, kind) >= BuyLevel(p, kind);

    /// <summary>
    /// K40: goods booked for a town and still on the road (a living trader with this partner and cargo, not held by a player, who
    /// may never deliver it). Derived from the traders and never saved; recounted when the market revision moves, which every
    /// booking, sale, failed trip, death of a member, possession and release of a trader bumps (NeedTrade).
    /// </summary>
    private long Inbound(Settlement p, ResourceKind kind)
    {
        if (inboundRevision != marketRevision)
        {
            if (inboundFood.Length != settlements.Count) { inboundFood = new long[settlements.Count]; inboundWood = new long[settlements.Count]; }
            else { Array.Clear(inboundFood); Array.Clear(inboundWood); }
            foreach (var e in entities)
            {
                if (e.LifeState != LifeStates.Alive || e.PossessedBy != 0 || e.TradePartner <= 0 || e.TradePartner > settlements.Count || e.CarryAmount <= 0) continue;
                if (e.CarryKind == ResourceKind.Food) inboundFood[e.TradePartner - 1] += e.CarryAmount;
                else if (e.CarryKind == ResourceKind.Wood) inboundWood[e.TradePartner - 1] += e.CarryAmount;
            }
            inboundRevision = marketRevision;
        }
        int i = p.Id - 1;
        return i < inboundFood.Length ? (kind == ResourceKind.Wood ? inboundWood : inboundFood)[i] : 0;
    }

    /// <summary>K40: goods on the road changed (a booking, a sale, a failed trip); cached deals and the count must follow.</summary>
    private void GoodsOnRoadChanged()
    {
        if (TradeCfg.NeedTrade) marketRevision++;
    }

    /// <summary>A town buys a good while its stock is below this.</summary>
    private long BuyLevel(Settlement s, ResourceKind kind)
    {
        if (!TradeCfg.NeedTrade) return kind == ResourceKind.Wood ? TownCfg.WoodTarget : TownCfg.FoodTarget;
        return kind == ResourceKind.Food ? (long)TradeCfg.FoodBuyPerMember * s.Members : TownCfg.WoodTarget;
    }

    /// <summary>What a seller holds back: a load leaves it no lower than this.</summary>
    private long KeepLevel(Settlement s, ResourceKind kind)
    {
        int target = kind == ResourceKind.Wood ? TownCfg.WoodTarget : TownCfg.FoodTarget;
        if (!TradeCfg.NeedTrade) return target;
        return kind == ResourceKind.Food ? Math.Max((long)TradeCfg.FoodKeepPerMember * s.Members, target) : Math.Max(target, TownCfg.HouseCost);
    }

    /// <summary>Whether a town has enough of a good to send a load.</summary>
    private bool CanSell(Settlement s, ResourceKind kind) => TradeCfg.NeedTrade
        ? Stock(s, kind) >= KeepLevel(s, kind) + TradeCfg.LoadUnits
        : Stock(s, kind) >= (long)TradeCfg.SurplusFactor * Math.Max(1, kind == ResourceKind.Wood ? TownCfg.WoodTarget : TownCfg.FoodTarget);

    private void InvalidateSettlementEconomy(Settlement s, (bool, bool, bool, bool, bool, bool) before)
    {
        s.CachedDealRevision = -1;
        settlementViews = null;
        if (BuyerSignature(s) != before) marketRevision++;
    }

    /// <summary>The good and partner for a new trade trip from <paramref name="s"/>, or null. Food first, then wood.</summary>
    private (Settlement Partner, ResourceKind Kind)? TradeDeal(Settlement s)
    {
        if (s.TradersOut >= TradeCfg.MaxTradersOut) return null;
        if (s.CachedDealRevision == marketRevision)
            return s.CachedDealPartner is not null ? (s.CachedDealPartner, s.CachedDealKind) : null;
        var deal = FindTradeDeal(s);
        s.CachedDealRevision = marketRevision;
        s.CachedDealPartner = deal?.Partner;
        s.CachedDealKind = deal?.Kind ?? default;
        return deal;
    }

    private (Settlement Partner, ResourceKind Kind)? FindTradeDeal(Settlement s)
    {
        TradeDealScans++;
        if (!CanSell(s, ResourceKind.Food) && !CanSell(s, ResourceKind.Wood)) return null;
        RefreshBuyers();

        foreach (var kind in new[] { ResourceKind.Food, ResourceKind.Wood })
        {
            if (!CanSell(s, kind)) continue;
            var buyers = kind == ResourceKind.Food ? foodBuyers : woodBuyers;
            Settlement? best = null;
            int bestDistance = int.MaxValue;
            foreach (var p in buyers)
            {
                if (p == s || s.BlockedBuyers.ContainsKey(p.Id)) continue;
                if (Covered(p, kind)) continue; // K40: the goods on the road to it already cover its need
                int d = Math.Max(Math.Abs(p.X - s.X), Math.Abs(p.Y - s.Y));
                if (d < bestDistance) { best = p; bestDistance = d; }
            }
            if (best is not null) return (best, kind);
        }
        return null;
    }

    private void RefreshBuyers()
    {
        if (buyersCacheRevision == marketRevision) return;
        foodBuyers.Clear();
        woodBuyers.Clear();
        foreach (var p in settlements) // ascending Id preserves tie-break order
        {
            if (p.Abandoned) continue;
            if (p.Food < BuyLevel(p, ResourceKind.Food) && p.Coins >= Price(p, ResourceKind.Food)) foodBuyers.Add(p);
            if (p.Wood < BuyLevel(p, ResourceKind.Wood) && p.Coins >= Price(p, ResourceKind.Wood)) woodBuyers.Add(p);
        }
        buyersCacheRevision = marketRevision;
    }

    /// <summary>MKT: whether a town with no trees in reach would buy wood from <paramref name="s"/> now (K40: not one that wood on
    /// the road already covers). Not cached: BlockedBuyers can change without a market revision.</summary>
    private bool HasTreelessWoodBuyer(Settlement s)
    {
        RefreshBuyers();
        foreach (var p in woodBuyers)
            if (p != s && p.NoTimber && !s.BlockedBuyers.ContainsKey(p.Id) && !Covered(p, ResourceKind.Wood)) return true;
        return false;
    }

    internal bool HasTreelessWoodBuyerForTest(int town) => HasTreelessWoodBuyer(settlements[town - 1]);

    /// <summary>
    /// MKT: a member of a town with trees in reach cuts wood to sell while a town with no trees would buy it, until the town has
    /// one load above what it keeps. Shared out like house wood: one member in CutForSaleEvery a day.
    /// </summary>
    private bool CutForSale(EntityState e, Settlement s) =>
        TradeCfg.NeedTrade && TradeCfg.CutForSaleEvery > 0
        && (e.Id.Value + (tick + 1) / options.Calendar.TicksPerDay) % TradeCfg.CutForSaleEvery == 0
        && s.Wood < KeepLevel(s, ResourceKind.Wood) + TradeCfg.LoadUnits
        && !s.NoTimber
        && HasTreelessWoodBuyer(s)
        && CanWalk(e.X, e.Y, HasWood);

    /// <summary>MKT, once a day: a town has no timber when no tree is within reach of its centre. Nothing cached reads it.</summary>
    private void UpdateNoTimber(Settlement s) => s.NoTimber = TradeCfg.NeedTrade && !s.Abandoned && !CanWalk(s.X, s.Y, HasWood);

    private bool IsLongRoute(WorkGoal goal) => goal is WorkGoal.TradeTravel or WorkGoal.ReturnHome;

    // Terminal outbound trade failure: switch to returning the cargo, keep the trader slot until home/death,
    // and suppress immediate rebooking of the same unreachable buyer.
    private void FailTradeOutbound(EntityState e, long now)
    {
        if (SettlementOf(e) is { } home && e.TradePartner > 0)
        {
            long until = now + TradeCfg.UnreachableCooldownTicks;
            if (!home.BlockedBuyers.TryGetValue(e.TradePartner, out long existing) || until > existing)
            {
                home.BlockedBuyers[e.TradePartner] = until;
                home.CachedDealRevision = -1;
            }
        }
        if (e.TradePartner > 0) GoodsOnRoadChanged(); // K40
        e.TradePartner = 0;
    }

    private void PruneBlockedBuyers(long now)
    {
        foreach (var s in settlements)
        {
            if (s.BlockedBuyers.Count == 0) continue;
            List<int>? expired = null;
            foreach (var (partner, until) in s.BlockedBuyers)
                if (until <= now) (expired ??= new()).Add(partner);
            if (expired is not null)
            {
                foreach (int partner in expired) s.BlockedBuyers.Remove(partner);
                s.CachedDealRevision = -1;
            }
        }
    }

    // Loads trade goods at the home centre (the trader is standing there).
    private void LoadTrade(EntityState e, Settlement s, long now)
    {
        if (e.X != s.X || e.Y != s.Y || e.CarryAmount > 0 || s.TradersOut >= TradeCfg.MaxTradersOut || TradeDeal(s) is not { } deal) return;
        var (partner, kind) = deal;
        if (partner == s || s.BlockedBuyers.ContainsKey(partner.Id)) return;
        long stock = Stock(s, kind);
        if (!CanSell(s, kind)) return;
        long partnerStock = Stock(partner, kind), partnerNeed = BuyLevel(partner, kind);
        if (TradeCfg.NeedTrade) partnerStock += Inbound(partner, kind); // K40: what is already on the road counts as bought
        if (partnerStock >= partnerNeed) return;
        long price = Price(partner, kind);
        long affordable = partner.Coins / price;
        long units64 = Math.Min(Math.Min(TradeCfg.LoadUnits, stock - KeepLevel(s, kind)), affordable);
        if (TradeCfg.NeedTrade) units64 = Math.Min(units64, partnerNeed - partnerStock); // never more than the buyer is short
        int units = (int)units64;
        if (units <= 0) return;
        var before = BuyerSignature(s);
        if (kind == ResourceKind.Food) s.Food -= units; else s.Wood -= units;
        Load(e, kind, units);
        e.TradePartner = partner.Id;
        e.OnTrip = true;
        s.TradersOut++;
        InvalidateSettlementEconomy(s, before);
        GoodsOnRoadChanged(); // K40
        Emit(new WorldEvent(0, now, EventKinds.TradeLoaded, 0, e.Id.Value, s.Id, s.X, s.Y, (int)kind, units));
    }

    // At the partner's centre: sell what the partner can pay for; the seller's settlement is paid.
    private void SellTrade(EntityState e, Settlement home, long now)
    {
        var partner = settlements[e.TradePartner - 1];
        if (e.X != partner.X || e.Y != partner.Y || e.CarryAmount <= 0) return;
        var kind = e.CarryKind;
        long price = Price(partner, kind); // the buyer's price on arrival, one price for the whole load
        int units = partner.Abandoned ? 0 : (int)Math.Min(e.CarryAmount, partner.Coins / price);
        e.TradePartner = 0; // whatever happens, the trip now heads home
        GoodsOnRoadChanged(); // K40: the load is no longer on its way to this buyer
        if (units <= 0) return;
        long pay = (long)units * price;
        var beforePartner = BuyerSignature(partner);
        var beforeHome = BuyerSignature(home);
        if (kind == ResourceKind.Food) partner.Food += units; else partner.Wood += units;
        partner.Coins -= pay;
        home.Coins += pay;
        InvalidateSettlementEconomy(partner, beforePartner);
        InvalidateSettlementEconomy(home, beforeHome);
        e.CarryAmount -= units;
        if (e.CarryAmount == 0) e.CarryKind = 0;
        Emit(new WorldEvent(0, now, EventKinds.TradeSold, 0, e.Id.Value, partner.Id, partner.X, partner.Y, (int)kind, units));
        GainXp(e, Skill.Trading, (long)units * SkillCfg.XpPerTradeUnit, now);
        Emit(new WorldEvent(0, now, EventKinds.TradePaid, 0, partner.Id, home.Id, partner.X, partner.Y, (int)price, pay));
    }

    // Back home: deposit leftovers and end the trip.
    private void EndTrip(EntityState e, Settlement home, long now)
    {
        if (e.X != home.X || e.Y != home.Y) return;
        if (e.CarryAmount > 0)
        {
            var before = BuyerSignature(home);
            if (e.CarryKind == ResourceKind.Food) home.Food += e.CarryAmount; else home.Wood += e.CarryAmount;
            InvalidateSettlementEconomy(home, before);
            Emit(new WorldEvent(0, now, EventKinds.Deposited, 0, e.Id.Value, home.Id, home.X, home.Y, (int)e.CarryKind, e.CarryAmount));
            e.CarryAmount = 0;
            e.CarryKind = 0;
        }
        if (e.OnTrip) { e.OnTrip = false; home.TradersOut--; home.CachedDealRevision = -1; settlementViews = null; }
    }

    // ---- Guards --------------------------------------------------------------------------------

    private int GuardsWanted(Settlement s) => Math.Max(1, s.Members / TradeCfg.MembersPerGuard);

    // Called on think: an adult member volunteers while the town has fewer guards than it needs,
    // deferring while carrying goods or executing an in-flight work/collection action.
    private void MaybeBecomeGuard(EntityState e, long now)
    {
        if (SettlementOf(e) is not { } s || e.Job == Job.Guard || e.OnTrip || e.CarryAmount > 0
            || e.Mind.Kind == ActionKind.Work || StageOf(e, now) == LifeStage.Juvenile) return;
        if (s.Guards >= GuardsWanted(s)) return;
        // R5: someone still on the road to their new town cannot guard it (a guard never sets out for it).
        if (EconomyCfg.MigrateAfterLeanDays > 0 && Math.Max(Math.Abs(e.X - s.X), Math.Abs(e.Y - s.Y)) > TownCfg.Radius) return;
        e.Job = Job.Guard;
        s.Guards++;
        perceptionVersion++;
    }

    /// <summary>Metered scan for nearest living feared intruder inside town radius (Manhattan from guard, then id).</summary>
    private bool TryScanTownThreat(EntityState guard, long now, out EntityState? threat)
    {
        threat = null;
        if (guard.Job != Job.Guard || SettlementOf(guard) is not { } s) return true;
        return RunCachedBestScan(
            guard, ScanPhase.TownThreat, s, ScanCacheKind.TownThreat, s.Id, guard.Species,
            guard.X, guard.Y, s.X, s.Y, TownCfg.Radius, long.MaxValue, now, shareInCache: true,
            out threat, out _, out _);
    }


    // Membership bookkeeping when a member dies.
    private void LeaveSettlement(EntityState e, long now)
    {
        if (SettlementOf(e) is not { } s) return;
        MoveInto(e, null); // R3: the bed is free again
        s.Members--;
        if (TradeCfg.NeedTrade) marketRevision++; // MKT: food need follows the member count
        if (e.Job == Job.Guard) s.Guards--;
        if (e.OnTrip) { e.OnTrip = false; s.TradersOut--; s.CachedDealRevision = -1; }
        e.TradePartner = 0;
        perceptionVersion++;
        AbandonIfEmpty(s, now);
    }

    // ---- Test hooks ----------------------------------------------------------------------------
    internal void SetStorageForTest(int settlementId, long food, long wood, long coins)
    {
        var s = settlements[settlementId - 1];
        var before = BuyerSignature(s);
        s.Food = food;
        s.Wood = wood;
        s.Coins = coins;
        InvalidateSettlementEconomy(s, before);
    }
}
