using FantasyWorld.Simulation;
using System.Collections.Immutable;
using static FantasyWorld.Simulation.SpeciesCatalog;

/// <summary>
/// K38 famine die-offs (Body on): a hungry town member whose food search found nothing is no longer walked back and forth
/// to an empty store, and may sleep at home and go indoors in the cold while it waits to search again.
/// Measured with Tests/WorldReport: docs/reports/K38-famine.md.
/// </summary>
internal static class K38Tests
{
    private const long God = 7;
    private static readonly WorldId W = new(1);
    private const int CentreX = 12, CentreY = 12;

    public static (string, Action)[] Cases =>
    [
        ("K38 a hungry member is not sent back to an empty store", NoWalkToEmptyStore),
        ("K38 coming home to an empty store keeps the food-search cooldown; a stocked store still clears it", HomeKeepsCooldown),
        ("K38 a hungry member with no food in reach sleeps at home and searches again when the cooldown ends", HungrySleepsAtHome),
        ("K38 the badly hurt and hungry go indoors out of the cold", HungryHurtGoIndoors),
        ("K38 the badly hurt and hungry go to a stocked store first, then indoors", HurtEatFirst),
        ("K38 hurt and hungry in the cold with food in reach: eat first, as before", FoodInReachFirst),
        ("K38 hungry sleepers: live equals saved and loaded", HungryLiveEqualsLoaded),
    ];

    private static void Check(bool ok, string message)
    {
        if (!ok) throw new Exception(message);
    }

    // 48x28 open grass with no wild food, a town at (12,12) with one built house. Day 1 is mild (the house goes up); later
    // days are summer at `later` degrees. Hunger neither grows nor hurts here; each test empties the store itself.
    private static (SimulationWorld World, long Owner, HouseView House) Village(int later, ResourcePlacement[]? food = null)
    {
        var rows = Enumerable.Range(0, 28).Select(y => y is 0 or 27 ? new string('^', 48) : "^" + new string('.', 46) + "^").ToArray();
        var climate = ClimateConfig.Default with { SpringTemperature = 12, SummerTemperature = later, DailySwing = 0 };
        var weather = WeatherConfig.Realistic with { SpringWetPerMille = 0, SummerWetPerMille = 0, SummerDroughtPerMille = 0 };
        var world = new SimulationWorld(new SimulationOptions
        {
            WorldId = W, Seed = 17, MapWidth = 48, MapHeight = 28, Map = MapOverride.FromRows(rows, food ?? []),
            Species = Default, Climate = climate, Weather = weather, Calendar = new CalendarConfig(2400, 1),
            Vitals = new VitalsConfig(0, 0, 0, 0, 200, 250_000, 100_000, 4),
            Mind = MindConfig.Default with { FatiguePerTick = 0 },
            Settlements = SettlementConfig.Default with { FarmPlots = 0, FoodTarget = 0, WoodTarget = 0, HouseCost = 20 },
            Body = BodyConfig.Realistic with { GuardsKeepWatch = false },
            Magic = MagicConfig.Default with { MinScholarshipLevel = 10 },
            Grants = ImmutableSortedDictionary<long, AuthorityGrant>.Empty.Add(God, AuthorityGrant.God),
        });
        world.SubmitCommand(new FoundSettlementCommand(W, God, CommandModes.God, CentreX, CentreY, Faction.Human, "Homestead"));
        foreach (int x in new[] { 12, 13 }) world.SubmitCommand(new SpawnEntityCommand(W, God, CommandModes.God, x, 12, Human, Sex.Male));
        world.Step();
        world.SetStorageForTest(1, 200, 100, 0);
        Until(world, () => world.LivePositionsForTest().Any(p => world.HouseIdOf(p.Id) > 0) && world.ReadHouses(1)[0].Built, 1500, "the first house");
        long owner = world.LivePositionsForTest().Select(p => p.Id).First(i => world.HouseIdOf(i) > 0);
        return (world, owner, world.ReadHouses(1).Single(h => h.Id == world.HouseIdOf(owner)));
    }

    private static void Until(SimulationWorld w, Func<bool> done, int max, string what)
    {
        for (int t = 0; t < max && !done(); t++) w.Step();
        Check(done(), $"timed out: {what} (tick {w.LastCompletedTick})");
    }

    private static void RunTo(SimulationWorld w, long tick)
    {
        while (w.LastCompletedTick < tick) w.Step();
    }

    private static EntityDetails Of(SimulationWorld w, long id) => w.ReadEntityDetails(W, new EntityId(id))!;

    private static int FromCentre((int X, int Y) p) => Math.Max(Math.Abs(p.X - CentreX), Math.Abs(p.Y - CentreY));

    private static bool WalkingHome(SimulationWorld w, long id) =>
        w.ActionOf(id) == ActionKind.Work && w.FoodSearchForTest(id).Goal == WorkGoal.ReturnHome;

