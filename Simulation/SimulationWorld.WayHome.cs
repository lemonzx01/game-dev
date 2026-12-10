namespace FantasyWorld.Simulation;

/// <summary>
/// FIX-R4, with Body on: a villager is not pinned by a predator that is not after them, walks round remembered danger on
/// the way home, sleeps at home however far away it is, and goes indoors when badly hurt and cold. Everything here is
/// derived from saved state and the tick, so nothing new is saved.
/// </summary>
public sealed partial class SimulationWorld
{
    private const int ShelterScore = 400; // above settlement work and injured rest, below any pressing need or danger

    /// <summary>A feared creature that is not after this person and is not close: kept in mind, but no reason to drop everything.</summary>
    private bool IsDistantAndHarmless(EntityState e, EntityState threat, int distance, long now) =>
        ThreatRank(e, threat, distance, now) != 0
        && !(threat.Mind.Kind is ActionKind.Hunt or ActionKind.Defend && threat.Mind.TargetEntity == e.Id.Value);

    /// <summary>
    /// K19: how much a feared creature matters to anyone of this kind on this cell, so the shared threat scan can rank by it:
    /// 0 to all (Body off, not a person, close, strong, or of a kind that hunts this kind), 1 to the one of this kind it is
    /// hunting or fighting (while that one lives), 2 to nobody (distant and harmless). The scan takes the lowest rank first, then the nearest, so a
    /// harmless beast no longer hides a farther one that matters; whether a rank-1 beast is after this person is still
    /// decided per person, by <see cref="IsDistantAndHarmless"/>.
    /// </summary>
    private int ThreatRank(EntityState e, EntityState threat, int distance, long now)
    {
        if (!BodyCfg.Enabled || distance <= DangerCfg.VillagerFleeDistance || !IsSapient(SpeciesOf(e))
            || SpeciesOf(threat)?.Hunts.Contains(e.Species) == true || IsStrongThreat(threat, now)) return 0;
        return threat.Mind.Kind is ActionKind.Hunt or ActionKind.Defend && threat.Mind.TargetEntity > 0
            && FindLive(threat.Mind.TargetEntity) is int t and >= 0 && entities[t].LifeState == LifeStates.Alive
            && entities[t].Species == e.Species ? 1 : 2;
    }

    /// <summary>
    /// Cells a walk home should keep out of: those within flee range (plus one) of a remembered danger and closer to it
    /// than both ends of the walk are (so a danger beside the door still leaves a way in). Null when there is nothing to avoid.
    /// </summary>
    private Func<int, bool>? WayRoundDanger(EntityState e, (int X, int Y) goal, long now)
    {
        if (!BodyCfg.Enabled || !HasRecentDangerMemory(e, now)) return null;
        int keep = DangerCfg.VillagerFleeDistance + 1, width = options.MapWidth, x = e.X, y = e.Y;
        return cell =>
        {
            int cx = cell % width, cy = cell / width;
            foreach (var m in e.Psyche.Memories)
            {
                if (m.Kind is not (MemoryKind.SawThreat or MemoryKind.WasAttacked) || now - m.LastRelevantTick > PsyCfg.DangerMemoryTicks) continue;
                int d = Math.Max(Math.Abs(cx - m.X), Math.Abs(cy - m.Y));
                int ends = Math.Min(Math.Max(Math.Abs(x - m.X), Math.Abs(y - m.Y)), Math.Max(Math.Abs(goal.X - m.X), Math.Abs(goal.Y - m.Y)));
                if (d <= keep && d < ends) return false;
            }
            return true;
        };
    }

