using FantasyWorld.Simulation;
using System.Collections.Immutable;
using static FantasyWorld.Simulation.SpeciesCatalog;

/// <summary>T020 possession: the player takes over a body, acts under the AI's rules, and hands the same creature back.</summary>
internal static class T020Tests
{
    private const long God = 7, Player = 8, Other = 9;
    private static readonly WorldId W = new(1);

    public static (string, Action)[] Cases =>
    [
        ("T020 only a Player command with the Possess grant takes a body; one holder per body, one body per holder", Authority),
        ("T020 a possessed creature takes no decision of its own through hunger, night, alarm or attack; release resumes it", Suspended),
        ("T020 moving is one tile at the body's own speed, onto passable ground only", Moving),
        ("T020 playing the dragon: attack, eat the kill, rest; invalid targets cost nothing", Dragon),
        ("T020 death while possessed releases the body with the reason", Death),
        ("T020 save and load every tick with commands queued, a switch and a death continue identically", SaveLoad),
        ("T020 leaving and retaking skips no delay; feeding and eating keep their pace; a mage can heal itself", Pace),
        ("T020 taking over a sleeper, reader, builder, carrier or the feverish saves, loads and releases cleanly", Busy),
        ("T020 nobody counts on a possessed defender, and a possessed trader keeps a loadable state", Others),
    ];

    private static void Check(bool ok, string message)
    {
        if (!ok) throw new Exception(message);
    }

    private static SimulationWorld Open(VitalsConfig? vitals = null)
    {
        const int width = 40, height = 20;
        var rows = Enumerable.Range(0, height).Select(y => y == 0 || y == height - 1 ? new string('^', width) : "^" + new string('.', width - 2) + "^").ToArray();
        rows[10] = rows[10][..20] + "^" + rows[10][21..];
        return new SimulationWorld(new SimulationOptions
        {
            WorldId = W, Seed = 5, MapWidth = width, MapHeight = height, Map = MapOverride.FromRows(rows, []),
            Species = Default, Calendar = new CalendarConfig(200, 7),
            Vitals = vitals ?? new VitalsConfig(0, 0, 0, 0, 0, 250_000, 100_000, 4),
            Settlements = SettlementConfig.Default with { FarmPlots = 0, HouseCost = 0 },
            Body = BodyConfig.Realistic,
            Grants = ImmutableSortedDictionary<long, AuthorityGrant>.Empty
                .Add(God, AuthorityGrant.God).Add(Player, AuthorityGrant.Possess).Add(Other, AuthorityGrant.Possess),
        });
    }

    private static long Spawn(SimulationWorld w, int x, int y, int species = Human)
    {
        var before = w.LivePositionsForTest().Select(p => p.Id).ToHashSet();
        w.SubmitCommand(new SpawnEntityCommand(W, God, CommandModes.God, x, y, species, Sex.Male));
        w.Step();
        return w.LivePositionsForTest().Select(p => p.Id).Single(i => !before.Contains(i));
    }

    private static List<WorldEvent> Events(SimulationWorld w)
    {
        var all = new List<WorldEvent>();
        long cursor = 0;
        for (var page = w.ReadEvents(0, 256); page.Records.Length > 0; page = w.ReadEvents(cursor, 256))
        {
            all.AddRange(page.Records);
            cursor = page.NextCursor;
        }
        return all;
    }

    // Submits, steps once and returns the outcome of that command.
    private static CommandReason Do(SimulationWorld w, GameCommand command)
    {
        var receipt = w.SubmitCommand(command);
        if (receipt.Status != "Queued") return Enum.Parse<CommandReason>(receipt.Reason);
        w.Step();
        return (CommandReason)Events(w).Single(e => e.CommandSequence == receipt.CommandSequence
            && e.Kind is EventKinds.CommandApplied or EventKinds.CommandRejected).Reason;
    }

    private static GameCommand Take(long id, long issuer = Player) => new PossessCommand(W, issuer, CommandModes.Player, id);
    private static GameCommand Free(long issuer = Player) => new ReleaseCommand(W, issuer, CommandModes.Player);
    private static GameCommand Go(int dx, int dy, long issuer = Player) => new MoveCommand(W, issuer, CommandModes.Player, dx, dy);
    private static GameCommand Act(PlayerVerb verb, long target = 0, long issuer = Player) => new InteractCommand(W, issuer, CommandModes.Player, verb, target);
    private static EntityDetails Details(SimulationWorld w, long id) => w.ReadEntityDetails(W, new EntityId(id))!;

