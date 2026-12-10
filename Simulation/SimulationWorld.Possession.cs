namespace FantasyWorld.Simulation;

public enum PlayerVerb { Eat = 1, Drink = 2, Attack = 3, Firebolt = 4, Heal = 5, Feed = 6, Rest = 7, Shoot = 8 }

/// <summary>
/// T020 possession. A player takes over a living creature: its AI stops deciding, its body goes on (needs, wounds, fever,
/// age, death), and every player action runs through the same functions and costs as the AI's. Release hands the same
/// creature back to its AI. The binding lives on the creature, so it is saved and hashed with it.
/// </summary>
public sealed partial class SimulationWorld
{
    private EntityState? BodyOf(long issuer)
    {
        foreach (var e in entities)
            if (e.PossessedBy == issuer && e.LifeState == LifeStates.Alive) return e;
        return null;
    }

    /// <summary>The creature this issuer possesses at the last completed tick, or 0.</summary>
    public long ReadPossession(long issuerId)
    {
        CheckAccess();
        return issuerId > 0 ? BodyOf(issuerId)?.Id.Value ?? 0 : 0;
    }

    private CommandReason Possess(long issuer, long entityId, long now)
    {
        if (FindLive(entityId) is not (int i and >= 0))
            return deathIndex.ContainsKey(entityId) ? CommandReason.ActorDead : CommandReason.UnknownEntity;
        var e = entities[i];
        if (e.LifeState != LifeStates.Alive) return CommandReason.ActorDead;
        if (e.PossessedBy != 0) return CommandReason.AlreadyPossessed;
        if (BodyOf(issuer) is { } old) HandBack(old, now, ReleaseReason.Switched);
        StartIdle(e, now);   // reading, building, sleep and any path or step stop here
        e.Mind.ThinkToken++; // the pending think is superseded
        e.Mind.CommitUntil = now;
        e.PossessedBy = issuer; // the walking and acting delays stay with the body, so leaving and retaking skips nothing
        if (e.TradePartner > 0) GoodsOnRoadChanged(); // K40: a load the player holds no longer counts as on its way
        perceptionVersion++;
        Emit(new WorldEvent(0, now, EventKinds.Possessed, 0, issuer, entityId, e.X, e.Y));
        return CommandReason.None;
    }

    private void HandBack(EntityState e, long now, ReleaseReason reason)
    {
        long issuer = e.PossessedBy;
        e.PossessedBy = 0;
        if (e.TradePartner > 0) GoodsOnRoadChanged(); // K40: the AI takes the load on again
        perceptionVersion++;
        Emit(new WorldEvent(0, now, EventKinds.Released, 0, issuer, e.Id.Value, e.X, e.Y, (int)reason));
        if (reason != ReleaseReason.Died) FinishAction(e, now); // the AI decides again on the next tick
    }

    private CommandReason PlayerMove(EntityState e, int dx, int dy, long now)
    {
        if (now < e.NextMoveTick) return CommandReason.TooSoon;
        int x = e.X + dx, y = e.Y + dy;
        if (!InBounds(x, y)) return CommandReason.OutOfBounds;
        if (!TerrainRules.IsPassable(terrain[Cell(x, y)])) return CommandReason.Impassable;
        if (e.Mind.Kind != ActionKind.Idle) StartIdle(e, now); // getting up
        MoveTo(e, Cell(x, y)); // a player may lead a tame animal past its leash; its AI walks it back later
        e.NextMoveTick = now + MoveTicks(e);
        return CommandReason.None;
    }

