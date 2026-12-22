using FantasyWorld.Simulation;
using System.Collections.Immutable;
using static FantasyWorld.Simulation.SpeciesCatalog;

/// <summary>RG (Body on): some guards shoot with a bow or a crossbow, by each person's aptitude. docs/reports/RG-ranged-guards.md.</summary>
internal static class RGTests
{
    private const long God = 7, Player = 8;
    private static readonly WorldId W = new(1);

    private static readonly RangedConfig Bows = RangedConfig.Realistic with { BowPercent = 100, CrossbowPercent = 0 };
    private static readonly RangedConfig Crossbows = RangedConfig.Realistic with { BowPercent = 0, CrossbowPercent = 100 };
    private static readonly RangedConfig Spears = RangedConfig.Realistic with { BowPercent = 0, CrossbowPercent = 0 };

    public static (string, Action)[] Cases =>
    [
        ("RG weapons follow a fixed aptitude per person, about a third each; only guards carry one", Aptitude),
        ("RG a bow guard shoots a wolf from range, holds its ground and reloads", BowFromRange),
        ("RG a crossbow bolt strikes harder and reloads slower", CrossbowHarderSlower),
        ("RG out of range a shooter closes in, then shoots from six tiles", ClosesIn),
        ("RG at arm's length a shooter draws a short blade", BladeUpClose),
        ("RG the blade does not wait for the crossbow to load, nor does the next bolt come sooner", BladeBetweenShots),
        ("RG spear guards fight as before, with ranged weapons off or by aptitude", SpearsUnchanged),
        ("RG shots spare townmates and the town's own tamed beast; a hurt dragon turns on the shooter", ValidTargets),
        ("RG a shooter keeps shooting at a foe it cannot walk to", OverTheRock),
        ("RG a lone shooter takes on a wolf but falls back from a dragon, as a spear guard does", Strength),
        ("RG a possessed shooter shoots with the Shoot verb at its weapon's pace, never at arm's length", Possessed),
        ("RG a shooter's reload carries over to its next foe and past the player's hand-back", ReloadCarriesOver),
        ("RG a guard who knows magic spends its mana on Firebolt first, then shoots", MagicFirst),
        ("RG save and load on every tick of a shooting fight continue identically", SaveLoad),
    ];

    private static void Check(bool ok, string message)
    {
        if (!ok) throw new Exception(message);
    }

    private sealed class Field
    {
        public required SimulationWorld World;
        public long Cursor;
        public readonly List<WorldEvent> Events = new();

        public void Run(int ticks, Action? each = null)
        {
            for (int t = 0; t < ticks; t++)
            {
                World.Step();
                EventPage page;
                do
                {
                    page = World.ReadEvents(Cursor, 256);
                    Events.AddRange(page.Records);
                    Cursor = page.NextCursor;
                } while (Cursor < page.LatestSequence);
                each?.Invoke();
            }
        }

        public long Spawn(int x, int y, int species)
        {
            var before = World.LivePositionsForTest().Select(p => p.Id).ToHashSet();
            World.SubmitCommand(new SpawnEntityCommand(W, God, CommandModes.God, x, y, species, Sex.Male));
            Run(1);
            return World.LivePositionsForTest().Select(p => p.Id).Single(i => !before.Contains(i));
        }

        /// <summary>A person in the town who has taken up guard duty (the first adult volunteers within a think or two).</summary>
        public long Guard(int x, int y)
        {
            long id = Spawn(x, y, Human);
            for (int t = 0; t < 40 && Details(id).Job != Job.Guard; t++) Run(1);
            Check(Details(id).Job == Job.Guard, "the newcomer took up guard duty");
            World.MoveForTest(id, x, y);
            return id;
        }

        public EntityDetails Details(long id) => World.ReadEntityDetails(W, new EntityId(id))!;
        public List<WorldEvent> Shots(long by) => Events.Where(e => e.Kind == EventKinds.Shot && e.Actor == by).ToList();
        public List<WorldEvent> Hits(long by) => Events.Where(e => e.Kind == EventKinds.Attacked && e.Actor == by).ToList();
        public bool Dead(long id) => Details(id).LifeState == LifeStates.Dead;
    }