    private static void Authority()
    {
        var w = Open();
        long a = Spawn(w, 5, 5), b = Spawn(w, 8, 5);
        Check(Do(w, new PossessCommand(W, God, CommandModes.God, a)) == CommandReason.Unauthorized, "God does not imply possession");
        Check(Do(w, new PossessCommand(W, Player, CommandModes.God, a)) == CommandReason.Unauthorized, "wrong mode");
        Check(Do(w, new SpawnEntityCommand(W, Player, CommandModes.Player, 3, 3, Human)) == CommandReason.Unauthorized, "possessing grants no God tool");
        Check(Do(w, Go(1, 0)) == CommandReason.NotPossessing, "nothing held yet");
        Check(Do(w, Take(999)) == CommandReason.UnknownEntity, "unknown body");
        Check(Do(w, Take(a)) == CommandReason.None && w.ReadPossession(Player) == a, "taken");
        Check(Do(w, Take(a, Other)) == CommandReason.AlreadyPossessed, "one holder per body");
        Check(Do(w, Take(b)) == CommandReason.None && w.ReadPossession(Player) == b, "switched");
        Check(Events(w).Any(e => e.Kind == EventKinds.Released && e.Target == a && e.Reason == (int)ReleaseReason.Switched), "the first one is handed back");
        Check(Do(w, Take(a, Other)) == CommandReason.None, "and free for another player");
        Check(Do(w, Free()) == CommandReason.None && w.ReadPossession(Player) == 0 && w.ReadPossession(Other) == a, "released");
        Check(Do(w, Free()) == CommandReason.NotPossessing, "nothing to release");
    }

    private static void Suspended()
    {
        var w = Open(new VitalsConfig(2000, 2000, 0, 0, 0, 250_000, 100_000, 4));
        w.SubmitCommand(new FoundSettlementCommand(W, God, CommandModes.God, 8, 8, Faction.Human, "Town"));
        w.Step();
        long me = Spawn(w, 8, 8), friend = Spawn(w, 9, 8), wolf = Spawn(w, 12, 12, Wolf);
        Check(Do(w, Take(me)) == CommandReason.None, "taken");
        long from = w.LastCompletedTick;
        var before = Details(w, me);
        w.HitForTest(wolf, me);
        w.SetAlarmForTest(1, wolf);
        for (int i = 0; i < 400; i++) w.Step(); // two days: nights, hunger, an alarm
        var events = Events(w);
        Check(!events.Any(e => e.Tick > from && e.Kind == EventKinds.ActionStarted && e.Actor == me), "no decision of its own");
        Check(events.Any(e => e.Tick > from && e.Kind == EventKinds.ActionStarted && e.Actor == friend), "others carry on");
        var after = Details(w, me);
        Check(after.X == before.X && after.Y == before.Y, "stays where the player left it");
        Check(after.Hunger > before.Hunger, "the body goes on");
        Check(Do(w, Free()) == CommandReason.None, "released");
        long released = w.LastCompletedTick;
        for (int i = 0; i < 40; i++) w.Step();
        Check(Events(w).Any(e => e.Tick > released && e.Kind == EventKinds.ActionStarted && e.Actor == me), "the AI resumes");
        Check(Details(w, me).SettlementId == 1 && Details(w, me).BirthTick == before.BirthTick, "the same person");
    }

    private static void Moving()
    {
        var w = Open();
        long id = Spawn(w, 19, 10);
        Do(w, Take(id));
        Check(Do(w, Go(1, 0)) == CommandReason.Impassable, "a mountain");
        Check(Do(w, new MoveCommand(W, Player, CommandModes.Player, 1, 1)) == CommandReason.InvalidCommand, "no diagonals");
        Check(Do(w, new MoveCommand(W, Player, CommandModes.Player, int.MinValue, 0)) == CommandReason.InvalidCommand, "no leaps");
        Check(Do(w, Go(-1, 0)) == CommandReason.None && Details(w, id).X == 18, "one tile");
        Check(Do(w, Go(-1, 0)) == CommandReason.TooSoon && Details(w, id).X == 18, "walking takes time");
        for (int i = 0; i < Default[Human].MoveTicksPerTile; i++) w.Step();
        Check(Do(w, Go(0, -1)) == CommandReason.None && Details(w, id).Y == 9, "and then again");
    }

