namespace FantasyWorld.Simulation;

public enum CommandKind { SpawnEntity = 1, TakeResource = 2, SetTerrain = 3, FoundSettlement = 4, Possess = 5, Release = 6, Move = 7, Interact = 8 }

/// <summary>Reason of a Released event.</summary>
public enum ReleaseReason { Command = 0, Died = 1, Switched = 2 }

public static class CommandModes
{
    public const string Observer = "Observer";
    public const string God = "God";
    public const string Player = "Player";
}

/// <summary>Trusted session grants. Supplied only through <see cref="SimulationOptions.Grants"/> (N4), never by a command.</summary>
[Flags]
public enum AuthorityGrant { None = 0, Observe = 1, God = 2, Possess = 4 }

/// <summary>Stable numeric reason codes; values are part of the event/hash schema.</summary>
public enum CommandReason
{
    None = 0,
    InvalidWorld = 1,
    InvalidCommand = 2,
    InvalidMode = 3,
    Unauthorized = 4,
    QueueFull = 5,
    OutOfBounds = 6,
    Impassable = 7,
    NoResource = 8,
    InsufficientStock = 9,
    InvalidAmount = 10,
    ActorDead = 11,
    UnknownEntity = 12,
    NotNeeded = 13,
    HasResource = 14,
    Occupied = 15,
    WrongDiet = 16,
    TooClose = 17,
    AlreadyPossessed = 18,
    NotPossessing = 19,
    TooSoon = 20,
    InvalidTarget = 21,
}

public static class EventKinds
{
    public const int CommandApplied = 100;
    public const int CommandRejected = 101;
    /// <summary>Summary of system events that exceeded the per-tick cap (Amount = dropped count).</summary>
    public const int EventsDropped = 199;
    /// <summary>Target = EntityId, Reason = <see cref="DeathCause"/>.</summary>
    public const int EntityDied = 200;
    /// <summary>Actor = EntityId, X/Y = resource tile, Amount = units consumed.</summary>
    public const int EntityAte = 201;
    public const int EntityDrank = 202;
    /// <summary>Actor = attacker, Target = victim, Amount = health removed.</summary>
    public const int Attacked = 203;
    /// <summary>X/Y = carcass tile, Amount = meat removed by decay (explicit sink).</summary>
    public const int CarcassDecayed = 204;
    /// <summary>Actor = mother, Target = child, Amount = father id. Durable milestone.</summary>
    public const int EntityBorn = 205;
    /// <summary>Actor = mother, Target = father.</summary>
    public const int Conceived = 206;
    /// <summary>Actor = mother, Target = father: the mother could not afford any child (or the entity cap was reached).</summary>
    public const int BirthFailed = 207;
    /// <summary>Target = settlement id, Reason = Faction, Amount = farm plots.</summary>
    public const int SettlementFounded = 210;
    /// <summary>Actor = member, Target = settlement, Reason = ResourceKind, Amount = units moved into storage.</summary>
    public const int Deposited = 211;
    /// <summary>Actor = member, Target = settlement, Amount = crop units taken from a farm plot.</summary>
    public const int Harvested = 212;
    /// <summary>Actor = member, Target = settlement, Reason = ResourceKind, Amount = units taken from a wild node.</summary>
    public const int Gathered = 213;
    /// <summary>Actor = member who died carrying, Reason = ResourceKind, Amount = units lost (explicit sink).</summary>
    public const int CarryLost = 214;
    /// <summary>Actor = trader, Target = home settlement, Reason = ResourceKind, Amount = units taken from storage.</summary>
    public const int TradeLoaded = 215;
    /// <summary>Actor = trader, Target = buyer settlement, Reason = ResourceKind, Amount = units moved into the buyer's storage.</summary>
    public const int TradeSold = 216;
    /// <summary>Actor = buyer settlement, Target = seller settlement, Reason = unit price, Amount = coins moved.</summary>
    public const int TradePaid = 217;
    /// <summary>Actor = guard, Target = intruder, Reason = settlement id.</summary>
    public const int GuardAlert = 218;
    /// <summary>Actor = entity, Reason = Skill, Amount = new level.</summary>
    public const int SkillLevelUp = 220;
    /// <summary>Actor = reader, Target = book key, Reason = 1 if finished, Amount = pages credited (new pages only).</summary>
    public const int ReadProgress = 221;
    /// <summary>Actor = caster, Target = target, Reason = Spell, Amount = mana cost (Firebolt) or health restored (Heal).</summary>
    public const int SpellCast = 222;
    /// <summary>Actor = feeder, Target = animal, Reason = 1 accepted / 0 refused, Amount = trust after the feed.</summary>
    public const int TameFed = 223;
    /// <summary>Durable milestone. Actor = feeder, Target = animal, Reason = settlement id, Amount = species.</summary>
    public const int AnimalTamed = 224;
    /// <summary>R1: Actor = sleeper woken early, Reason = 1 woken by a nearby fight.</summary>
    public const int WokeUp = 225;
    /// <summary>RG: Actor = shooter, Target = target, X/Y = target tile, Reason = <see cref="Weapon"/>, Amount = distance in tiles. Attacked follows.</summary>
    public const int Shot = 226;
    /// <summary>R2: Actor = guard, Target = threat, Reason = settlement id, Amount = 1 raised.</summary>
    public const int TownAlarm = 230;
    /// <summary>R2: Actor = guard, Target = threat, Reason = settlement id (guard retreated from an outmatching threat).</summary>
    public const int GuardRetreated = 231;
    /// <summary>R2: Target = settlement id, Reason = settlement id (town alarm ended once threat left or died).</summary>
    public const int TownAlarmEnded = 232;
    /// <summary>R3: Actor = member who marked the site, Target = settlement, Reason = ResourceKind, Amount = wood paid from storage.</summary>
    public const int HouseStarted = 240;
    /// <summary>R3: Actor = last builder, Target = settlement, Reason = house id.</summary>
    public const int HouseBuilt = 241;
    /// <summary>R5: Target = settlement, Reason = ResourceKind, Amount = units spoiled in storage (explicit sink).</summary>
    public const int FoodSpoiled = 260;
    /// <summary>R5: Actor = member who moved, Target = new settlement, Reason = old settlement.</summary>
    public const int Migrated = 261;
    /// <summary>R5: durable milestone. Target = settlement that lost its last member.</summary>
    public const int SettlementAbandoned = 262;
    /// <summary>COL: durable milestone. Actor = parent settlement, Target = colony, X/Y = its centre, Reason = people who moved there (grown and children), Amount = coins moved from the parent's treasury.</summary>
    public const int ColonyFounded = 265;
    /// <summary>COL: Actor = parent settlement, Target = colony, Reason = ResourceKind, Amount = units moved from the parent's store into the colony's.</summary>
    public const int ColonySupplied = 266;
    public const int Infected = 270, FellIll = 271, Recovered = 272;
    /// <summary>T020: Actor = issuer, Target = entity (Released: Reason = <see cref="ReleaseReason"/>).</summary>
    public const int Possessed = 280, Released = 281;
    /// <summary>R7. Actor = parent, Target = settlement or child id, Amount = food units.</summary>
    public const int FoodFetched = 263, ChildFed = 264;
    /// <summary>R3: Target = settlement, X/Y = new site, Reason = house id: a cut-off building site was moved.</summary>
    public const int HouseMoved = 242;
    /// <summary>R4: Reason = <see cref="Weather"/> of the new day, Amount = open-air temperature (°C).</summary>
    public const int WeatherChanged = 250;
    /// <summary>Actor = EntityId, Target = threat id (Flee), X/Y = position, Reason = <see cref="ActionKind"/>.</summary>
    public const int ActionStarted = 300;
    /// <summary>Actor = EntityId, Reason = <see cref="ActionKind"/> whose path search found nothing reachable.</summary>
    public const int PathFailed = 301;
}

