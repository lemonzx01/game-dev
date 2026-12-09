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
        ("K38 food in hand is food: a hungry carrier takes it to the empty store before bed; wood in hand is not food", FoodInHandGoesHome),
        ("K38 starving and badly hurt with food in hand: it takes the food home and eats", StarvingCarrierEats),
        ("K38 ripe crops are food: the hungry harvest before bed; a hungry child or guard still sleeps", RipeCropsBeforeBed),
        ("K38 resting on is for indoors in the cold: the half-healed hungry get up on a mild day and do not lie down outdoors", MildDayNoRestOn),
        ("K38 the hungry-sleep rule is for town members: a hungry wild deer roams", HungryWildDeerRoams),
        ("K38 default options: coming home leaves the food-search cooldown alone", BodyOffArrivalUnchanged),
    ];

    private static void Check(bool ok, string message)
    {
        if (!ok) throw new Exception(message);
    }

    // 48x28 open grass with no wild food, a town at (12,12) with one built house. Day 1 is mild (the house goes up); later
    // days are summer at `later` degrees. Hunger neither grows nor hurts here; each test empties the store itself.
    private static (SimulationWorld World, long Owner, HouseView House) Village(int later, ResourcePlacement[]? food = null,
        VitalsConfig? vitals = null, int plots = 0, BodyConfig? body = null)
    {
        var rows = Enumerable.Range(0, 28).Select(y => y is 0 or 27 ? new string('^', 48) : "^" + new string('.', 46) + "^").ToArray();
        var climate = ClimateConfig.Default with { SpringTemperature = 12, SummerTemperature = later, DailySwing = 0 };
        var weather = WeatherConfig.Realistic with { SpringWetPerMille = 0, SummerWetPerMille = 0, SummerDroughtPerMille = 0 };
        var world = new SimulationWorld(new SimulationOptions
        {
            WorldId = W, Seed = 17, MapWidth = 48, MapHeight = 28, Map = MapOverride.FromRows(rows, food ?? []),
            Species = Default, Climate = climate, Weather = weather, Calendar = new CalendarConfig(2400, 1),
            Vitals = vitals ?? new VitalsConfig(0, 0, 0, 0, 200, 250_000, 100_000, 4),
            Mind = MindConfig.Default with { FatiguePerTick = 0 },
            Settlements = SettlementConfig.Default with { FarmPlots = plots, FoodTarget = 0, WoodTarget = 0, HouseCost = 20 },
            Body = body ?? BodyConfig.Realistic with { GuardsKeepWatch = false },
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
        // Food in the store again while it sleeps with most of its cooldown to run: it gets up for the store at once (the
        // walk home for food outbids its bed), not when the cooldown ends.
        Until(world, () => world.IsAsleepForTest(owner) && world.FoodSearchForTest(owner).NoFoodUntil - world.LastCompletedTick > 60,
            300, "back in bed after a search");
        world.SetStorageForTest(1, 50, 100, 0);
        Until(world, () => Of(world, owner).Hunger < MindConfig.Default.EatStartNeed, 30, "ate from the restocked store at once");
    }

    // FIX-R4 for the hungry: indoors out of the cold they rest on to RecoveredHealth, as the fed do (the fed run first, as the
    // measure). Each futile food search gets the hungry up; they lie down again, in long spells, not tick by tick.
    private static void HungryHurtGoIndoors()
    {
        foreach (long hunger in new long[] { 0, 600_000 })
        {
            string who = hunger > 0 ? "hungry" : "fed";
            var (world, owner, house) = Village(-6);
            RunTo(world, 3000); // a freezing day
            world.SetStorageForTest(1, 0, 100, 0);
            world.MoveForTest(owner, house.X + 6, house.Y);
            world.SetHealthForTest(owner, 300_000);
            world.SetHungerForTest(owner, hunger);
            Until(world, () => world.PositionOf(owner) == (house.X, house.Y) && world.ActionOf(owner) == ActionKind.Rest, 300,
                $"{who}: resting indoors");
            long arrived = Of(world, owner).Health, firstOut = -1;
            var events = StepCollect(world, owner, (int)(4390 - world.LastCompletedTick), () => firstOut >= 0 || (world.PositionOf(owner) != (house.X, house.Y)
                && (firstOut = Of(world, owner).Health) >= 0)); // to the end of the day, before the sleep window
            Check(firstOut < 0 || firstOut >= BodyConfig.Realistic.RecoveredHealth, $"{who}: stays in until recovered (out at health {firstOut})");
            Check(Of(world, owner).Health > arrived, $"{who}: recovers indoors ({arrived} -> {Of(world, owner).Health})");
            int rests = Started(events, ActionKind.Rest), searches = Started(events, ActionKind.Eat);
            Check(rests <= searches + 2, $"{who}: rests in long spells ({rests} rests, {searches} food searches)");
        }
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

    // Food in hand is food the member knows of: from the centre or from 6 tiles out, the load goes into the store before bed
    // (a running work cooldown may hold it up; it is never in bed with it). Before the K38 review both went to bed holding
    // it while the store stayed empty; from the centre the walk home for food does not apply.
    private static void FoodInHandGoesHome()
    {
        foreach (int dx in new[] { 0, 6 })
        {
            var (world, owner, _) = Village(12);
            RunTo(world, 4402); // in the sleep window
            world.SetStorageForTest(1, 0, 100, 0);
            world.MoveForTest(owner, CentreX + dx, CentreY);
            world.SetHungerForTest(owner, 600_000);
            world.SetCarryForTest(owner, ResourceKind.Food, 4);
            bool inBedWithIt = false, ate = false;
            var events = StepCollect(world, owner, 300, () =>
            {
                inBedWithIt |= world.IsAsleepForTest(owner) && Of(world, owner).CarryAmount > 0;
                return ate = Of(world, owner).Hunger < MindConfig.Default.EatStartNeed;
            });
            var deposit = events.FirstOrDefault(e => e.Kind == EventKinds.Deposited);
            Check(deposit.Kind == EventKinds.Deposited && deposit.Amount == 4 && deposit.Tick <= 4402 + 150,
                $"{dx} tiles out: the load goes into the store ({(deposit.Kind == EventKinds.Deposited ? $"tick {deposit.Tick}" : "never")})");
            Check(!inBedWithIt, $"{dx} tiles out: not in bed with the food");
            Check(ate, $"{dx} tiles out: eats from the store it filled ({world.ActionOf(owner)}, hunger {Of(world, owner).Hunger})");
        }

        // Wood is not food: a hungry member with wood in hand and nothing to eat may go to bed with it, as the fed do.
        var (night, carrier, _) = Village(12);
        RunTo(night, 4402);
        night.SetStorageForTest(1, 0, 100, 0);
        night.MoveForTest(carrier, CentreX + 6, CentreY);
        night.SetHungerForTest(carrier, 600_000);
        night.SetCarryForTest(carrier, ResourceKind.Wood, 4);
        Until(night, () => night.IsAsleepForTest(carrier), 300, "asleep, hungry");
        Check(Of(night, carrier).CarryAmount == 4, $"asleep with the wood ({Of(night, carrier).CarryAmount})");
    }

    // A starving, badly hurt member with food in hand on a mild day: the injured rest (220) used to beat the delivery (150)
    // once the walk home was closed to an empty store, so it rested until it died holding the meal.
    private static void StarvingCarrierEats()
    {
        var (world, owner, _) = Village(12, vitals: new VitalsConfig(0, 0, 417, 0, 100, 250_000, 100_000, 4));
        RunTo(world, 3000);
        world.SetStorageForTest(1, 0, 100, 0);
        world.MoveForTest(owner, CentreX + 6, CentreY);
        world.SetHungerForTest(owner, VitalsConfig.MaxNeed);
        world.SetHealthForTest(owner, 400_000);
        world.SetCarryForTest(owner, ResourceKind.Food, 4);
        long cursor = world.ReadEvents(0, 1).LatestSequence;
        bool deposited = false, ate = false, died = false;
        for (int t = 0; t < 200 && !ate && !died; t++)
        {
            world.Step();
            var page = world.ReadEvents(cursor, 256);
            cursor = page.NextCursor;
            foreach (var e in page.Records)
            {
                deposited |= e.Kind == EventKinds.Deposited && e.Actor == owner;
                ate |= e.Kind == EventKinds.EntityAte && e.Actor == owner;
                died |= e.Kind == EventKinds.EntityDied && e.Target == owner;
            }
        }
        Check(deposited && ate && !died, $"took the food home and ate (deposited {deposited}, ate {ate}, died {died}, tick {world.LastCompletedTick})");
    }

    // Ripe crops are food the town has. The crops here ripen in the night (the day's were harvested): the hungry, asleep
    // with nothing to eat, get up at their next search, harvest into the empty store and eat, as before K38, then sleep.
    // Children and guards do not harvest, so a hungry child and a hungry guard still sleep beside ripe crops (the other
    // adult is fed and asleep, and the guards here do not keep watch).
    private static void RipeCropsBeforeBed()
    {
        var (world, owner, _) = Village(12, plots: 6);
        long other = world.LivePositionsForTest().Select(p => p.Id).First(i => i != owner);
        RunTo(world, 4402);
        world.SetStorageForTest(1, 0, 100, 0);
        foreach (long id in new[] { owner, other })
        {
            world.MoveForTest(id, CentreX + 5, CentreY + 5);
            world.SetHungerForTest(id, 600_000);
        }
        long cursor = world.ReadEvents(0, 1).LatestSequence;
        int harvested = 0;
        bool ripe = false;
        var ate = new HashSet<long>();
        for (int t = 0; t < 800; t++)
        {
            world.Step();
            ripe |= world.ReadSettlements()[0].CropsReady > 0;
            var page = world.ReadEvents(cursor, 256);
            cursor = page.NextCursor;
            foreach (var e in page.Records)
            {
                if (e.Kind == EventKinds.Harvested) harvested += (int)e.Amount;
                if (e.Kind == EventKinds.EntityAte) ate.Add(e.Actor);
            }
        }
        Check(ripe, "crops ripened in the night");
        Check(harvested > 0 && ate.Contains(owner) && ate.Contains(other), $"harvested ({harvested}) and both ate ({ate.Count} ate)");
        Check(world.IsAsleepForTest(owner) && world.IsAsleepForTest(other), "then went to bed");

        var (night, mother, _) = Village(12, plots: 6);
        RunTo(night, 4380);
        var at = night.PositionOf(mother);
        long child = night.SpawnChildForTest(at.X, at.Y, mother);
        long guard = night.LivePositionsForTest().Select(p => p.Id).Single(i => Of(night, i).Job == Job.Guard);
        RunTo(night, 4402);
        night.SetStorageForTest(1, 0, 100, 0);
        foreach (long id in new[] { child, guard }) night.SetHungerForTest(id, 600_000);
        Until(night, () => night.ReadSettlements()[0].CropsReady > 0, 800, "crops ripe (child and guard)");
        // Past their next search with ripe crops in the plots, they are back in bed and still hungry.
        var hungryAsleep = new Dictionary<long, int> { [child] = 0, [guard] = 0 };
        for (int t = 0; t < 300; t++)
        {
            night.Step();
            foreach (long id in new[] { child, guard })
                if (t >= 150 && night.IsAsleepForTest(id) && Of(night, id).Hunger >= MindConfig.Default.EatStartNeed) hungryAsleep[id]++;
        }
        foreach (var (id, who) in new[] { (child, "child"), (guard, "guard") })
            Check(night.ReadSettlements()[0].CropsReady > 0 && hungryAsleep[id] >= 100,
                $"the hungry {who} sleeps beside ripe crops ({hungryAsleep[id]} of 150 ticks; {night.ActionOf(id)} at {night.PositionOf(id)})");
    }

    // Resting on is for indoors in the cold. On a mild day a hungry member at home, past InjuredRestHealth, gets up after its
    // futile food search as the fed do; in the cold away from its house it does not lie down outdoors either.
    private static void MildDayNoRestOn()
    {
        var (world, owner, house) = Village(12);
        RunTo(world, 3000);
        world.SetStorageForTest(1, 0, 100, 0);
        world.MoveForTest(owner, house.X, house.Y);
        world.SetHealthForTest(owner, 600_000);
        world.SetHungerForTest(owner, 600_000);
        var events = StepCollect(world, owner, 200);
        Check(Started(events, ActionKind.Eat) > 0, "searched for food");
        Check(Started(events, ActionKind.Rest) == 0, $"no rest on a mild day ({Started(events, ActionKind.Rest)} rests)");

        var (cold, walker, away) = Village(-6);
        RunTo(cold, 3000);
        cold.SetStorageForTest(1, 0, 100, 0);
        cold.MoveForTest(walker, away.X + 6, away.Y);
        cold.SetHealthForTest(walker, 700_000);
        cold.SetHungerForTest(walker, 600_000);
        var outdoors = StepCollect(cold, walker, 60);
        Check(Started(outdoors, ActionKind.Eat) > 0 && Started(outdoors, ActionKind.Rest) == 0,
            $"no rest outdoors in the cold ({Started(outdoors, ActionKind.Rest)} rests, health {Of(cold, walker).Health})");
    }

    // NothingToEat is for town members. A hungry wild deer with no food in reach roams in its sleep window, as before.
    private static void HungryWildDeerRoams()
    {
        var (world, _, _) = Village(12);
        RunTo(world, 4380);
        world.SubmitCommand(new SpawnEntityCommand(W, God, CommandModes.God, 38, 20, Deer));
        world.Step();
        long deer = world.LivePositionsForTest().Single(p => (p.X, p.Y) == (38, 20)).Id;
        world.SetHungerForTest(deer, 600_000);
        int asleep = 0;
        bool searched = false;
        for (int t = 0; t < 400; t++)
        {
            world.Step();
            if (world.IsAsleepForTest(deer)) asleep++;
            searched |= world.FoodSearchForTest(deer).NoFoodUntil > world.LastCompletedTick;
        }
        Check(searched, "the deer found nothing to eat");
        Check(asleep == 0, $"the hungry deer roams ({asleep} of 400 ticks asleep)");
    }

    // With Body off (default options) the arrival keeps its pre-RD behaviour: the food-search cooldown is left as it was.
    private static void BodyOffArrivalUnchanged()
    {
        var (world, _, _) = Village(12, body: BodyConfig.Default);
        long owner = world.LivePositionsForTest().Select(p => p.Id).First(i => Of(world, i).Job != Job.Guard); // guards have no work
        RunTo(world, 3000);
        world.SetStorageForTest(1, 50, 100, 0);
        world.MoveForTest(owner, CentreX + 12, CentreY);
        world.SetHungerForTest(owner, 600_000);
        Until(world, () => WalkingHome(world, owner) && world.FoodSearchForTest(owner).NoFoodUntil > world.LastCompletedTick, 100,
            "the walk home with the food search on cooldown");
        long until = world.FoodSearchForTest(owner).NoFoodUntil;
        Until(world, () => !WalkingHome(world, owner), 100, "arrival");
        Check(FromCentre(world.PositionOf(owner)) <= 1 && world.LastCompletedTick < until,
            $"arrived home before the cooldown ended (tick {world.LastCompletedTick}, cooldown until {until})");
        Check(world.FoodSearchForTest(owner).NoFoodUntil == until, "the cooldown is left alone");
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
