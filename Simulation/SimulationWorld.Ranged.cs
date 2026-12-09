namespace FantasyWorld.Simulation;

/// <summary>What a guard fights with (RG). Values are part of events (Shot reason) and the hash schema.</summary>
public enum Weapon { None = 0, Spear = 1, Bow = 2, Crossbow = 3 }

/// <summary>
/// RG ranged guards (owner decisions, 2026-12-09). Shares are percent of people by aptitude, the rest take the spear; ranges
/// are tiles (Chebyshev, as Firebolt); damage is the base of one shot before skill, health, allies and the target's
/// toughness; reload is ticks between shots. BladeDamage is the short blade a shooter draws at arm's length. Ammunition is
/// not a resource yet. Off by default (scenario tests keep spear guards); on in the realism preset (game, WorldReport).
/// </summary>
public sealed record RangedConfig(bool Enabled = false, int BowPercent = 33, int CrossbowPercent = 33,
    int BowRange = 6, long BowDamage = 200_000, int BowReloadTicks = 8,
    int CrossbowRange = 6, long CrossbowDamage = 450_000, int CrossbowReloadTicks = 24, long BladeDamage = 150_000)
{
    public static RangedConfig Default { get; } = new();

    /// <summary>The owner's numbers: a third of people each for spear, bow and crossbow (spear takes the odd percent).</summary>
    public static RangedConfig Realistic { get; } = new(Enabled: true);

    internal void Validate()
    {
        ArgumentOutOfRangeException.ThrowIfNegative(BowPercent);
        ArgumentOutOfRangeException.ThrowIfNegative(CrossbowPercent);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(BowPercent, 100 - CrossbowPercent);
        foreach (int v in new[] { BowRange, BowReloadTicks, CrossbowRange, CrossbowReloadTicks })
            ArgumentOutOfRangeException.ThrowIfLessThan(v, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(BowRange, 64);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(CrossbowRange, 64);
        foreach (long v in new[] { BowDamage, CrossbowDamage, BladeDamage })
            ArgumentOutOfRangeException.ThrowIfLessThan(v, 1);
    }

    internal void WriteCanonical(BinaryWriter w)
    {
        w.Write(Enabled);
        foreach (long v in new long[] { BowPercent, CrossbowPercent, BowRange, BowDamage, BowReloadTicks, CrossbowRange, CrossbowDamage,
                     CrossbowReloadTicks, BladeDamage })
            w.Write(v);
    }
}

/// <summary>
/// RG ranged guards. Every person has a fixed aptitude for the spear, the bow or the crossbow, drawn from the world seed and
/// their id (stable, not stored, like the magic aptitude); as a guard they carry that weapon. A shooter defending looses at a
/// valid foe within range, then holds its ground while it reloads, looking again at walking pace in case the foe moves off;
/// out of range it closes in like any guard, and at arm's length (4-neighbour) it fights with a short blade. Shots always
/// hit, like Firebolt, and need no line of sight.
/// </summary>
public sealed partial class SimulationWorld
{
    private RangedConfig RangedCfg => options.Ranged;

    /// <summary>0–99, fixed per world seed and person; a mix apart from the magic aptitude's, so the two talents are unrelated.</summary>
    internal static int WeaponRoll(ulong seed, long id)
    {
        unchecked
        {
            ulong z = (seed ^ 0x5247_5745_4150_4F4EUL) + (ulong)id * 0x9E3779B97F4A7C15UL; // "RGWEAPON"
            z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
            z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
            return (int)((z ^ (z >> 31)) % 100);
        }
    }

    /// <summary>The weapon this person takes up as a guard: the spear while ranged weapons are off; None for animals.</summary>
    private Weapon WeaponAptitude(EntityState e)
    {
        if (!IsSapient(SpeciesOf(e))) return Weapon.None;
        if (!RangedCfg.Enabled) return Weapon.Spear;
        int roll = WeaponRoll(options.Seed, e.Id.Value);
        return roll < RangedCfg.BowPercent ? Weapon.Bow
            : roll < RangedCfg.BowPercent + RangedCfg.CrossbowPercent ? Weapon.Crossbow
            : Weapon.Spear;
    }

    /// <summary>What e fights with now: a guard carries its aptitude's weapon, nobody else carries one.</summary>
    private Weapon WeaponOf(EntityState e) => e.Job == Job.Guard ? WeaponAptitude(e) : Weapon.None;

    private static bool IsRanged(Weapon w) => w is Weapon.Bow or Weapon.Crossbow;

    private int ShotRange(Weapon w) => w == Weapon.Crossbow ? RangedCfg.CrossbowRange : RangedCfg.BowRange;

    private long ShotDamage(Weapon w) => w == Weapon.Crossbow ? RangedCfg.CrossbowDamage : RangedCfg.BowDamage;

    private int ReloadTicks(Weapon w) => w == Weapon.Crossbow ? RangedCfg.CrossbowReloadTicks : RangedCfg.BowReloadTicks;

    /// <summary>The blow struck at arm's length: a shooter draws its short blade, everyone else uses AttackPower.</summary>
    private long MeleePower(EntityState attacker) => IsRanged(WeaponOf(attacker)) ? RangedCfg.BladeDamage : AttackPower(attacker);

    /// <summary>Within the shooter's range and not at arm's length (a 4-neighbour takes the blade). Range only, not readiness.</summary>
    private bool InShotRange(EntityState shooter, EntityState target)
    {
        var w = WeaponOf(shooter);
        if (!IsRanged(w)) return false;
        int dx = Math.Abs(target.X - shooter.X), dy = Math.Abs(target.Y - shooter.Y);
        return dx + dy > 1 && Math.Max(dx, dy) <= ShotRange(w);
    }

    private bool CanShoot(EntityState shooter, EntityState target) => CanHarm(shooter, target) && InShotRange(shooter, target);

    /// <summary>One shot at a valid foe in range; the caller keeps the reload. Costs fatigue and trains Combat, as Firebolt.</summary>
    private bool Shoot(EntityState shooter, EntityState target, long now)
    {
        if (!CanShoot(shooter, target)) return false;
        var w = WeaponOf(shooter);
        AddFatigue(shooter, CombatCfg.FatiguePerAttack, now);
        GainXp(shooter, Skill.Combat, SkillCfg.XpPerHit, now);
        long damage = Damage(shooter, target, ShotDamage(w), now);
        int distance = Math.Max(Math.Abs(target.X - shooter.X), Math.Abs(target.Y - shooter.Y));
        Emit(new WorldEvent(0, now, EventKinds.Shot, 0, shooter.Id.Value, target.Id.Value, target.X, target.Y, (int)w, distance));
        Hurt(shooter, target, damage, now);
        return true;
    }

    /// <summary>
    /// The first tick a newly started action may strike. Every action used to start ready at once, which let a
    /// shooter loose at its next foe straight after a kill, or right after the player's own shot on hand-back.
    /// A shooter keeps its pending reload (the AI's, or the player's last act); anyone else starts ready as before.
    /// </summary>
    private long FirstStrikeTick(EntityState e, long readyAt) =>
        IsRanged(WeaponOf(e)) ? Math.Max(readyAt, Math.Max(e.Mind.AttackReadyTick, e.NextActTick)) : readyAt;

    /// <summary>
    /// Defend step for a shooter whose foe is in range: shoot when ready, otherwise hold. False when the foe is not in range
    /// (or e carries no bow or crossbow), so the caller closes in or strikes at arm's length as before.
    /// </summary>
    private bool ShootStep(EntityState e, EntityState foe, long now)
    {
        if (e.Mind.Kind != ActionKind.Defend || !InShotRange(e, foe)) return false;
        if (now >= e.Mind.AttackReadyTick && Shoot(e, foe, now))
            e.Mind.AttackReadyTick = now + ReloadTicks(WeaponOf(e));
        e.Mind.Path = null; // in range: no more walking
        e.Mind.PathIndex = 0;
        ScheduleStep(e, Math.Max(now + 1, Math.Min(e.Mind.AttackReadyTick, now + MoveTicks(e))));
        return true;
    }

    // ---- Test hooks ----------------------------------------------------------------------------

    internal Weapon WeaponAptitudeForTest(long id) => WeaponAptitude(entities[FindLive(id)]);

    internal bool TryShootForTest(long shooterId, long targetId)
    {
        int si = FindLive(shooterId), ti = FindLive(targetId);
        return si >= 0 && ti >= 0 && Shoot(entities[si], entities[ti], tick);
    }
}