public static class LifeStates
{
    public const int Alive = 1;
    public const int Dead = 2;
}

/// <summary>God tool: create an entity on a passable tile. Full components arrive in T004.</summary>
public sealed record SpawnEntityCommand(WorldId WorldId, long IssuerId, string Mode, int X, int Y, int SpeciesKey, Sex Sex = Sex.Unspecified)
    : GameCommand(WorldId, IssuerId, Mode)
{
    public override CommandKind Kind => CommandKind.SpawnEntity;
}

/// <summary>God tool: remove resource units from a tile (explicit sink). Fails if stock is insufficient at execution.</summary>
public sealed record TakeResourceCommand(WorldId WorldId, long IssuerId, string Mode, int X, int Y, ResourceKind Resource, int Amount)
    : GameCommand(WorldId, IssuerId, Mode)
{
    public override CommandKind Kind => CommandKind.TakeResource;
}

/// <summary>God tool: change one tile's terrain. Rejected on tiles with resource nodes, or when it would trap a living entity.</summary>
public sealed record SetTerrainCommand(WorldId WorldId, long IssuerId, string Mode, int X, int Y, Terrain Terrain)
    : GameCommand(WorldId, IssuerId, Mode)
{
    public override CommandKind Kind => CommandKind.SetTerrain;
}

/// <summary>T020: take over a living creature (Player mode, Possess grant). A body already held is handed back first.</summary>
public sealed record PossessCommand(WorldId WorldId, long IssuerId, string Mode, long EntityId) : GameCommand(WorldId, IssuerId, Mode)
{
    public override CommandKind Kind => CommandKind.Possess;
}

public sealed record ReleaseCommand(WorldId WorldId, long IssuerId, string Mode) : GameCommand(WorldId, IssuerId, Mode)
{
    public override CommandKind Kind => CommandKind.Release;
}

/// <summary>T020: one step north, south, east or west with the possessed body, at its species' walking speed.</summary>
public sealed record MoveCommand(WorldId WorldId, long IssuerId, string Mode, int Dx, int Dy) : GameCommand(WorldId, IssuerId, Mode)
{
    public override CommandKind Kind => CommandKind.Move;
}

public sealed record InteractCommand(WorldId WorldId, long IssuerId, string Mode, PlayerVerb Verb, long TargetId = 0)
    : GameCommand(WorldId, IssuerId, Mode)
{
    public override CommandKind Kind => CommandKind.Interact;
}

internal readonly record struct QueuedCommand(long Sequence, long TargetTick, GameCommand Command);