    private static void Dragon()
    {
        var w = Open(new VitalsConfig(500, 0, 0, 0, 0, 250_000, 100_000, 4));
        long dragon = Spawn(w, 10, 5, SpeciesCatalog.Dragon), sheep = Spawn(w, 11, 5, Sheep), far = Spawn(w, 30, 15, Sheep);
        Check(Do(w, Take(dragon)) == CommandReason.None, "play as the dragon");
        for (int i = 0; i < 200; i++) w.Step();
        Check(Do(w, Act(PlayerVerb.Attack, far)) == CommandReason.InvalidTarget, "out of reach");
        Check(Do(w, Act(PlayerVerb.Firebolt, sheep)) == CommandReason.InvalidTarget, "a dragon knows no spells");
        Check(Do(w, Act(PlayerVerb.Attack, dragon)) == CommandReason.InvalidTarget, "not itself");
        w.MoveForTest(sheep, 11, 5);
        Check(w.ReadPlayerTarget(Player, PlayerVerb.Attack) == sheep && w.ReadPlayerTarget(Player, PlayerVerb.Firebolt) == 0
              && w.ReadPlayerTarget(Other, PlayerVerb.Attack) == 0, "the target on offer");
        Check(Do(w, Act(PlayerVerb.Attack, sheep)) == CommandReason.None, "bite");
        Check(Details(w, sheep).Health < VitalsConfig.MaxHealth, "it hurts");
        for (int i = 0; i < 40 && Details(w, sheep).LifeState == LifeStates.Alive; i++)
        {
            w.MoveForTest(sheep, 11, 5);
            Do(w, Act(PlayerVerb.Attack, sheep));
        }
        Check(Details(w, sheep).LifeState == LifeStates.Dead && Details(w, sheep).DeathCause == DeathCause.Combat
              || Details(w, sheep).DeathCause == DeathCause.Predation, "killed");
        for (int i = 0; i < 4; i++) w.Step(); // the bite is not over yet
        long hungry = Details(w, dragon).Hunger;
        Check(Do(w, Act(PlayerVerb.Eat)) == CommandReason.None && Details(w, dragon).Hunger < hungry, "eats the kill");
        Check(Do(w, Act(PlayerVerb.Rest)) == CommandReason.None, "lies down");
        Check(Do(w, Act(PlayerVerb.Rest)) == CommandReason.NotNeeded, "already lying");
        Check(w.ReadSnapshot().Chunks.SelectMany(c => c).Single(r => r.Id.Value == dragon).Action == (int)ActionKind.Rest, "shown resting");
        Check(Do(w, Go(0, 1)) == CommandReason.None, "gets up and walks");
        Check(w.ReadSnapshot().Chunks.SelectMany(c => c).Single(r => r.Id.Value == dragon).Action == (int)ActionKind.Idle, "on its feet");
    }

    private static void Death()
    {
        var w = Open();
        long id = Spawn(w, 10, 5);
        Do(w, Take(id));
        w.KillForTest(id);
        Check(w.ReadPossession(Player) == 0, "no body any more");
        w.Step();
        Check(Events(w).Any(e => e.Kind == EventKinds.Released && e.Target == id && e.Reason == (int)ReleaseReason.Died), "told why");
        Check(Do(w, Go(1, 0)) == CommandReason.NotPossessing, "no walking dead");
        Check(Do(w, Take(id)) == CommandReason.ActorDead, "no taking the dead");
    }

    private static void SaveLoad()
    {
        var w = Open(new VitalsConfig(1000, 1000, 400, 800, 100, 250_000, 100_000, 4));
        w.SubmitCommand(new FoundSettlementCommand(W, God, CommandModes.God, 8, 8, Faction.Human, "Town"));
        w.Step();
        long me = Spawn(w, 8, 8), friend = Spawn(w, 9, 8), dragon = Spawn(w, 14, 8, SpeciesCatalog.Dragon);
        for (int t = 0; t < 400; t++)
        {
            GameCommand? command = t switch
            {
                5 => Take(me), 100 => Take(dragon), 300 => Free(),
                _ when t % 37 == 11 => Act(PlayerVerb.Rest),
                _ when t % 11 == 3 => Act(PlayerVerb.Attack, friend),
                _ when t % 4 == 0 => Go(t % 8 == 0 ? 1 : -1, 0),
                _ => null,
            };
            if (command is not null) w.SubmitCommand(command);
            if (t == 200) w.KillForTest(dragon);
            using var stream = new MemoryStream();
            w.Save(stream); // with the command still queued
            stream.Position = 0;
            var copy = SimulationWorld.Load(stream);
            w.Step();
            copy.Step();
            Check(copy.StateHash() == w.StateHash(), $"same after loading at step {t}");
        }
    }

