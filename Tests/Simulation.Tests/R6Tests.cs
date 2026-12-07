using FantasyWorld.Simulation;
using System.Collections.Immutable;
using static FantasyWorld.Simulation.SpeciesCatalog;

/// <summary>R6 disease and wounds: one fever from wounds, rot and outbreaks; it spreads, drains, passes and leaves immunity.</summary>
internal static class R6Tests
{
    private const long God = 7;
    private const int Day = 200;
    private static readonly WorldId W = new(1);

    // Passes every 10 ticks, 20 ticks of incubation, 100 of fever, 300 of immunity; nothing spreads unless a test asks.
    private static readonly DiseaseConfig Quiet = new(Enabled: true, IntervalTicks: 10, IncubationTicks: 20, IllTicks: 100,
        ImmunityTicks: 300, FeverDamage: 100_000, FedDamagePercent: 100, FloorHealth: 300_000, SpreadPerMille: 0, WoundPerMille: 0,
        CarcassPerMille: 0, OutbreakPerMille: 0, HealShortenTicks: 40);

    public static (string, Action)[] Cases =>
    [
        ("R6 a fever incubates, drains down to the floor, passes and leaves immunity", Course),
        ("R6 only a hungry or thirsty creature can die of the fever", WeakDie),
        ("R6 it spreads from the ill to their own kind nearby, not from the incubating", Contagion),
        ("R6 a bad wound or a rotting carcass starts it, never in meat eaters", WoundAndRot),
        ("R6 a town outbreak picks one member at the end of the day", Outbreak),
        ("R6 Heal reaches a feverish townmate and shortens the fever", Healing),
        ("R6 a cure at the very start still leaves a fever that was seen", HealedAtOnset),
        ("R6 the feverish rest but still drink", RestAndDrink),
        ("R6 save and load mid-incubation, mid-fever and immune continue identically; off means never", SaveLoad),
    ];

    private static void Check(bool ok, string message)
    {
        if (!ok) throw new Exception(message);
    }

    private static SimulationWorld Open(DiseaseConfig disease, VitalsConfig? vitals = null, bool water = false)
    {
        const int width = 40, height = 20;
        var rows = Enumerable.Range(0, height).Select(y => y == 0 || y == height - 1 ? new string('^', width) : "^" + new string('.', width - 2) + "^").ToArray();
        ResourcePlacement[] resources = water ? [new(12, 10, ResourceKind.Water, 500)] : [];
        if (water) rows[10] = rows[10][..12] + "~" + rows[10][13..];
        var world = new SimulationWorld(new SimulationOptions
        {
            WorldId = W, Seed = 5, MapWidth = width, MapHeight = height, Map = MapOverride.FromRows(rows, resources),
            Species = Default, Calendar = new CalendarConfig(Day, 7),
            Vitals = vitals ?? new VitalsConfig(0, 0, 0, 0, 0, 250_000, 100_000, 4),
            Mind = MindConfig.Default with { FatiguePerTick = 0 },
            Settlements = SettlementConfig.Default with { FarmPlots = 0, HouseCost = 0 },
            Ecology = EcologyConfig.Default with { CarcassDecayTicks = 100 },
            Disease = disease,
            Grants = ImmutableSortedDictionary<long, AuthorityGrant>.Empty.Add(God, AuthorityGrant.God),
        });
        return world;
    }

    private static long Spawn(SimulationWorld w, int x, int y, int species = Human)
    {
        var before = w.LivePositionsForTest().Select(p => p.Id).ToHashSet();
        w.SubmitCommand(new SpawnEntityCommand(W, God, CommandModes.God, x, y, species, Sex.Male));
        w.Step();
        return w.LivePositionsForTest().Select(p => p.Id).Single(i => !before.Contains(i));
    }

    private static void RunTo(SimulationWorld w, long tick)
    {
        while (w.LastCompletedTick < tick) w.Step();
    }

    private static long Health(SimulationWorld w, long id) => w.ReadEntityDetails(W, new EntityId(id))!.Health;

    // Wandering would break "nearby" scenarios, so put them back before every tick.
    private static void Hold(SimulationWorld w, long until, params (long Id, int X, int Y)[] pins)
    {
        while (w.LastCompletedTick < until)
        {
            foreach (var p in pins) w.MoveForTest(p.Id, p.X, p.Y);
            w.Step();
        }
    }

