using FantasyWorld.Simulation;
using System.Collections.Immutable;
using static FantasyWorld.Simulation.SpeciesCatalog;

/// <summary>R7: a full store stops the harvest; parents take food to hungry children. Balance: docs/reports/R7-stores-households.md.</summary>
internal static class R7Tests
{
    private const long God = 7;
    private static readonly WorldId W = new(1);

    public static (string, Action)[] Cases =>
    [
        ("R7 a full store leaves the crop in the field, and harvest resumes below it", FullStore),
        ("R7 a parent fetches food for a hungry child, unit for unit", ParentFetches),
        ("R7 food already carried goes to the hungry child first, the rest to the store", CarriedFirst),
        ("R7 the father does the errand only when the mother cannot", FatherCovers),
        ("R7 save and load on every tick of the errand continue identically", SaveMidErrand),
        ("R7 a parent beyond the work search range walks home before fetching", FromFarOut),
        ("R7 a child that cannot be walked to does not trap the parent", CutOffChild),
        ("R7 a store walled off from the parent is reached by the long way round", WalledStore),
        ("R7 off by default: no errands and no cap", Off),
    ];

    private static void Check(bool ok, string message)
    {
        if (!ok) throw new Exception(message);
    }

    private sealed class Town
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

        public bool RunUntil(Func<bool> done, int max)
        {
            for (int t = 0; t < max && !done(); t++) Run(1);
            return done();
        }