    private CommandReason PlayerAct(EntityState e, PlayerVerb verb, long targetId, long now)
    {
        if (verb == PlayerVerb.Rest)
        {
            if (e.Mind.Kind == ActionKind.Rest) return CommandReason.NotNeeded;
            e.Mind.Kind = ActionKind.Rest; // the incoming kind first, so the heal rate derives from it
            e.Action = (int)ActionKind.Rest;
            SetResting(e, true, now);
            return CommandReason.None;
        }
        if (now < e.NextActTick) return CommandReason.TooSoon;
        if (verb is PlayerVerb.Eat or PlayerVerb.Drink)
        {
            var reason = verb == PlayerVerb.Drink ? TryConsume(e.Id, ResourceKind.Water, now)
                : EatFromStorage(e, now) ? CommandReason.None
                : DietOf(e) == Diet.Carnivore ? TryConsume(e.Id, ResourceKind.Meat, now)
                : TryConsume(e.Id, ResourceKind.Food, now);
            if (verb == PlayerVerb.Eat && reason is not (CommandReason.None or CommandReason.NotNeeded)
                && DietOf(e) == Diet.Omnivore && TryConsume(e.Id, ResourceKind.Meat, now) == CommandReason.None)
                reason = CommandReason.None;
            if (reason != CommandReason.None) return reason;
            e.NextActTick = now + options.Ecology.AttackIntervalTicks; // one mouthful at a time
            if (e.Mind.Kind != ActionKind.Idle) StartIdle(e, now);
            return reason;
        }

        if (FindLive(targetId) is not (int i and >= 0) || entities[i].LifeState != LifeStates.Alive || (entities[i] == e && verb != PlayerVerb.Heal))
            return CommandReason.InvalidTarget;
        var target = entities[i];
        if (verb != PlayerVerb.Feed && now < e.Mind.AttackReadyTick) return CommandReason.TooSoon; // the AI had just struck or cast
        if (verb == PlayerVerb.Shoot && now < e.ReloadReadyTick) return CommandReason.TooSoon;    // RG: the bow or crossbow is still loading
        if (verb == PlayerVerb.Feed && now < e.Mind.NoWorkUntil) return CommandReason.TooSoon; // the AI waits too
        if (!ValidTarget(e, target, verb, now)) return CommandReason.InvalidTarget; // nothing is spent
        if (e.Mind.Kind != ActionKind.Idle) StartIdle(e, now);
        e.NextActTick = now + (verb is PlayerVerb.Firebolt or PlayerVerb.Heal ? MagicCfg.CastIntervalTicks : options.Ecology.AttackIntervalTicks);
        switch (verb)
        {
            case PlayerVerb.Attack: Attack(e, target, now); break;
            case PlayerVerb.Firebolt: CastFirebolt(e, target, now); break;
            case PlayerVerb.Shoot: Shoot(e, target, now); break; // RG
            case PlayerVerb.Heal: CastHeal(e, target, now); break;
            default:
                Feed(e, target, now);
                e.Mind.NoWorkUntil = now + TameCfg.CooldownTicks;
                break;
        }
        return CommandReason.None;
    }

    private bool ValidTarget(EntityState e, EntityState target, PlayerVerb verb, long now)
    {
        bool adjacent = Math.Abs(target.X - e.X) + Math.Abs(target.Y - e.Y) <= 1;
        return verb switch
        {
            PlayerVerb.Attack => adjacent && CanHarm(e, target) && AttackPower(e) > 0,
            PlayerVerb.Firebolt => CanCastFirebolt(e, target, now),
            PlayerVerb.Shoot => CanShoot(e, target), // RG: a guard's bow or crossbow, not at arm's length
            PlayerVerb.Heal => CanHeal(e, target, now) && ManaAt(e, now) >= MagicCfg.HealCost,
            PlayerVerb.Feed => adjacent && CanFeedAnimal(e, target, now),
            _ => false,
        };
    }

    internal void SetAttackReadyForTest(long id, long at) => entities[FindLive(id)].Mind.AttackReadyTick = at;

    private string? PossessionStateError()
    {
        var issuers = new HashSet<long>();
        foreach (var e in entities)
        {
            if (e.NextMoveTick < 0 || e.NextActTick < 0) return "Move cooldown invalid.";
            if (e.PossessedBy == 0) continue;
            if (e.LifeState != LifeStates.Alive || !options.Grants.TryGetValue(e.PossessedBy, out var grant)
                || (grant & AuthorityGrant.Possess) == 0 || !issuers.Add(e.PossessedBy)) return "Possession invalid.";
        }
        return null;
    }
}

public sealed partial class SimulationWorld
{
    /// <summary>
    /// The nearest creature (then lowest id) the possessed body could use this verb on right now, or 0. Read only, so a
    /// player's controls need no copy of the rules. The attack cooldown is not considered.
    /// </summary>
    public long ReadPlayerTarget(long issuerId, PlayerVerb verb)
    {
        CheckAccess();
        if (issuerId <= 0 || BodyOf(issuerId) is not { } e) return 0;
        long best = 0, bestDistance = long.MaxValue;
        foreach (var other in entities)
        {
            if (other == e || other.LifeState != LifeStates.Alive || !ValidTarget(e, other, verb, tick)) continue;
            long distance = Math.Abs(other.X - e.X) + Math.Abs(other.Y - e.Y);
            if (distance < bestDistance) { best = other.Id.Value; bestDistance = distance; }
        }
        if (best == 0 && verb == PlayerVerb.Heal && ValidTarget(e, e, verb, tick)) return e.Id.Value; // others first, then oneself
        return best;
    }
}
