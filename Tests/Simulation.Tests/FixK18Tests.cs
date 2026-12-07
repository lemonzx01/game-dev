using FantasyWorld.Simulation;
using System.Collections.Immutable;
using static FantasyWorld.Simulation.SpeciesCatalog;

/// <summary>FIX-K18 (Body on): a defender walks round to a foe, and leaves one that cannot be walked to. docs/reports/FIX-K18.md.</summary>
internal static class FixK18Tests
{
    private const long God = 7;
    private static readonly WorldId W = new(1);

    public static (string, Action)[] Cases =>
    [
        ("K18 a guard leaves a foe it cannot walk to, and does not keep coming back", GivesUp),
        ("K18 a defender walks round a U of rock and fights", RoundTheRock),
        ("K18 a caster who cannot walk there keeps casting", CasterKeepsCasting),
        ("K18 a dragon struck from out of reach stops retaliating", DragonLetsGo),
        ("K18 once the way opens the defence resumes", ResumesWhenOpen),
        ("K18 a tamed beast outside its grounds does not search the same barred way again and again", LeashedOutside),
        ("K18 one foe out of reach does not make a guard drop the one it is fighting", KeepsTheFight),
        ("K18 a distant foe with a rock in the way is walked to, not written off", FarWithRock),
        ("K18 a foe far beyond sight with a rock in the way is still not written off", VeryFarWithRock),
        ("K18 save and load on every tick of search, walk and wait continue identically", SaveLoad),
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

        public void Open(int x, int y) => World.SubmitCommand(new SetTerrainCommand(W, God, CommandModes.God, x, y, Terrain.Grass));
        public int Hits(long by) => Events.Count(e => e.Kind == EventKinds.Attacked && e.Actor == by);
        public int Starts(long by) => Events.Count(e => e.Kind == EventKinds.ActionStarted && e.Actor == by && e.Reason == (int)ActionKind.Defend);
    }