    // 40x24 grass in a ring of rock, a town at (10,12) (radius 10), mid-morning, needs frozen. `rock` tiles are mountain.
    private static Field Make(RangedConfig ranged, bool possess = false, params (int X, int Y)[] rock)
    {
        var rows = Enumerable.Range(0, 24).Select(y => y is 0 or 23 ? new string('^', 40) : "^" + new string('.', 38) + "^").ToArray();
        foreach (var (x, y) in rock) rows[y] = rows[y][..x] + "^" + rows[y][(x + 1)..];
        var grants = ImmutableSortedDictionary<long, AuthorityGrant>.Empty.Add(God, AuthorityGrant.God);
        if (possess) grants = grants.Add(Player, AuthorityGrant.Possess);
        var field = new Field
        {
            World = new SimulationWorld(new SimulationOptions
            {
                WorldId = W, Seed = 17, MapWidth = 40, MapHeight = 24, Map = MapOverride.FromRows(rows, []),
                Species = Default,
                Vitals = new VitalsConfig(0, 0, 0, 0, 0, 250_000, 100_000, 4),
                Mind = MindConfig.Default with { FatiguePerTick = 0 },
                Settlements = SettlementConfig.Default with { FarmPlots = 0, FoodTarget = 0, WoodTarget = 0 },
                Body = BodyConfig.Realistic,
                Ranged = ranged,
                Grants = grants,
            }),
        };
        field.World.SubmitCommand(new FoundSettlementCommand(W, God, CommandModes.God, 10, 12, Faction.Human, "Ford"));
        field.Run(900);
        return field;
    }

    private static (int, int)[] Pen(int x, int y) =>
        (from dx in new[] { -1, 0, 1 } from dy in new[] { -1, 0, 1 } where dx != 0 || dy != 0 select (x + dx, y + dy)).ToArray();

    private static int Apart((int X, int Y) a, (int X, int Y) b) => Math.Abs(a.X - b.X) + Math.Abs(a.Y - b.Y);

    // Holds the wolf in place each tick and runs until it dies or `ticks` pass; returns the closest the guard came to it.
    private static int Fight(Field f, long guard, long wolf, int x, int y, int ticks)
    {
        int closest = int.MaxValue;
        for (int t = 0; t < ticks && !f.Dead(wolf); t++)
        {
            f.World.MoveForTest(wolf, x, y);
            f.Run(1);
            if (!f.Dead(wolf)) closest = Math.Min(closest, Apart(f.World.PositionOf(guard), (x, y)));
        }
        return closest;
    }

    private static void Aptitude()
    {
        foreach (ulong seed in new ulong[] { 1, 17, 0xDEADBEEF })
        {
            int bows = 0, crossbows = 0, n = 3000;
            for (long id = 1; id <= n; id++)
            {
                int roll = SimulationWorld.WeaponRoll(seed, id);
                Check(roll is >= 0 and < 100 && roll == SimulationWorld.WeaponRoll(seed, id), "a fixed roll in 0-99");
                if (roll < 33) bows++;
                else if (roll < 66) crossbows++;
            }
            int spears = n - bows - crossbows;
            foreach (var (name, count) in new[] { ("bows", bows), ("crossbows", crossbows), ("spears", spears) })
                Check(count is > 900 and < 1100, $"seed {seed}: about a third {name} ({count} of {n})");
        }
        Check(Enumerable.Range(1, 200).Count(id => SimulationWorld.WeaponRoll(1, id) != SimulationWorld.WeaponRoll(2, id)) > 150,
            "another world deals the talents afresh");

        var f = Make(RangedConfig.Realistic);
        long first = f.Guard(12, 12), second = f.Spawn(8, 12, Human);
        f.Run(40);
        Check(f.Details(second).Job != Job.Guard, "a town of two needs one guard");
        Check(f.Details(first).Weapon == f.World.WeaponAptitudeForTest(first) && f.Details(first).Weapon != Weapon.None,
            $"the guard carries its own aptitude's weapon ({f.Details(first).Weapon})");
        Check(f.Details(second).Weapon == Weapon.None, "nobody else carries one");
        long wolf = f.Spawn(30, 3, Wolf);
        Check(f.World.WeaponAptitudeForTest(wolf) == Weapon.None, "animals have no weapon talent");

        var off = Make(RangedConfig.Default);
        long spear = off.Guard(12, 12);
        Check(off.Details(spear).Weapon == Weapon.Spear, "with ranged weapons off every guard takes the spear");
    }