    private static void Pace()
    {
        var w = Open(new VitalsConfig(0, 3000, 0, 0, 0, 250_000, 100_000, 4));
        w.SubmitCommand(new FoundSettlementCommand(W, God, CommandModes.God, 8, 8, Faction.Human, "Town"));
        w.Step();
        long guard = Spawn(w, 5, 5), me = Spawn(w, 8, 8), sheep = Spawn(w, 30, 15, Deer); // the first one keeps watch, so "me" may feed animals
        w.SetStorageForTest(1, 100, 0, 0);
        for (int i = 0; i < 100; i++) w.Step();
        Do(w, Take(me));

        // One tick: step, leave, retake, step again.
        w.SubmitCommand(Go(1, 0));
        w.SubmitCommand(Free());
        w.SubmitCommand(Take(me));
        w.SubmitCommand(Go(1, 0));
        int x = Details(w, me).X;
        w.Step();
        Check(Details(w, me).X == x + 1, "one step, however the keys are juggled");

        w.MoveForTest(me, 8, 8); // at the town store
        w.SetHungerForTest(me, 1_000_000 - 1);
        Check(Do(w, Act(PlayerVerb.Eat)) == CommandReason.None, "eats from the store");
        long hunger = Details(w, me).Hunger;
        Check(Do(w, Act(PlayerVerb.Eat)) == CommandReason.TooSoon && Details(w, me).Hunger >= hunger, "one mouthful at a time");

        for (int i = 0; i < 10; i++) w.Step();
        var here = Details(w, me);
        w.MoveForTest(sheep, here.X + 1, here.Y);
        Check(Do(w, Act(PlayerVerb.Feed, sheep)) == CommandReason.None, "fed once");
        for (int i = 0; i < 10; i++) w.Step();
        w.MoveForTest(sheep, here.X + 1, here.Y);
        long food = w.ReadSettlements()[0].Food;
        Check(Do(w, Act(PlayerVerb.Feed, sheep)) == CommandReason.TooSoon && w.ReadSettlements()[0].Food == food, "no faster than the AI");

        w.SetSkillForTest(me, Skill.Scholarship, 1_000_000);
        w.SetManaForTest(me, 100);
        w.SetHealthForTest(me, 300_000);
        Check(w.ReadPlayerTarget(Player, PlayerVerb.Heal) == me, "nobody else to heal");
        w.SetAttackReadyForTest(me, w.LastCompletedTick + 5);
        Check(Do(w, Act(PlayerVerb.Heal, me)) == CommandReason.TooSoon, "a cast the AI just made still counts");
        for (int i = 0; i < 6; i++) w.Step();
        Check(Do(w, Act(PlayerVerb.Heal, me)) == CommandReason.None && Details(w, me).Health > 300_000, "heals itself");
    }

    // Saves, loads, then runs both worlds side by side.
    private static void SameAfterLoading(SimulationWorld w, long id, string what)
    {
        using var stream = new MemoryStream();
        w.Save(stream);
        stream.Position = 0;
        var copy = SimulationWorld.Load(stream);
        for (int i = 0; i < 20; i++)
        {
            Check(copy.StateHash() == w.StateHash() && Details(copy, id).Health == Details(w, id).Health, $"{what}: same {i} ticks after loading");
            w.Step();
            copy.Step();
        }
    }