    /// <summary>Remembers it; someone already walking home whose way now runs too close to it looks for another way.</summary>
    private void NoteDistantThreat(EntityState e, EntityState threat, long now)
    {
        bool seenThere = false;
        foreach (var m in e.Psyche.Memories)
            seenThere |= m.Kind == MemoryKind.SawThreat && m.Subject == threat.Id.Value && m.X == threat.X && m.Y == threat.Y;
        Remember(e, MemoryKind.SawThreat, threat.Id.Value, threat.X, threat.Y, now);
        if (seenThere || e.Mind.AwaitingPath || e.Mind.Path is not { } path || !IsWalkingHome(e)) return;
        var goal = e.Mind.Kind == ActionKind.Sleep ? HomeSpot(e, SettlementOf(e)!) : LongRouteGoal(e)!.Value;
        if (WayRoundDanger(e, goal, now) is not { } clear) return;
        for (int i = e.Mind.PathIndex; i < path.Length; i++)
            if (!clear(path[i]))
            {
                RequestPath(e, e.Mind.Kind);
                return;
            }
    }

    private static bool IsWalkingHome(EntityState e) =>
        e.Mind.Kind == ActionKind.Sleep && !e.Mind.Resting || e.Mind.Kind == ActionKind.Work && e.WorkGoal == WorkGoal.ReturnHome;

    /// <summary>
    /// A fight that is not yet joined is dropped when the body cannot go on: badly hurt, or well past hungry or thirsty. A chase
    /// that cannot reach its foe (water or rock between) would otherwise be kept until the chaser dies of it.
    /// </summary>
    private bool TooWornToChase(EntityState e, EntityState foe, long now)
    {
        if (!BodyCfg.Enabled || !IsSapient(SpeciesOf(e)) || Math.Abs(foe.X - e.X) + Math.Abs(foe.Y - e.Y) <= 1) return false; // trading blows: see it through
        var v = e.Vitals.At(now, options.Vitals);
        return v.Health < BodyCfg.InjuredRestHealth || v.Thirst >= (MindCfg.DrinkStartNeed + VitalsConfig.MaxNeed) / 2
            || v.Hunger >= (MindCfg.EatStartNeed + VitalsConfig.MaxNeed) / 2;
    }

    /// <summary>Badly hurt, out in the cold, with a roof to go to and nothing more pressing.</summary>
    private bool NeedsShelter(EntityState e, long now)
    {
        if (!BodyCfg.Enabled || !WeatherCfg.Enabled || e.OnTrip || e.TradePartner != 0 || SettlementOf(e) is null) return false;
        if (HouseOf(e) is not { } house || !IsBuilt(house) || house.Cell == Cell(e.X, e.Y)) return false;
        if (SpeciesOf(e) is not { } species || TemperatureAt(Cell(e.X, e.Y), now) >= species.ColdLimit) return false;
        var v = e.Vitals.At(now, options.Vitals);
        return v.Health < BodyCfg.InjuredRestHealth && v.Hunger < MindCfg.EatStartNeed && v.Thirst < MindCfg.DrinkStartNeed;
    }

    /// <summary>A walk to bed that needs the long search: home is out of sight, or there is danger to go round.</summary>
    private bool IsLongWalkToBed(EntityState e, long now) =>
        BodyCfg.Enabled && SettlementOf(e) is { } town && HomeSpot(e, town) is var (hx, hy)
        && (Math.Max(Math.Abs(e.X - hx), Math.Abs(e.Y - hy)) > MindCfg.PerceptionRadius || HasRecentDangerMemory(e, now));

    internal void RememberDangerForTest(long id, int x, int y) => Remember(entities[FindLive(id)], MemoryKind.SawThreat, 999_999, x, y, tick);

    internal bool CountsAsDefenderForTest(long actor, long ally, long foe)
    {
        var a = entities[FindLive(actor)];
        return IsWillingTownDefender(a, entities[FindLive(ally)], entities[FindLive(foe)], SettlementOf(a), tick);
    }

    internal void SetAlarmForTest(int settlementId, long foe)
    {
        var town = settlements[settlementId - 1];
        var threat = entities[FindLive(foe)];
        town.AlarmUntil = tick + DangerCfg.AlarmDurationTicks;
        town.AlarmThreatId = foe;
        town.AlarmThreatX = threat.X;
        town.AlarmThreatY = threat.Y;
        town.AlarmLastSeenTick = tick;
    }

    internal void MoveForTest(long id, int x, int y)
    {
        var e = entities[FindLive(id)];
        MoveTo(e, Cell(x, y));
        FinishAction(e, tick);
    }
}