    private static void BowFromRange()
    {
        var f = Make(Bows);
        long guard = f.Guard(12, 12), wolf = f.Spawn(16, 12, Wolf);
        int closest = Fight(f, guard, wolf, 16, 12, 400);
        var shots = f.Shots(guard);
        Check(f.Dead(wolf) && f.Details(wolf).DeathCause == DeathCause.Combat, "the wolf is shot dead");
        Check(shots.Count == 5 && shots.All(s => s.Reason == (int)Weapon.Bow && s.Target == wolf), $"five arrows ({shots.Count})");
        Check(f.Hits(guard)[0].Amount == 200_000, $"an arrow takes 200,000 ({f.Hits(guard)[0].Amount})");
        Check(shots.All(s => s.Amount == 4), "every arrow loosed from four tiles off");
        Check(closest >= 4, $"it holds its ground ({closest} tiles at the closest)");
        for (int i = 1; i < shots.Count; i++)
            Check(shots[i].Tick - shots[i - 1].Tick >= 8, $"a bow reloads in 8 ticks ({shots[i].Tick - shots[i - 1].Tick})");
        Check(f.Events.Any(e => e.Kind == EventKinds.EntityDied && e.Target == wolf && e.Actor == guard), "the kill is the guard's");
    }

    private static void CrossbowHarderSlower()
    {
        var f = Make(Crossbows);
        long guard = f.Guard(12, 12), wolf = f.Spawn(16, 12, Wolf);
        Fight(f, guard, wolf, 16, 12, 400);
        var shots = f.Shots(guard);
        Check(f.Dead(wolf), "the wolf falls");
        Check(shots.Count == 3 && shots.All(s => s.Reason == (int)Weapon.Crossbow), $"three bolts ({shots.Count})");
        Check(f.Hits(guard)[0].Amount == 450_000, $"a bolt takes 450,000 ({f.Hits(guard)[0].Amount})");
        for (int i = 1; i < shots.Count; i++)
            Check(shots[i].Tick - shots[i - 1].Tick >= 24, $"a crossbow reloads in 24 ticks ({shots[i].Tick - shots[i - 1].Tick})");
    }

    private static void ClosesIn()
    {
        var f = Make(Bows);
        long guard = f.Guard(12, 12), wolf = f.Spawn(20, 12, Wolf); // eight tiles off, inside the grounds
        int closest = Fight(f, guard, wolf, 20, 12, 400);
        var shots = f.Shots(guard);
        Check(shots.Count > 0, "it shoots");
        Check(shots.All(s => s.Amount == 6), $"once in range, from six tiles ({string.Join(",", shots.Select(s => s.Amount))})");
        Check(closest == 6, $"and comes no closer ({closest})");
    }

    private static void BladeUpClose()
    {
        var f = Make(Bows);
        long guard = f.Guard(12, 12), wolf = f.Spawn(13, 12, Wolf);
        for (int t = 0; t < 200 && !f.Dead(wolf); t++)
        {
            var g = f.World.PositionOf(guard);
            f.World.MoveForTest(wolf, g.X + 1, g.Y); // always at arm's length
            f.Run(1);
        }
        Check(f.Hits(guard).Count > 0, "it fights");
        Check(f.Hits(guard)[0].Amount == 150_000, $"with a short blade, 150,000 ({f.Hits(guard)[0].Amount})");
        Check(f.Shots(guard).Count == 0, "and does not shoot at arm's length");
    }