    // 40x24 grass, a town at (10,12), mid-morning, needs frozen. `rock` tiles are mountain.
    private static Field Make(params (int X, int Y)[] rock)
    {
        var rows = Enumerable.Range(0, 24).Select(y => y is 0 or 23 ? new string('^', 40) : "^" + new string('.', 38) + "^").ToArray();
        foreach (var (x, y) in rock) rows[y] = rows[y][..x] + "^" + rows[y][(x + 1)..];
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
                Grants = ImmutableSortedDictionary<long, AuthorityGrant>.Empty.Add(God, AuthorityGrant.God),
            }),
        };
        field.World.SubmitCommand(new FoundSettlementCommand(W, God, CommandModes.God, 10, 12, Faction.Human, "Ford"));
        field.Run(900);
        return field;
    }

    private static (int, int)[] Pen(int x, int y) =>
        (from dx in new[] { -1, 0, 1 } from dy in new[] { -1, 0, 1 } where dx != 0 || dy != 0 select (x + dx, y + dy)).ToArray();

    private static void GivesUp()
    {
        var f = Make(Pen(17, 12));
        long guard = f.Spawn(12, 12, Human);
        f.Spawn(17, 12, Wolf);
        int defending = 0;
        f.Run(900, () => { if (f.World.ActionOf(guard) == ActionKind.Defend) defending++; });
        Check(f.Starts(guard) is >= 1 and <= 4, $"tries, then waits before trying again ({f.Starts(guard)} starts)");
        Check(defending < 100, $"spends little of its time on it ({defending} of 900 ticks)");
    }

    private static (int, int)[] Cup => [(13, 9), (13, 10), (13, 11), (13, 12), (13, 13), (13, 14), (13, 15), (11, 9), (12, 9), (11, 15), (12, 15)];

    private static void RoundTheRock()
    {
        var f = Make(Cup);
        long guard = f.Spawn(12, 12, Human);
        long wolf = f.Spawn(16, 12, Wolf);
        for (int t = 0; t < 600 && f.Hits(guard) == 0; t++)
        {
            f.World.MoveForTest(wolf, 16, 12); // it stays put, so the guard must make the journey
            f.Run(1);
        }
        Check(f.Hits(guard) > 0, $"the guard gets round and strikes (stands at {f.World.PositionOf(guard)})");
    }

    private static void CasterKeepsCasting()
    {
        var f = Make(Pen(16, 12));
        long mage = f.Spawn(12, 12, Human);
        f.World.SetSkillForTest(mage, Skill.Scholarship, 100_000);
        f.World.SetManaForTest(mage, 100);
        f.Spawn(16, 12, Wolf);
        f.Run(120);
        Check(f.Events.Any(e => e.Kind == EventKinds.SpellCast && e.Actor == mage), "it casts over the rock");
    }

    private static void DragonLetsGo()
    {
        var f = Make(Pen(24, 12));
        long dragon = f.Spawn(24, 12, Dragon);
        long human = f.Spawn(30, 5, Human);
        f.World.HitForTest(human, dragon);
        Check(f.World.ActionOf(dragon) == ActionKind.Defend, "it turns on the attacker");
        f.Run(30);
        Check(f.World.ActionOf(dragon) != ActionKind.Defend, "and gives that up when there is no way to them");
        f.World.HitForTest(human, dragon);
        Check(f.World.ActionOf(dragon) != ActionKind.Defend, "a second blow from out there does not restart it");
    }

    private static void ResumesWhenOpen()
    {
        var f = Make(Pen(15, 12));
        long guard = f.Spawn(11, 12, Human);
        f.Spawn(15, 12, Wolf);
        f.Run(60);
        Check(f.Hits(guard) == 0, "no way in yet");
        f.Open(14, 12);
        f.Run(900);
        Check(f.Hits(guard) > 0, "once there is one, the guard goes");
    }

    private static void LeashedOutside()
    {
        var f = Make();
        long dragon = f.Spawn(24, 12, Dragon), wolf = f.Spawn(24, 15, Wolf);
        f.World.SetTamedForTest(dragon, 1);
        f.World.MoveForTest(dragon, 24, 12);
        f.World.MoveForTest(wolf, 24, 15);
        f.World.HitForTest(wolf, dragon);
        Check(f.World.ActionOf(dragon) == ActionKind.Defend, "it turns on the wolf");
        for (int t = 0; t < 30 && f.World.ActionOf(dragon) == ActionKind.Defend; t++)
        {
            f.World.MoveForTest(wolf, 24, 15);
            f.Run(1);
        }
        Check(f.World.ActionOf(dragon) != ActionKind.Defend, $"its leash bars the way, so it lets go (at {f.World.PositionOf(dragon)})");
    }

    // MoveForTest ends the moved creature's action, so only the wolves are moved once the fight is on.
    private static void KeepsTheFight()
    {
        var f = Make(Pen(14, 12));
        long guard = f.Spawn(12, 12, Human);
        f.Spawn(14, 12, Wolf); // penned
        f.Run(40);
        var at = f.World.PositionOf(guard);
        long loose = f.Spawn(at.X, at.Y + 1, Wolf); // beside the guard: the nearer of the two, so it is taken on
        for (int t = 0; t < 60 && f.World.ActionOf(guard) != ActionKind.Defend; t++)
        {
            f.World.MoveForTest(loose, at.X, at.Y + 1);
            f.Run(1);
        }
        Check(f.World.ActionOf(guard) == ActionKind.Defend, "fighting the loose wolf");
        int dropped = 0;
        for (int t = 0; t < 80; t++)
        {
            var g = f.World.PositionOf(guard);
            f.World.MoveForTest(loose, 12, g.Y <= 12 ? g.Y + 7 : g.Y - 7); // always well off, the penned one always nearer
            f.Run(1);
            if (f.World.ActionOf(guard) != ActionKind.Defend) dropped++;
        }
        Check(dropped <= 5, $"stays after the wolf it can reach ({dropped} of 80 ticks off the fight)");
    }

    private static void FarWithRock()
    {
        var f = Make((5, 12));
        long guard = f.Spawn(4, 12, Human), wolf = f.Spawn(17, 12, Wolf);
        for (int t = 0; t < 600 && f.Hits(guard) == 0; t++)
        {
            f.World.MoveForTest(wolf, 17, 12);
            f.Run(1);
        }
        Check(f.Hits(guard) > 0, $"the guard gets there (stands at {f.World.PositionOf(guard)})");
        Check(!f.Events.Any(e => e.Kind == EventKinds.PathFailed && e.Actor == guard), "without ever calling it unreachable");
    }

    private static void VeryFarWithRock()
    {
        var f = Make((9, 12));
        long dragon = f.Spawn(8, 12, Dragon), human = f.Spawn(32, 12, Human);
        f.World.MoveForTest(dragon, 8, 12);
        f.World.MoveForTest(human, 32, 12);
        f.World.HitForTest(human, dragon);
        for (int t = 0; t < 40 && f.World.ActionOf(dragon) == ActionKind.Defend && f.World.PositionOf(dragon).X <= 10; t++)
        {
            f.World.MoveForTest(human, 32, 12);
            f.Run(1);
        }
        Check(f.World.PositionOf(dragon).X > 10, $"it goes round the rock after them (at {f.World.PositionOf(dragon)}, {f.World.ActionOf(dragon)})");
    }

    private static void SaveLoad()
    {
        foreach (var f in new[] { Make(Cup), Make(Pen(16, 12)) })
        {
            f.Spawn(12, 12, Human);
            f.Spawn(16, 12, Wolf);
            for (int i = 0; i < 500; i++)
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
        }
    }
}