    private static SimulationWorld Village(int houseCost)
    {
        var rows = Enumerable.Range(0, 20).Select(y => y is 0 or 19 ? new string('^', 40) : "^" + new string('.', 38) + "^").ToArray();
        var w = new SimulationWorld(new SimulationOptions
        {
            WorldId = W, Seed = 5, MapWidth = 40, MapHeight = 20, Map = MapOverride.FromRows(rows, []),
            Species = Default, Calendar = new CalendarConfig(200, 7), Vitals = new VitalsConfig(0, 0, 0, 0, 100, 250_000, 100_000, 4),
            Settlements = SettlementConfig.Default with { FarmPlots = 0, HouseCost = houseCost },
            Body = BodyConfig.Realistic, Disease = DiseaseConfig.Realistic with { IncubationTicks = 5 },
            Grants = ImmutableSortedDictionary<long, AuthorityGrant>.Empty.Add(God, AuthorityGrant.God).Add(Player, AuthorityGrant.Possess),
        });
        w.SubmitCommand(new FoundSettlementCommand(W, God, CommandModes.God, 8, 8, Faction.Human, "Town"));
        w.Step();
        return w;
    }

    private static void TakeThenRelease(SimulationWorld w, long id, string what)
    {
        Check(Do(w, Take(id)) == CommandReason.None, $"{what}: taken");
        SameAfterLoading(w, id, what);
        Check(Do(w, Free()) == CommandReason.None, $"{what}: released");
        SameAfterLoading(w, id, what + " released");
    }

    private static void Busy()
    {
        var night = Village(0);
        long sleeper = Spawn(night, 8, 8);
        Spawn(night, 9, 8);
        long other = Spawn(night, 10, 8);
        long[] people = [sleeper, other];
        for (int i = 0; i < 400 && !people.Any(night.IsAsleepForTest); i++) night.Step();
        long asleep = people.First(night.IsAsleepForTest);
        TakeThenRelease(night, asleep, "sleeper");

        var day = Village(0);
        day.SetStorageForTest(1, 10_000, 10_000, 0); // nothing to do for the town
        Spawn(day, 5, 5); // keeps watch
        long reader = Spawn(day, 8, 8);
        while (day.LastCompletedTick % 200 != 90) day.Step(); // midday: nobody is asleep
        day.MoveForTest(reader, 8, 8);
        Check(day.ForceStartForTest(reader, ActionKind.Read), "starts reading");
        for (int i = 0; i < 5; i++) day.Step();
        Check(day.ActionOf(reader) == ActionKind.Read, $"still reading ({day.ActionOf(reader)})");
        TakeThenRelease(day, reader, "reader");

        var site = Village(20);
        site.SetStorageForTest(1, 10_000, 10_000, 0); // wood to spare and no other work
        Spawn(site, 5, 5);
        Spawn(site, 8, 8);
        for (int i = 0; i < 400 && !Events(site).Any(e => e.Kind == EventKinds.HouseStarted); i++) site.Step();
        long marked = Events(site).First(e => e.Kind == EventKinds.HouseStarted).Actor;
        for (int i = 0; i < 12; i++) site.Step();
        TakeThenRelease(site, marked, "builder");

        var road = Village(0);
        Spawn(road, 5, 5);
        long carrier = Spawn(road, 20, 10);
        road.SetCarryForTest(carrier, ResourceKind.Wood, 3);
        TakeThenRelease(road, carrier, "carrier");

        var sick = Village(0);
        long ill = Spawn(sick, 8, 8);
        sick.InfectForTest(ill);
        for (int i = 0; i < 120; i++) sick.Step();
        Check(sick.IllnessForTest(ill) == Illness.Ill, "feverish");
        TakeThenRelease(sick, ill, "fever");
    }

    private static void Others()
    {
        var w = Open();
        w.SubmitCommand(new FoundSettlementCommand(W, God, CommandModes.God, 8, 8, Faction.Human, "Town"));
        w.Step();
        long ally = Spawn(w, 9, 8), me = Spawn(w, 8, 8), wolf = Spawn(w, 14, 8, Wolf);
        w.SetBraveryForTest(me, 900);
        Check(w.CountsAsDefenderForTest(ally, me, wolf), "counted while the AI runs it");
        Do(w, Take(me));
        Check(!w.CountsAsDefenderForTest(ally, me, wolf), "not counted while played");
        Do(w, Free());
        w.SetTradeStateForTest(me, 0, true, WorkGoal.ReturnHome);
        Check(Details(w, me).Job != Job.Guard, "the other one keeps watch");
        w.SetSettlementCountersForTest(1, 2, 1, 1);
        Check(Do(w, Take(me)) == CommandReason.None, "taken on a trip");
        using var stream = new MemoryStream();
        w.Save(stream);
        stream.Position = 0;
        Check(SimulationWorld.Load(stream).StateHash() == w.StateHash(), "loads");
    }
}