    private static void BladeBetweenShots()
    {
        var f = Make(Crossbows);
        long guard = f.Guard(12, 12), wolf = f.Spawn(15, 12, Wolf);
        for (int t = 0; t < 60 && f.Shots(guard).Count == 0; t++)
        {
            f.World.MoveForTest(wolf, 15, 12);
            f.Run(1);
        }
        Check(f.Shots(guard).Count == 1, "a first bolt");
        long shotAt = f.Shots(guard)[0].Tick;
        var (gx, gy) = f.World.PositionOf(guard);
        long bladeAt = -1;
        for (int t = 0; t < 30 && bladeAt < 0; t++)
        {
            f.World.MoveForTest(wolf, gx + 1, gy); // the wolf comes right up
            f.Run(1);
            var shotTicks = f.Shots(guard).Select(s => s.Tick).ToHashSet();
            bladeAt = f.Hits(guard).Where(h => !shotTicks.Contains(h.Tick)).Select(h => h.Tick).DefaultIfEmpty(-1).First();
        }
        Check(bladeAt > 0 && bladeAt - shotAt < 24, $"the blade is out before the crossbow is loaded ({bladeAt - shotAt})");
        for (int t = 0; t < 60 && f.Shots(guard).Count < 2 && !f.Dead(wolf); t++)
        {
            f.World.MoveForTest(wolf, 15, 12); // and backs off again
            f.Run(1);
        }
        var shots = f.Shots(guard);
        Check(shots.Count == 2 && shots[1].Tick - shotAt >= 24, $"the next bolt still waits for the load ({(shots.Count == 2 ? shots[1].Tick - shotAt : -1)})");
    }

    private static void SpearsUnchanged()
    {
        foreach (var ranged in new[] { RangedConfig.Default, Spears })
        {
            var f = Make(ranged);
            long guard = f.Guard(12, 12), wolf = f.Spawn(16, 12, Wolf);
            int closest = Fight(f, guard, wolf, 16, 12, 400);
            Check(f.Dead(wolf) && f.Shots(guard).Count == 0, "the spear guard kills without a shot");
            Check(f.Hits(guard)[0].Amount == 350_000 && closest <= 1, $"at arm's length with 350,000 ({f.Hits(guard)[0].Amount})");
        }
    }

    private static void ValidTargets()
    {
        var f = Make(Bows);
        long guard = f.Guard(12, 12), mate = f.Spawn(15, 12, Human), pet = f.Spawn(12, 15, Wolf), dragon = f.Spawn(16, 16, Dragon);
        f.World.SetTamedForTest(pet, 1);
        f.World.MoveForTest(pet, 12, 15);
        f.World.MoveForTest(dragon, 16, 16);
        Check(!f.World.TryShootForTest(guard, mate), "no shot at a townmate");
        Check(!f.World.TryShootForTest(guard, pet), "nor at the town's own tamed wolf");
        Check(!f.World.TryShootForTest(mate, dragon), "only a guard with a bow or crossbow shoots");
        Check(f.World.TryShootForTest(guard, dragon), "a dragon in range is fair game");
        Check(f.World.ActionOf(dragon) == ActionKind.Defend, "and it turns on the shooter");
        f.Run(1);
        Check(f.Events.Any(e => e.Kind == EventKinds.Attacked && e.Actor == guard && e.Target == dragon && e.Amount == 50_000),
            "its hide turns three quarters of the arrow (200,000 x 25%)");
    }

    private static void OverTheRock()
    {
        var f = Make(Bows, rock: Pen(16, 12));
        long guard = f.Guard(12, 12), wolf = f.Spawn(16, 12, Wolf); // penned in rock, four tiles off
        f.Run(200);
        Check(f.Shots(guard).Count > 0, "it shoots over the rock");
        Check(!f.Events.Any(e => e.Kind == EventKinds.PathFailed && e.Actor == guard), "without looking for a way in");
    }