        public long[] Ids => World.LivePositionsForTest().Select(p => p.Id).ToArray();
        public long Food => World.ReadSettlements()[0].Food;
        public int Sum(int kind) => (int)Events.Where(e => e.Kind == kind).Sum(e => e.Amount);
        public int Count(int kind) => Events.Count(e => e.Kind == kind);
        public long Hunger(long id) => World.ReadEntityDetails(W, new EntityId(id))!.Hunger;
    }

    private static SettlementConfig Family => SettlementConfig.Default with
        { FarmPlots = 0, FoodTarget = 0, WoodTarget = 0, HouseCost = 20, ParentsFeedChildren = true, FoodStockPerMember = 10 };

    // Needs never grow, so only the hunger a test sets is there. Children never grow up within a test.
    private static Town Make(SettlementConfig config, long food, params Sex[] people)
    {
        var rows = Enumerable.Range(0, 24).Select(y => y is 0 or 23 ? new string('^', 40) : "^" + new string('.', 38) + "^").ToList();
        var town = new Town
        {
            World = new SimulationWorld(new SimulationOptions
            {
                WorldId = W, Seed = 17, MapWidth = 40, MapHeight = 24, Map = MapOverride.FromRows(rows, []),
                Species = Default.SetItem(Human, Default[Human] with { MaturityTicks = 100_000, LifespanTicks = 900_000 }),
                Vitals = new VitalsConfig(0, 0, 0, 0, 0, 250_000, 100_000, 4),
                Mind = MindConfig.Default with { FatiguePerTick = 0 },
                Settlements = config,
                Economy = EconomyConfig.Default with { MigrateAfterLeanDays = 99 }, // takes a child into its mother's house, as in the game
                Magic = MagicConfig.Default with { MinScholarshipLevel = 10 },
                Grants = ImmutableSortedDictionary<long, AuthorityGrant>.Empty.Add(God, AuthorityGrant.God),
            }),
        };
        town.World.SubmitCommand(new FoundSettlementCommand(W, God, CommandModes.God, 12, 12, Faction.Human, "Hearth"));
        for (int i = 0; i < people.Length; i++)
            town.World.SubmitCommand(new SpawnEntityCommand(W, God, CommandModes.God, 12 + i, 12, Human, people[i]));
        town.Run(1);
        town.World.SetStorageForTest(1, food, 100, 0);
        return town;
    }

    // A built house with a couple in it and their child moved in. The first one spawned takes the town's guard post.
    private static (Town Town, long Mother, long Father, long Child) WithChild(SettlementConfig config, bool motherOnGuard = false)
    {
        var town = Make(config, 100, motherOnGuard ? [Sex.Female, Sex.Male] : [Sex.Male, Sex.Female]);
        var ids = town.Ids;
        long mother = motherOnGuard ? ids[0] : ids[1], father = motherOnGuard ? ids[1] : ids[0];
        Check(town.RunUntil(() => town.World.HouseIdOf(mother) != 0 && town.World.HouseIdOf(father) == town.World.HouseIdOf(mother), 6000), "the couple shares a house");
        var at = town.World.PositionOf(mother);
        long child = town.World.SpawnChildForTest(at.X, at.Y, mother);
        town.World.SetFatherForTest(child, father);
        Check(town.RunUntil(() => town.World.HouseIdOf(child) == town.World.HouseIdOf(mother), 200), "the child moves in");
        town.Run(100);
        town.Events.Clear();
        return (town, mother, father, child);
    }

    private static long Peckish => MindConfig.Default.EatStartNeed * 4 / 5; // too little for the child to set off alone

    private static void FullStore()
    {
        var config = SettlementConfig.Default with { FarmPlots = 4, FoodTarget = 20, WoodTarget = 0, CropGrowTicks = 5, FoodStockPerMember = 10 };
        var town = Make(config, 60, Sex.Male, Sex.Male, Sex.Male); // full at max(3 x 20, 10 x 3) = 60
        town.Run(600);
        Check(town.Count(EventKinds.Harvested) == 0 && town.Food == 60, $"nothing harvested into a full store ({town.Food})");
        Check(town.World.ReadSettlements()[0].CropsReady > 0, "the crop stands ready");
        town.World.SetStorageForTest(1, 40, 100, 0);
        Check(town.RunUntil(() => town.Food >= 60, 1000), $"harvest fills it again ({town.Food})");
        town.Run(600);
        Check(town.Food <= 60 + 2 * 3 * config.CarryCapacity, $"and stops, bar the loads already under way ({town.Food})");
    }

    private static void ParentFetches()
    {
        var (town, mother, _, child) = WithChild(Family);
        long before = town.Food;
        town.World.SetHungerForTest(child, Peckish);
        Check(town.RunUntil(() => town.Count(EventKinds.ChildFed) == 1, 600), "the child is fed");
        var fed = town.Events.Single(e => e.Kind == EventKinds.ChildFed);
        Check(fed.Actor == mother && fed.Target == child && fed.Amount > 0, $"by its mother (#{fed.Actor})");
        Check(town.Hunger(child) < Peckish, "its hunger fell");
        town.Run(300);
        Check(town.Count(EventKinds.EntityAte) == 0, "nobody else ate");
        Check(town.Food == before - town.Sum(EventKinds.FoodFetched) + town.Sum(EventKinds.Deposited), "store: out what was fetched, back what was left");
        Check(town.Sum(EventKinds.FoodFetched) == town.Sum(EventKinds.ChildFed) + town.Sum(EventKinds.Deposited), "every unit accounted for");
    }

    private static void CarriedFirst()
    {
        var (town, mother, _, child) = WithChild(Family);
        long before = town.Food;
        town.World.SetCarryForTest(mother, ResourceKind.Food, 9);
        town.World.SetHungerForTest(child, Peckish);
        Check(town.RunUntil(() => town.Count(EventKinds.ChildFed) == 1, 600), "fed from her load");
        Check(town.RunUntil(() => town.Count(EventKinds.Deposited) == 1, 600), "the rest goes to the store");
        Check(town.Count(EventKinds.FoodFetched) == 0 && town.Sum(EventKinds.ChildFed) + town.Sum(EventKinds.Deposited) == 9
            && town.Food == before + town.Sum(EventKinds.Deposited), "9 units, none made or lost");
    }

    private static void FatherCovers()
    {
        var (town, _, father, child) = WithChild(Family, motherOnGuard: true);
        town.World.SetHungerForTest(child, Peckish);
        Check(town.RunUntil(() => town.Count(EventKinds.ChildFed) == 1, 600), "the child is still fed");
        Check(town.Events.Single(e => e.Kind == EventKinds.ChildFed).Actor == father, "by the father");
    }

    private static void SaveMidErrand()
    {
        var (town, _, _, child) = WithChild(Family);
        town.World.SetHungerForTest(child, Peckish);
        for (int i = 0; i < 200; i++)
        {
            using var stream = new MemoryStream();
            town.World.Save(stream);
            stream.Position = 0;
            var copy = SimulationWorld.Load(stream);
            Check(copy.StateHash() == town.World.StateHash(), $"loads the same at step {i}");
            town.Run(1);
            copy.Step();
            Check(copy.StateHash() == town.World.StateHash(), $"continues the same at step {i}");
        }
        Check(town.Count(EventKinds.ChildFed) == 1, "the errand happened within the sweep");
    }

    private static void FromFarOut()
    {
        var (town, mother, _, child) = WithChild(Family);
        town.World.MoveForTest(child, 12, 12);
        town.World.MoveForTest(mother, 22, 12); // inside the town, but 10 tiles from the store
        town.World.SetHungerForTest(child, Peckish);
        Check(town.RunUntil(() => town.Count(EventKinds.ChildFed) == 1, 600), "the child is fed");
        Check(!town.Events.Any(e => e.Kind == EventKinds.PathFailed && e.Actor == mother), "and she never sets off on a hopeless search");
    }

    private static void CutOffChild()
    {
        var (town, mother, _, child) = WithChild(Family);
        town.World.MoveForTest(child, 16, 18);
        foreach (var (x, y) in new[] { (15, 18), (17, 18), (16, 17), (16, 19) })
            town.World.SubmitCommand(new SetTerrainCommand(W, God, CommandModes.God, x, y, Terrain.Mountain));
        town.Run(1);
        town.World.SetCarryForTest(mother, ResourceKind.Food, 6);
        town.World.SetHungerForTest(child, Peckish);
        Check(town.RunUntil(() => town.Count(EventKinds.Deposited) == 1, 600), "her load still reaches the store");
        Check(!town.Events.Any(e => e.Kind == EventKinds.PathFailed && e.Actor == mother) && town.Count(EventKinds.FoodFetched) == 0, "no hopeless errand");
    }

    private static void WalledStore()
    {
        var (town, mother, _, child) = WithChild(Family);
        for (int y = 3; y <= 21; y++)
            town.World.SubmitCommand(new SetTerrainCommand(W, God, CommandModes.God, 17, y, Terrain.Mountain));
        town.Run(1);
        town.World.MoveForTest(child, 12, 12);
        town.World.MoveForTest(mother, 19, 12); // 7 tiles from the store, but the way is round the end of the wall
        town.World.SetHungerForTest(child, Peckish);
        Check(town.RunUntil(() => town.Count(EventKinds.ChildFed) == 1, 900), "the child is fed");
        Check(!town.Events.Any(e => e.Kind == EventKinds.PathFailed && e.Actor == mother), "without a failed search");
    }

    private static void Off()
    {
        var (town, _, _, child) = WithChild(Family with { ParentsFeedChildren = false, FoodStockPerMember = 0 });
        town.World.SetHungerForTest(child, Peckish);
        town.Run(600);
        Check(town.Count(EventKinds.FoodFetched) == 0 && town.Count(EventKinds.ChildFed) == 0, "no errand");
        Check(!SettlementConfig.Default.ParentsFeedChildren && SettlementConfig.Default.FoodStockPerMember == 0, "defaults are off");
    }
}