    private static void Course()
    {
        var w = Open(Quiet);
        long id = Spawn(w, 10, 10);
        w.InfectForTest(id);
        Check(w.IllnessForTest(id) == Illness.Incubating, "incubating");
        RunTo(w, 19);
        Check(Health(w, id) == VitalsConfig.MaxHealth, "no harm while incubating");
        RunTo(w, 30);
        Check(w.IllnessForTest(id) == Illness.Ill && Health(w, id) < VitalsConfig.MaxHealth, "ill and draining");
        RunTo(w, 110);
        Check(Health(w, id) == 300_000, $"a fed adult stops at the floor ({Health(w, id)})");
        RunTo(w, 130);
        Check(w.IllnessForTest(id) == Illness.Immune, $"recovered and immune ({w.IllnessForTest(id)})");
        w.InfectForTest(id);
        Check(w.IllnessForTest(id) == Illness.Immune, "immunity blocks reinfection");
        RunTo(w, 440);
        w.InfectForTest(id);
        Check(w.IllnessForTest(id) == Illness.Incubating, "immunity wears off");
    }

    private static void WeakDie()
    {
        var w = Open(Quiet);
        long hungry = Spawn(w, 5, 5), fed = Spawn(w, 30, 15);
        w.SetHungerForTest(hungry, 600_000);
        w.InfectForTest(hungry);
        w.InfectForTest(fed);
        RunTo(w, 130);
        var dead = w.ReadEntityDetails(W, new EntityId(hungry))!;
        Check(dead.LifeState == LifeStates.Dead && dead.DeathCause == DeathCause.Disease, $"the hungry one dies of it ({dead.DeathCause})");
        Check(w.ReadEntityDetails(W, new EntityId(fed))!.LifeState == LifeStates.Alive, "the fed one lives");
    }

    private static void Contagion()
    {
        var w = Open(Quiet with { SpreadPerMille = 1000 });
        long source = Spawn(w, 10, 10), near = Spawn(w, 11, 10), far = Spawn(w, 20, 10), sheep = Spawn(w, 10, 11, Sheep);
        (long, int, int)[] pins = [(source, 10, 10), (near, 11, 10), (far, 20, 10), (sheep, 10, 11)];
        w.InfectForTest(source);
        long start = w.LastCompletedTick;
        Hold(w, start + 19, pins);
        Check(w.IllnessForTest(near) == Illness.None, "the incubating do not pass it on");
        Hold(w, start + 40, pins);
        Check(w.IllnessForTest(near) != Illness.None, "the neighbour catches it");
        Check(w.IllnessForTest(far) == Illness.None && w.IllnessForTest(sheep) == Illness.None, "not far off, not another kind");
    }

    private static void WoundAndRot()
    {
        var w = Open(Quiet with { WoundPerMille = 1000, WoundDamage = 1 });
        long hunter = Spawn(w, 10, 10), person = Spawn(w, 11, 10), wolf = Spawn(w, 12, 10, Wolf);
        w.HitForTest(hunter, person);
        w.HitForTest(hunter, wolf);
        Check(w.IllnessForTest(person) == Illness.Incubating, "a wound turns foul");
        Check(w.IllnessForTest(wolf) == Illness.None, "not in a meat eater");

        var scratch = Open(Quiet with { WoundPerMille = 1000, WoundDamage = 500_000 });
        long a = Spawn(scratch, 10, 10), b = Spawn(scratch, 11, 10);
        scratch.HitForTest(a, b);
        Check(scratch.IllnessForTest(b) == Illness.None, "a scratch does not");

        var rot = Open(Quiet with { CarcassPerMille = 1000 });
        long body = Spawn(rot, 10, 10, Sheep), sheep = Spawn(rot, 11, 10, Sheep), hungryWolf = Spawn(rot, 10, 11, Wolf);
        rot.KillForTest(body);
        long start = rot.LastCompletedTick;
        (long, int, int)[] pins = [(sheep, 11, 10), (hungryWolf, 10, 11)];
        Hold(rot, start + 40, pins);
        Check(rot.IllnessForTest(sheep) == Illness.None, "a fresh carcass is harmless");
        Hold(rot, start + 80, pins);
        Check(rot.IllnessForTest(sheep) != Illness.None, "a rotting one is not");
        Check(rot.IllnessForTest(hungryWolf) == Illness.None, "except to meat eaters");
    }

    private static void Outbreak()
    {
        var w = Open(Quiet with { OutbreakPerMille = 1000, OutbreakMinMembers = 3, IncubationTicks = 500 });
        w.SubmitCommand(new FoundSettlementCommand(W, God, CommandModes.God, 10, 10, Faction.Human, "Town"));
        w.Step();
        var people = new[] { Spawn(w, 9, 10), Spawn(w, 11, 10), Spawn(w, 10, 9) };
        RunTo(w, Day - 1);
        Check(people.All(p => w.IllnessForTest(p) == Illness.None), "nothing before the day ends");
        RunTo(w, Day);
        Check(people.Count(p => w.IllnessForTest(p) == Illness.Incubating) == 1, "exactly one member");
    }