    private static void Strength()
    {
        var f = Make(Bows);
        long guard = f.Guard(12, 12);
        f.Spawn(16, 12, Wolf);
        f.Run(30);
        Check(f.Shots(guard).Count > 0, "a lone archer takes on a wolf");

        var g = Make(Bows);
        long archer = g.Guard(12, 12), dragon = g.Spawn(16, 14, Dragon);
        g.Run(60, () => g.World.MoveForTest(dragon, 16, 14));
        Check(g.Shots(archer).Count == 0, "but leaves a dragon alone");
        Check(g.Events.Any(e => e.Kind == EventKinds.TownAlarm && e.Actor == archer), "and raises the alarm");
    }

    private static CommandReason Do(Field f, GameCommand command)
    {
        var receipt = f.World.SubmitCommand(command);
        if (receipt.Status != "Queued") return Enum.Parse<CommandReason>(receipt.Reason);
        f.Run(1);
        return (CommandReason)f.Events.Single(e => e.CommandSequence == receipt.CommandSequence
            && e.Kind is EventKinds.CommandApplied or EventKinds.CommandRejected).Reason;
    }

    private static GameCommand Act(PlayerVerb verb, long target) => new InteractCommand(W, Player, CommandModes.Player, verb, target);

    private static void Possessed()
    {
        var f = Make(Crossbows, possess: true);
        long guard = f.Guard(12, 12);
        Check(Do(f, new PossessCommand(W, Player, CommandModes.Player, guard)) == CommandReason.None, "taken");
        long wolf = f.Spawn(15, 12, Wolf), near = f.Spawn(13, 12, Wolf);
        f.World.MoveForTest(wolf, 15, 12);
        f.World.MoveForTest(near, 13, 12);
        Check(f.World.ReadPlayerTarget(Player, PlayerVerb.Shoot) == wolf, "the controls offer the wolf in range, not the one at arm's length");
        Check(Do(f, Act(PlayerVerb.Shoot, near)) == CommandReason.InvalidTarget, "no shot at arm's length");
        f.World.MoveForTest(wolf, 15, 12);
        Check(Do(f, Act(PlayerVerb.Shoot, wolf)) == CommandReason.None, "a bolt");
        Check(f.Shots(guard).Count == 1 && f.Hits(guard)[0].Amount == 450_000, "struck with the crossbow's weight");
        long shotAt = f.Shots(guard)[0].Tick;
        f.World.MoveForTest(near, 13, 12);
        Check(Do(f, Act(PlayerVerb.Attack, near)) == CommandReason.TooSoon, "a moment to draw the blade");
        f.Run(2);
        f.World.MoveForTest(near, 13, 12);
        Check(Do(f, Act(PlayerVerb.Attack, near)) == CommandReason.None && f.Hits(guard)[^1].Tick == shotAt + 4,
            "the blade strikes four ticks after the bolt, long before the crossbow is loaded");
        f.Run(18);
        f.World.MoveForTest(wolf, 15, 12);
        Check(Do(f, Act(PlayerVerb.Shoot, wolf)) == CommandReason.TooSoon && f.World.LastCompletedTick == shotAt + 23, "still reloading");
        f.World.MoveForTest(wolf, 15, 12);
        Check(Do(f, Act(PlayerVerb.Shoot, wolf)) == CommandReason.None && f.Shots(guard)[1].Tick == shotAt + 24, "ready after 24 ticks");

        var s = Make(Spears, possess: true);
        long spear = s.Guard(12, 12);
        Do(s, new PossessCommand(W, Player, CommandModes.Player, spear));
        long target = s.Spawn(15, 12, Wolf);
        s.World.MoveForTest(target, 15, 12);
        Check(Do(s, Act(PlayerVerb.Shoot, target)) == CommandReason.InvalidTarget, "a spear guard has nothing to shoot with");
    }

