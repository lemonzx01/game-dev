using FantasyWorld.Simulation;
using System.Collections.Immutable;
using static FantasyWorld.Simulation.SpeciesCatalog;

/// <summary>
/// R3 houses and households (SettlementConfig.HouseCost &gt; 0): wood and labour, beds that limit births, couples, children near
/// a parent, home as the sleeping place and refuge, and save/load during construction. Balance: docs/reports/R3-houses.md.
/// </summary>
internal static class R3Tests
{
    private const long God = 7;
    private static readonly WorldId W = new(1);
    private const int Cost = 20, Labour = 200, Beds = 4;

    public static (string, Action)[] Cases =>
    [
        ("R3 a house costs its wood once and stands only after the labour", CostAndLabour),
        ("R3 danger interrupts a builder and the work already done stays on the house", DangerKeepsLabour),
        ("R3 a couple shares the house and births stop at its beds", BirthsStopAtBeds),
        ("R3 no house or no food reserve means no conception", NoHomeOrFoodNoBirth),
        ("R3 children stay near a parent", ChildrenStayNear),
        ("R3 members sleep at their house", SleepsAtHouse),
        ("R3 villagers take refuge at their house during an alarm", RefugeAtHome),
        ("R3 a child joins its mother's town wherever it is born", NewbornTown),
        ("R3 save during construction continues identically", SaveMidConstruction),
        ("R3 a builder who fights back ends the shift (save loads)", RetaliatingBuilder),
        ("R3 a site that gets cut off is moved and built", CutOffSite),
        ("R3 with no timber in reach nobody keeps trying to fetch it", NoTimber),
        ("R3 a villager whose house is cut off takes refuge at the centre", RefugeCutOff),
    ];

    private static void Check(bool ok, string message)
    {
        if (!ok) throw new Exception(message);
    }

    private static SettlementConfig Housing => SettlementConfig.Default with { FarmPlots = 0, FoodTarget = 0, WoodTarget = 0, HouseCost = Cost };

    // Humans that breed quickly and whose children never grow up within a test.
    private static ImmutableSortedDictionary<int, SpeciesDef> QuickPeople => Default.SetItem(Human,
        Default[Human] with { MaturityTicks = 100_000, LifespanTicks = 900_000, GestationTicks = 60, ReproCooldownTicks = 30, BirthHungerCost = 0 });

    private sealed class Town
    {
        public required SimulationWorld World;
        public long Cursor;
        public readonly List<WorldEvent> Events = new();
        public long Tick;