    /// <summary>Steps `ticks` times and returns the given member's events of these kinds, with the tick of each.</summary>
    private static List<WorldEvent> StepCollect(SimulationWorld w, long id, int ticks, Func<bool>? stop = null)
    {
        long cursor = w.ReadEvents(0, 1).LatestSequence;
        var seen = new List<WorldEvent>();
        for (int t = 0; t < ticks && !(stop?.Invoke() ?? false); t++)
        {
            w.Step();
            while (true)
            {
                var page = w.ReadEvents(cursor, 256);
                cursor = page.NextCursor;
                seen.AddRange(page.Records.Where(e => e.Actor == id));
                if (page.Records.Length < 256) break;
            }
        }
        return seen;
    }

    private static int Started(IEnumerable<WorldEvent> events, ActionKind kind) =>
        events.Count(e => e.Kind == EventKinds.ActionStarted && e.Reason == (int)kind);

    // Before K38 the walk home for food ignored the store: a member near an empty store was sent back to it after every
    // failed search, about 24 times a day in a winter famine. From 9 tiles the centre is beyond its food search (8 tiles),
    // but members know their own town's store.
    private static void NoWalkToEmptyStore()
    {
        foreach (int dx in new[] { 5, 9 })
        {
            var (world, owner, _) = Village(12);
            RunTo(world, 3000); // a mild day, outside the sleep window
            world.SetStorageForTest(1, 0, 100, 0);
            world.MoveForTest(owner, CentreX + dx, CentreY);
            world.SetHungerForTest(owner, 600_000);
            bool searched = false, walking = false;
            int walks = 0;
            for (int t = 0; t < 400; t++)
            {
                world.Step();
                if (world.FoodSearchForTest(owner).NoFoodUntil > world.LastCompletedTick) searched = true;
                bool now = WalkingHome(world, owner);
                if (now && !walking) walks++;
                walking = now;
            }
            Check(searched, $"{dx} tiles out: the food search failed (there is nothing to eat)");
            Check(walks == 0, $"{dx} tiles out: not sent back to the empty store ({walks} walks home)");
        }
    }

    // Arriving home used to clear the food-search cooldown, so the member searched again at once from the empty store.
    // The member 12 tiles out cannot reach the stocked store with its food search, so it walks home for food; the store
    // is emptied on the way (or not).
    private static void HomeKeepsCooldown()
    {
        foreach (bool stocked in new[] { false, true })
        {
            var (world, owner, _) = Village(12);
            RunTo(world, 3000);
            world.SetStorageForTest(1, 50, 100, 0);
            world.MoveForTest(owner, CentreX + 12, CentreY);
            world.SetHungerForTest(owner, 600_000);
            Until(world, () => WalkingHome(world, owner), 100, "the walk home after the failed search");
            long until = world.FoodSearchForTest(owner).NoFoodUntil;
            if (!stocked) world.SetStorageForTest(1, 0, 100, 0); // eaten up while the member walks
            Until(world, () => !WalkingHome(world, owner), 100, "arrival");
            long arrived = world.LastCompletedTick;
            Check(FromCentre(world.PositionOf(owner)) <= 1 && arrived < until,
                $"arrived home before the cooldown ended (tick {arrived}, cooldown until {until}, at {world.PositionOf(owner)})");
            var events = StepCollect(world, owner, (int)(until - arrived) - 1);
            if (stocked)
                Check(events.Any(e => e.Kind == EventKinds.EntityAte && e.Target == 1), "a stocked store: eats on arrival (cooldown cleared)");
            else
            {
                Check(Started(events, ActionKind.Eat) == 0, $"an empty store: no new food search before the cooldown ends ({Started(events, ActionKind.Eat)})");
                Check(world.FoodSearchForTest(owner).NoFoodUntil == until, "the cooldown is kept");
            }
        }
    }

    // Hunger used to keep townsfolk awake (and outdoors) all night in a famine.
    private static void HungrySleepsAtHome()
    {
        var (world, owner, house) = Village(12);
        RunTo(world, 4390); // day 2; the sleep window opens at 4400
        world.SetStorageForTest(1, 0, 100, 0);
        world.MoveForTest(owner, house.X + 6, house.Y);
        world.SetHungerForTest(owner, 600_000);
        Until(world, () => world.IsAsleepForTest(owner), 400, "asleep though hungry");
        Check(world.PositionOf(owner) == (house.X, house.Y), $"asleep at home ({world.PositionOf(owner)} vs {house.X},{house.Y})");
        // Asleep, it gets up only to search again when its cooldown ends (every 100 ticks), then goes back to bed.
        var events = StepCollect(world, owner, 600);
        int sleeps = Started(events, ActionKind.Sleep), searches = Started(events, ActionKind.Eat);
        Check(sleeps is >= 3 and <= 8 && searches is >= 3 and <= 8, $"wakes to search about every 100 ticks ({searches} searches, {sleeps} sleeps in 600 ticks)");
        Check(world.IsAsleepForTest(owner) || WalkingHome(world, owner) || world.ActionOf(owner) is ActionKind.Eat or ActionKind.Sleep,
            $"still in bed or about to be ({world.ActionOf(owner)})");
        // Food in the store again: the next search finds it.
        world.SetStorageForTest(1, 50, 100, 0);
        Until(world, () => Of(world, owner).Hunger < MindConfig.Default.EatStartNeed, 200, "ate from the restocked store");
    }