    private static void Healing()
    {
        var w = Open(Quiet with { FeverDamage = 0 });
        w.SubmitCommand(new FoundSettlementCommand(W, God, CommandModes.God, 10, 10, Faction.Human, "Town"));
        w.Step();
        long healer = Spawn(w, 10, 10), sick = Spawn(w, 11, 10);
        w.InfectForTest(sick);
        long start = w.LastCompletedTick;
        Hold(w, start + 30, (healer, 10, 10), (sick, 11, 10));
        Check(w.IllnessForTest(sick) == Illness.Ill, "ill before anyone can cast");
        w.SetSkillForTest(healer, Skill.Scholarship, 1_000_000);
        w.SetManaForTest(healer, 100);
        // Full health: only the fever makes this townmate worth a spell. The healer finds them by itself.
        Hold(w, start + 70, (healer, 10, 10), (sick, 11, 10));
        Check(w.ReadAdventure(W, new EntityId(healer))!.Mana < 100, "the healer cast on the feverish");
        Check(w.IllnessForTest(sick) == Illness.Immune, $"well long before the 120 ticks it would take ({w.IllnessForTest(sick)})");
    }

    private static void HealedAtOnset()
    {
        var w = Open(Quiet with { FeverDamage = 0, HealShortenTicks = 100 });
        w.SubmitCommand(new FoundSettlementCommand(W, God, CommandModes.God, 10, 10, Faction.Human, "Town"));
        w.Step();
        long healer = Spawn(w, 10, 10), sick = Spawn(w, 11, 10);
        while (w.LastCompletedTick % 10 != 1) w.Step(); // onset falls between two passes
        w.InfectForTest(sick);
        long onset = w.LastCompletedTick + 20;
        Hold(w, onset, (healer, 10, 10), (sick, 11, 10));
        w.SetSkillForTest(healer, Skill.Scholarship, 1_000_000);
        w.SetManaForTest(healer, 100);
        Check(w.TryCastHealForTest(healer, sick), "cast at onset");
        Check(w.IllnessForTest(sick) == Illness.Ill, "even a huge cure leaves the fever to be seen once");
        Hold(w, onset + 30, (healer, 10, 10), (sick, 11, 10));
        var kinds = w.ReadEvents(0, 256).Records.Where(e => e.Target == sick).Select(e => e.Kind).ToList();
        Check(kinds.Contains(EventKinds.FellIll) && kinds.Contains(EventKinds.Recovered), "fell ill, then recovered");
        try
        {
            Open(Quiet with { IllTicks = 5 });
            throw new Exception("a fever shorter than a pass was accepted");
        }
        catch (ArgumentException) { }
    }

    private static void RestAndDrink()
    {
        var w = Open(Quiet with { FeverDamage = 0, IllTicks = 1000 }, new VitalsConfig(0, 4000, 0, 800, 0, 250_000, 100_000, 4), water: true);
        long id = Spawn(w, 11, 10);
        w.InfectForTest(id);
        bool rested = false, drank = false;
        long cursor = 0;
        while (w.LastCompletedTick < 600)
        {
            w.Step();
            for (var page = w.ReadEvents(cursor, 256); page.Records.Length > 0; page = w.ReadEvents(cursor, 256))
            {
                foreach (var e in page.Records)
                {
                    rested |= e.Tick > 25 && e.Kind == EventKinds.ActionStarted && e.Actor == id && e.Reason == (int)ActionKind.Rest;
                    drank |= e.Tick > 25 && e.Kind == EventKinds.EntityDrank && e.Actor == id;
                }
                cursor = page.NextCursor;
            }
        }
        Check(rested, "the feverish lie down");
        Check(drank, "and still get up to drink");
        Check(w.ReadEntityDetails(W, new EntityId(id))!.LifeState == LifeStates.Alive, "alive");
    }

    private static void SaveLoad()
    {
        var w = Open(Quiet with { SpreadPerMille = 200 });
        var ids = Enumerable.Range(0, 8).Select(i => Spawn(w, 10 + i % 3, 9 + i / 3)).ToList();
        w.InfectForTest(ids[0]);
        long start = w.LastCompletedTick;
        var seen = new HashSet<Illness>();
        for (long t = start + 1; t <= start + 400; t++)
        {
            using var stream = new MemoryStream();
            w.Save(stream);
            stream.Position = 0;
            var copy = SimulationWorld.Load(stream);
            w.Step();
            copy.Step();
            Check(copy.StateHash() == w.StateHash(), $"same after loading at tick {t - 1}");
            foreach (var p in w.LivePositionsForTest()) seen.Add(w.IllnessForTest(p.Id));
        }
        Check(seen.IsSupersetOf([Illness.Incubating, Illness.Ill, Illness.Immune]), "the sweep saw every stage");

        var off = Open(Quiet with { Enabled = false, OutbreakPerMille = 1000, WoundPerMille = 1000, WoundDamage = 1 });
        long a = Spawn(off, 10, 10), b = Spawn(off, 11, 10);
        off.InfectForTest(a);
        off.HitForTest(a, b);
        Check(off.IllnessForTest(a) == Illness.None && off.IllnessForTest(b) == Illness.None, "off means never");
    }
}