        public void Run(int ticks, Action? each = null)
        {
            for (int t = 0; t < ticks; t++)
            {
                World.Step();
                Tick++;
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

        public IReadOnlyList<HouseView> Houses => World.ReadHouses(1);
        public long[] Ids => World.LivePositionsForTest().Select(p => p.Id).ToArray();
        public EntityDetails Of(long id) => World.ReadEntityDetails(W, new EntityId(id))!;
        public int Count(int kind) => Events.Count(e => e.Kind == kind);
    }

    // 40x24 open grass, one town at (12,12). Needs never grow, so the only thing to do is the town's work.
    private static Town Make((int X, int Y, Sex Sex)[] people, SettlementConfig? towns = null, BodyConfig? body = null,
        ImmutableSortedDictionary<int, SpeciesDef>? species = null, ResourcePlacement[]? resources = null, long food = 200, long wood = 100)
    {
        var rows = Enumerable.Range(0, 24).Select(y => y is 0 or 23 ? new string('^', 40) : "^" + new string('.', 38) + "^").ToList();
        var town = new Town
        {
            World = new SimulationWorld(new SimulationOptions
            {
                WorldId = W, Seed = 17, MapWidth = 40, MapHeight = 24, Map = MapOverride.FromRows(rows, resources ?? []),
                Species = species ?? Default,
                Vitals = new VitalsConfig(0, 0, 0, 0, 0, 250_000, 100_000, 4),
                Mind = MindConfig.Default with { FatiguePerTick = 0 },
                Settlements = towns ?? Housing,
                Body = body ?? BodyConfig.Default,
                Magic = MagicConfig.Default with { MinScholarshipLevel = 10 },
                Grants = ImmutableSortedDictionary<long, AuthorityGrant>.Empty.Add(God, AuthorityGrant.God),
            }),
        };
        town.World.SubmitCommand(new FoundSettlementCommand(W, God, CommandModes.God, 12, 12, Faction.Human, "Homestead"));
        foreach (var p in people) town.World.SubmitCommand(new SpawnEntityCommand(W, God, CommandModes.God, p.X, p.Y, Human, p.Sex));
        town.Run(1);
        town.World.SetStorageForTest(1, food, wood, 0);
        return town;
    }

    private static (int, int, Sex)[] TwoMen => [(12, 12, Sex.Male), (13, 12, Sex.Male)];
    private static (int, int, Sex)[] Family => [(12, 12, Sex.Female), (13, 12, Sex.Male), (12, 13, Sex.Female), (13, 13, Sex.Male)];

    private static void CostAndLabour()
    {
        var town = Make(TwoMen); // one of the two becomes the guard, so exactly one man builds
        Check(town.RunUntil(() => town.Count(EventKinds.HouseStarted) == 1, 300), "a site is marked out");
        var start = town.Events.Single(e => e.Kind == EventKinds.HouseStarted);
        Check(start.Amount == Cost && start.Reason == (int)ResourceKind.Wood, "the event carries the wood paid");
        Check(town.World.ReadSettlements()[0].Wood == 100 - Cost, $"wood paid once ({town.World.ReadSettlements()[0].Wood})");
        var site = town.Houses.Single();
        Check(!site.Built && Math.Max(Math.Abs(site.X - 12), Math.Abs(site.Y - 12)) >= 2, "an unfinished house, off the centre");
        town.World.SubmitCommand(new SetTerrainCommand(W, God, CommandModes.God, site.X, site.Y, Terrain.Mountain));
        town.Run(1);
        Check(town.Events.Any(e => e.Kind == EventKinds.CommandRejected), "terrain under a house cannot be changed");
        Check(town.RunUntil(() => town.Count(EventKinds.HouseBuilt) == 1, 1500), "the house gets built");
        long built = town.Events.First(e => e.Kind == EventKinds.HouseBuilt).Tick;
        Check(built - start.Tick >= Labour, $"one builder needs the whole labour ({built - start.Tick} ticks)");
        Check(town.Houses[0] is { Built: true, Labour: Labour, Residents: 1 }, $"built and lived in ({town.Houses[0]})");
        Check(town.World.ReadSettlements()[0] is { Houses: 1, Homeless: 1 }, "one house, one man still without");
        town.Run(600);
        Check(town.World.ReadSettlements()[0].Wood == 100 - Cost * town.Houses.Count, "each house cost the same, once");
    }

    private static void DangerKeepsLabour()
    {
        var town = Make(TwoMen);
        long builder = 0;
        Check(town.RunUntil(() => (builder = town.Ids.FirstOrDefault(i => town.World.BuildSinceOf(i) > 0)) != 0, 600), "a man is on a shift");
        town.Run(5);
        Check(town.Houses[0].Labour == 0, "labour is booked when the shift ends");
        long since = town.World.BuildSinceOf(builder);
        var at = town.World.PositionOf(builder);
        town.World.SubmitCommand(new SpawnEntityCommand(W, God, CommandModes.God, at.X + 2, at.Y, Wolf));
        Check(town.RunUntil(() => town.World.BuildSinceOf(builder) == 0, 40), "the wolf ends the shift");
        Check(town.World.ActionOf(builder) != ActionKind.Work, $"the builder reacts to the wolf ({town.World.ActionOf(builder)})");
        int kept = town.Houses[0].Labour;
        Check(kept >= 5 && kept <= town.Tick - since + 1 && !town.Houses[0].Built, $"the ticks worked stay on the house ({kept})");
    }

    private static void BirthsStopAtBeds()
    {
        var town = Make(Family, species: QuickPeople, wood: Cost); // wood for exactly one house
        int most = 0;
        town.Run(4000, () => { foreach (var h in town.Houses) most = Math.Max(most, h.Residents); });
        Check(town.Houses.Count == 1 && town.Houses[0].Built, $"one house ({town.Houses.Count})");
        Check(town.Count(EventKinds.EntityBorn) == Beds - 2, $"a couple has {Beds - 2} children in a {Beds}-bed house ({town.Count(EventKinds.EntityBorn)} born)");
        Check(most == Beds && town.Houses[0].Residents == Beds, $"never more residents than beds ({most})");
        Check(town.Count(EventKinds.BirthFailed) == 0, "no pregnancy without a bed for the child");
        var home = town.Ids.Where(i => town.World.HouseIdOf(i) == 1).ToArray();
        var children = town.Events.Where(e => e.Kind == EventKinds.EntityBorn).Select(e => e.Target).ToArray();
        Check(children.All(home.Contains), "children live in their mother's house");
        var parents = home.Except(children).Select(i => town.Of(i).Sex).OrderBy(s => s).ToArray();
        Check(parents.SequenceEqual([Sex.Female, Sex.Male]), "the couple shares the house");
    }

    private static void NoHomeOrFoodNoBirth()
    {
        var noWood = Make(Family, species: QuickPeople, wood: 0);
        noWood.Run(2000);
        Check(noWood.Houses.Count == 0 && noWood.Count(EventKinds.Conceived) == 0, "nobody conceives without a house");

        var town = Make(Family, species: QuickPeople, wood: Cost);
        Check(town.RunUntil(() => town.Count(EventKinds.HouseStarted) == 1, 300), "site");
        town.World.SetStorageForTest(1, 8, 0, 0); // reserve is 2 food per member: 4 members need 8
        Check(town.RunUntil(() => town.Count(EventKinds.HouseBuilt) == 1, 2000), "built at the reserve");
        town.World.SetStorageForTest(1, 7, 0, 0);
        int before = town.Count(EventKinds.Conceived);
        town.Run(1500);
        Check(town.Count(EventKinds.Conceived) == before, "below the food reserve nobody conceives");
        town.World.SetStorageForTest(1, 200, 0, 0);
        Check(town.RunUntil(() => town.Count(EventKinds.Conceived) > before, 1500), "with food again, they do");
    }

    // Parents gather wood from a stand eight tiles east of the centre; the child must not be left behind.
    private static double ShareNear(int childRadius)
    {
        var wood = Enumerable.Range(9, 7).Select(y => new ResourcePlacement(20, y, ResourceKind.Wood, ResourceConfig.Default.Wood.Capacity)).ToArray();
        var town = Make(Family, Housing with { WoodTarget = 1000, ChildRadius = childRadius }, species: QuickPeople, resources: wood, wood: Cost);
        Check(town.RunUntil(() => town.Count(EventKinds.EntityBorn) >= 2, 6000), "two children are born");
        int near = 0, all = 0;
        var born = town.Events.Where(e => e.Kind == EventKinds.EntityBorn).Select(e => (Child: e.Target, Mother: e.Actor, Father: e.Amount)).ToArray();
        town.Run(3000, () =>
        {
            foreach (var (child, mother, father) in born)
            {
                var c = town.World.PositionOf(child);
                int Distance(long p)
                {
                    var at = town.World.PositionOf(p);
                    return Math.Max(Math.Abs(at.X - c.X), Math.Abs(at.Y - c.Y));
                }
                all++;
                if (Math.Min(Distance(mother), Distance(father)) <= 4) near++;
            }
        });
        return (double)near / all;
    }

    private static void ChildrenStayNear()
    {
        double following = ShareNear(4), unminded = ShareNear(1000);
        Check(following >= 0.8, $"within 4 tiles of a parent most of the time ({following:P0})");
        Check(following > unminded + 0.1, $"because they follow ({following:P0} vs {unminded:P0} without following)");
    }

    private static void SleepsAtHouse()
    {
        var body = BodyConfig.Realistic with { GuardsKeepWatch = false };
        var town = Make(TwoMen, body: body);
        Check(town.RunUntil(() => town.Houses.Count > 0 && town.Houses[0].Built, 4000), "built");
        var home = (town.Houses[0].X, town.Houses[0].Y);
        long owner = town.Ids.First(i => town.World.HouseIdOf(i) == 1);
        bool asleepAtHome = town.RunUntil(() => town.World.IsAsleepForTest(owner) && town.World.PositionOf(owner) == home, 5000);
        Check(asleepAtHome, $"the owner sleeps at the house ({town.World.PositionOf(owner)} vs {home})");
    }

    private static void RefugeAtHome()
    {
        var town = Make([(12, 12, Sex.Male), (13, 12, Sex.Male), (11, 12, Sex.Male)]);
        long owner = 0;
        Check(town.RunUntil(() => (owner = town.Ids.FirstOrDefault(i => town.World.HouseIdOf(i) > 0 && town.Of(i).Job != Job.Guard)) != 0, 5000), "a villager has a house");
        var house = town.Houses.Single(h => h.Id == town.World.HouseIdOf(owner));
        var home = (house.X, house.Y);
        // A dragon at the far edge of the grounds, on the other side of the town from the house.
        int x = home.X >= 12 ? 3 : 21, y = home.Y >= 12 ? 3 : 21;
        town.World.SubmitCommand(new SpawnEntityCommand(W, God, CommandModes.God, x, y, Dragon));
        bool alarm = false, sheltered = false;
        int stayed = 0; // passing by on the way to the centre is not sheltering
        for (int t = 0; t < 400 && !sheltered; t++)
        {
            town.Run(1);
            alarm |= town.World.IsTownAlarmActiveForTest(1);
            stayed = alarm && town.World.ActionOf(owner) == ActionKind.Gather && town.World.PositionOf(owner) == home ? stayed + 1 : 0;
            sheltered = stayed >= 15;
        }
        Check(alarm, "the guard raises the alarm");
        Check(sheltered, $"the owner shelters at home ({town.World.PositionOf(owner)} vs {home}, {town.World.ActionOf(owner)})");
    }

    private static void NewbornTown()
    {
        // The mother's town is at (12,12); the child is spawned by birth wherever she stands, so check the town it is given.
        var town = Make(Family, species: QuickPeople, wood: Cost);
        Check(town.RunUntil(() => town.Count(EventKinds.EntityBorn) >= 1, 4000), "born");
        var birth = town.Events.First(e => e.Kind == EventKinds.EntityBorn);
        Check(town.Of(birth.Target).SettlementId == town.Of(birth.Actor).SettlementId, "same town as the mother");
        Check(town.World.SpawnChildForTest(36, 12, birth.Actor) is var far && town.Of(far).SettlementId == 1,
            "even born more than two radii out");
    }

    private static void SaveMidConstruction()
    {
        var town = Make(Family, species: QuickPeople);
        SimulationWorld? loaded = null;
        int onShift = 0, walking = 0;
        for (int t = 0; t < 1500 && loaded is null; t++)
        {
            town.Run(1);
            var unfinished = town.Houses.Any(h => !h.Built);
            if (!unfinished) continue;
            bool shift = town.Ids.Any(i => town.World.BuildSinceOf(i) > 0);
            bool onWay = town.Ids.Any(i => town.World.ActionOf(i) == ActionKind.Work && town.World.BuildSinceOf(i) == 0);
            if (!(shift && onShift == 0) && !(onWay && walking == 0) && t % 40 != 0) continue;
            var copy = Reload(town.World, $"tick {town.Tick}");
            if (shift) onShift++;
            if (onWay) walking++;
            if (onShift >= 1 && town.Houses.Any(h => h.Labour > 0)) loaded = copy;
        }
        Check(loaded is not null && walking > 0, $"saved both while walking to the site and while working on it ({walking}, {onShift})");
        for (int k = 1; k <= 3000; k++)
        {
            town.World.Step();
            loaded!.Step();
            if (k % 50 == 0) Check(town.World.StateHash() == loaded.StateHash(), $"+{k}: live and loaded diverge");
        }
        Check(town.World.ReadHouses(1).Count(h => h.Built) >= 1, "the house was finished");
        Reload(town.World, "with residents and a finished house");
    }

    private static void RetaliatingBuilder()
    {
        var species = Default.SetItem(Human, Default[Human] with { Retaliates = true });
        var town = Make(TwoMen, species: species);
        long builder = 0;
        Check(town.RunUntil(() => (builder = town.Ids.FirstOrDefault(i => town.World.BuildSinceOf(i) > 0)) != 0, 600), "a man is on a shift");
        town.Run(3);
        var at = town.World.PositionOf(builder);
        town.World.SubmitCommand(new SpawnEntityCommand(W, God, CommandModes.God, at.X + 1, at.Y, Wolf));
        town.Run(1);
        long wolf = town.Ids.Max();
        town.World.HitForTest(wolf, builder);
        Check(town.World.ActionOf(builder) == ActionKind.Defend, $"he fights back ({town.World.ActionOf(builder)})");
        Check(town.World.BuildSinceOf(builder) == 0 && town.Houses[0].Labour > 0, $"the shift ends and its ticks are kept ({town.Houses[0].Labour})");
        Reload(town.World, "fighting builder");
    }

    // Mountains on the four sides of a tile.
    private static void Wall(Town town, int x, int y)
    {
        foreach (var (dx, dy) in new[] { (0, -1), (-1, 0), (1, 0), (0, 1) })
            town.World.SubmitCommand(new SetTerrainCommand(W, God, CommandModes.God, x + dx, y + dy, Terrain.Mountain));
        town.Run(1);
        Check(town.Count(EventKinds.CommandRejected) == 0, "all four sides walled");
    }

    private static void CutOffSite()
    {
        var town = Make(TwoMen, wood: Cost);
        Check(town.RunUntil(() => town.Count(EventKinds.HouseStarted) == 1, 300), "site");
        var old = (town.Houses[0].X, town.Houses[0].Y);
        Wall(town, old.X, old.Y);
        Check(town.RunUntil(() => town.Houses[0].Built, 3000), $"built after all ({town.Houses[0]})");
        Check((town.Houses[0].X, town.Houses[0].Y) != old && town.Houses.Count == 1, "on another tile, not a second site");
        Check(town.Count(EventKinds.HouseStarted) == 1 && town.World.ReadSettlements()[0].Wood == 0, "paid only once");
        Reload(town.World, "moved site");
    }

    private static void NoTimber()
    {
        // No food target and no plots: fetching wood for a house is the only work there could be.
        var town = Make(Family, wood: 0);
        town.Run(1500);
        int failed = town.Events.Count(e => e.Kind == EventKinds.PathFailed && e.Reason == (int)ActionKind.Work);
        Check(failed == 0, $"no hopeless trips for wood ({failed} failed searches)");
        var stand = Enumerable.Range(9, 3).Select(y => new ResourcePlacement(16, y, ResourceKind.Wood, ResourceConfig.Default.Wood.Capacity)).ToArray();
        var wooded = Make(Family, wood: 0, resources: stand);
        Check(wooded.RunUntil(() => wooded.Count(EventKinds.HouseStarted) == 1, 2000), "with timber in reach they fetch it and start a house");
    }

    private static void RefugeCutOff()
    {
        var town = Make([(12, 12, Sex.Male), (13, 12, Sex.Male), (11, 12, Sex.Male)], wood: 2 * Cost);
        long owner = 0;
        Check(town.RunUntil(() => (owner = town.Ids.FirstOrDefault(i => town.World.HouseIdOf(i) > 0 && town.Of(i).Job != Job.Guard)) != 0, 5000), "a villager has a house");
        var house = town.Houses.Single(h => h.Id == town.World.HouseIdOf(owner));
        // Walls cannot be raised on a person: wait until the house and its four sides are clear.
        Check(town.RunUntil(() =>
        {
            var at = town.World.PositionOf(owner); // away from the centre too: standing there would pass by itself
            return Math.Max(Math.Abs(at.X - 12), Math.Abs(at.Y - 12)) >= 4
                && (at.X - house.X) * (12 - house.X) + (at.Y - house.Y) * (12 - house.Y) < 0 // beyond the house, seen from the centre
                && town.Ids.All(i => Math.Abs(town.World.PositionOf(i).X - house.X) + Math.Abs(town.World.PositionOf(i).Y - house.Y) > 1);
        }, 20000), "he is out, and nobody is at the house");
        Wall(town, house.X, house.Y);
        int x = house.X >= 12 ? 3 : 21, y = house.Y >= 12 ? 3 : 21;
        town.World.SubmitCommand(new SpawnEntityCommand(W, God, CommandModes.God, x, y, Dragon));
        int stayed = 0; // passing through is not rallying
        bool atCentre = town.RunUntil(() =>
        {
            bool there = town.World.IsTownAlarmActiveForTest(1) && town.World.ActionOf(owner) == ActionKind.Gather && town.World.PositionOf(owner) == (12, 12);
            return (stayed = there ? stayed + 1 : 0) >= 15;
        }, 400);
        Check(atCentre, $"rallies at the centre ({town.World.PositionOf(owner)}, {town.World.ActionOf(owner)}, house {house.X},{house.Y})");
    }

    private static SimulationWorld Reload(SimulationWorld world, string when)
    {
        using var ms = new MemoryStream();
        world.Save(ms);
        var loaded = SimulationWorld.Load(new MemoryStream(ms.ToArray()));
        Check(world.StateHash() == loaded.StateHash(), $"{when}: hash after load");
        Check(world.ReadHouses(1).SequenceEqual(loaded.ReadHouses(1)), $"{when}: houses and residents after load");
        return loaded;
    }
}