    private static void HungryHurtGoIndoors()
    {
        var (world, owner, house) = Village(-6);
        RunTo(world, 3000); // a freezing day
        world.SetStorageForTest(1, 0, 100, 0);
        world.MoveForTest(owner, house.X + 6, house.Y);
        world.SetHealthForTest(owner, 300_000);
        world.SetHungerForTest(owner, 600_000);
        Until(world, () => world.PositionOf(owner) == (house.X, house.Y), 300, "indoors though hungry");
        long arrived = Of(world, owner).Health, firstOut = -1;
        for (int t = 0; t < 600 && firstOut < 0; t++)
        {
            world.Step();
            if (world.PositionOf(owner) != (house.X, house.Y)) firstOut = Of(world, owner).Health;
        }
        // Back out only once no longer badly hurt, as for the fed (FIX-R4); it recovered indoors meanwhile.
        Check(firstOut < 0 || firstOut >= BodyConfig.Realistic.InjuredRestHealth, $"stays in while badly hurt (out at health {firstOut})");
        Check(Of(world, owner).Health > arrived, $"recovers indoors ({arrived} -> {Of(world, owner).Health})");
    }

    // With food in store the hungry walk to it, hurt and cold as they are; only an empty store sends them straight indoors.
    private static void HurtEatFirst()
    {
        var (world, owner, house) = Village(-6);
        RunTo(world, 3000);
        world.SetStorageForTest(1, 50, 100, 0);
        int x = house.X < CentreX ? CentreX + 10 : CentreX - 10; // across the centre from the house, out of the store's reach
        world.MoveForTest(owner, x, CentreY);
        world.SetHealthForTest(owner, 300_000);
        world.SetHungerForTest(owner, 600_000);
        bool ate = false, homeFirst = false;
        long cursor = world.ReadEvents(0, 1).LatestSequence;
        for (int t = 0; t < 200 && !ate; t++)
        {
            world.Step();
            var page = world.ReadEvents(cursor, 256);
            cursor = page.NextCursor;
            ate = page.Records.Any(e => e.Actor == owner && e.Kind == EventKinds.EntityAte && e.Target == 1);
            if (!ate && world.PositionOf(owner) == (house.X, house.Y)) homeFirst = true;
        }
        Check(ate && !homeFirst, $"ate at the store before going indoors (ate {ate}, indoors first {homeFirst})");
        Until(world, () => world.PositionOf(owner) == (house.X, house.Y), 200, "indoors after eating");
    }

    // The K38 rule waits for a failed food search: a hurt member a little hungry (score 350, under the shelter's 400) with
    // berries in reach still eats before going indoors, as before K38.
    private static void FoodInReachFirst()
    {
        var (world, owner, _) = Village(-6, [new ResourcePlacement(40, 20, ResourceKind.Food, 20)]);
        RunTo(world, 3000);
        world.SetStorageForTest(1, 0, 100, 0);
        world.MoveForTest(owner, 37, 20);
        world.SetHealthForTest(owner, 300_000);
        world.SetHungerForTest(owner, 350_000);
        var events = StepCollect(world, owner, 40);
        Check(events.Any(e => e.Kind == EventKinds.EntityAte), $"ate the berries first ({world.ActionOf(owner)} at {world.PositionOf(owner)})");
    }

    // A save taken at any point while hungry members sleep, wake to search and sleep again must load and stay equal.
    private static void HungryLiveEqualsLoaded()
    {
        var (world, owner, house) = Village(-6);
        RunTo(world, 4390);
        world.SetStorageForTest(1, 0, 100, 0);
        foreach (var p in world.LivePositionsForTest().ToArray()) world.SetHungerForTest(p.Id, 600_000);
        world.MoveForTest(owner, house.X + 6, house.Y);
        int savedAsleep = 0;
        for (int t = 1; t <= 400; t++)
        {
            world.Step();
            if (t % 3 != 0) continue;
            using var ms = new MemoryStream();
            world.Save(ms);
            var loaded = SimulationWorld.Load(new MemoryStream(ms.ToArray()));
            Check(world.StateHash() == loaded.StateHash(), $"tick {t}: hash after load");
            if (!world.IsAsleepForTest(owner) || ++savedAsleep != 3) continue;
            for (int k = 1; k <= 300; k++)
            {
                world.Step();
                loaded.Step();
                if (k % 10 == 0) Check(world.StateHash() == loaded.StateHash(), $"tick {t}+{k}: live and loaded diverge");
            }
        }
        Check(savedAsleep >= 3, $"saved while asleep and hungry ({savedAsleep})");
    }
}