    private static void ReloadCarriesOver()
    {
        var f = Make(Crossbows, possess: true);
        long guard = f.Guard(12, 12), a = f.Spawn(15, 12, Wolf), b = f.Spawn(15, 14, Wolf);
        for (int t = 0; t < 400 && !(f.Dead(a) && f.Dead(b)); t++)
        {
            if (!f.Dead(a)) f.World.MoveForTest(a, 15, 12);
            if (!f.Dead(b)) f.World.MoveForTest(b, 15, 14);
            f.Run(1);
        }
        var shots = f.Shots(guard);
        Check(f.Dead(a) && f.Dead(b) && shots.Select(s => s.Target).Distinct().Count() == 2, "both wolves shot dead");
        for (int i = 1; i < shots.Count; i++)
            Check(shots[i].Tick - shots[i - 1].Tick >= 24, $"no bolt before the last is reloaded, new foe or not ({shots[i].Tick - shots[i - 1].Tick})");

        f.Run(30); // the last bolt's reload runs out
        Check(Do(f, new PossessCommand(W, Player, CommandModes.Player, guard)) == CommandReason.None, "taken");
        long c = f.Spawn(15, 12, Wolf);
        f.World.MoveForTest(c, 15, 12);
        Check(Do(f, Act(PlayerVerb.Shoot, c)) == CommandReason.None, "the player looses a bolt");
        long playerShot = f.Shots(guard)[^1].Tick;
        Check(Do(f, new ReleaseCommand(W, Player, CommandModes.Player)) == CommandReason.None, "handed back");
        for (int t = 0; t < 60 && !f.Dead(c); t++)
        {
            f.World.MoveForTest(c, 15, 12);
            f.Run(1);
        }
        var own = f.Shots(guard).Where(s => s.Tick > playerShot).ToList();
        Check(own.Count > 0 && own[0].Tick - playerShot >= 24, $"the guard's own next bolt waits for that reload ({(own.Count > 0 ? own[0].Tick - playerShot : -1)})");
    }

    private static void MagicFirst()
    {
        var f = Make(Bows);
        long guard = f.Guard(12, 12), wolf = f.Spawn(15, 12, Wolf);
        f.World.SetSkillForTest(guard, Skill.Scholarship, 10_000);
        f.World.SetManaForTest(guard, 80); // two bolts' worth; the next 40 takes 800 ticks to come back
        Fight(f, guard, wolf, 15, 12, 300);
        var mine = f.Events.Where(e => e.Actor == guard && (e.Kind == EventKinds.Shot
            || e.Kind == EventKinds.SpellCast && e.Reason == (int)Spell.Firebolt)).ToList();
        Check(f.Dead(wolf), "the wolf is dead");
        Check(mine.Count(e => e.Kind == EventKinds.SpellCast) == 2, "both bolts' worth of mana spent on Firebolt");
        Check(mine.Take(2).All(e => e.Kind == EventKinds.SpellCast), "Firebolt first, while the mana lasts");
        Check(mine.Skip(2).Any() && mine.Skip(2).All(e => e.Kind == EventKinds.Shot), "then arrows");
    }

    private static void SaveLoad()
    {
        foreach (var ranged in new[] { Bows, Crossbows, RangedConfig.Realistic })
        {
            var f = Make(ranged);
            f.Guard(12, 12);
            f.Spawn(18, 13, Wolf);
            f.Spawn(14, 6, Wolf);
            for (int i = 0; i < 300; i++)
            {
                using var stream = new MemoryStream();
                f.World.Save(stream);
                stream.Position = 0;
                var copy = SimulationWorld.Load(stream);
                Check(copy.StateHash() == f.World.StateHash(), $"loads the same at {i}");
                f.Run(1);
                copy.Step();
                Check(copy.StateHash() == f.World.StateHash(), $"continues the same at {i}");
            }
            Check(f.Events.Any(e => e.Kind == EventKinds.Shot) || ranged == RangedConfig.Realistic, "the fight had shots in it");
        }
    }
}
