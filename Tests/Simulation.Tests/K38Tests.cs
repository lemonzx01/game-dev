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
        ("K38 food in hand is food: a hungry carrier takes it to the empty store before bed, its search just failed or not; wood in hand is not food", FoodInHandGoesHome),
        ("K38 starving and badly hurt with food in hand: it takes the food home and eats", StarvingCarrierEats),
        ("K38 ripe crops are food: the hungry harvest before bed; a hungry child or guard still sleeps", RipeCropsBeforeBed),
        ("K38 resting on is for indoors in the cold: the half-healed hungry get up on a mild day and do not lie down outdoors", MildDayNoRestOn),
        ("K38 the hungry-sleep rule is for town members: a hungry wild deer roams", HungryWildDeerRoams),
        ("K38 default options: coming home leaves the food-search cooldown alone", BodyOffArrivalUnchanged),
        ("K38 badly hurt with a ripe crop it cannot work: indoors at once, then heals and harvests; a loaded copy the same", HurtWithRipeCrop),
        ("K38 feverish and hungry at night with a ripe crop: asleep at home", SickWithRipeCrop),
        ("K38 badly hurt with food in hand: it puts the food in the store and eats, from the town centre or 6 tiles out; in the cold before it goes indoors, and starving on a mild day", HurtCarrierAtCentre),
        ("K38 a ripe crop beyond the harvest search does not keep a hungry member from bed", RipeCropOutOfReach),
        ("K38 beyond the town grounds any ripe crop counts: work walks it home first, and it harvests before bed", RipeCropHomeFirst),
        ("K38 a hungry parent with food in hand feeds its hungry child first: by day before taking the food home, at night before bed", ParentFeedsChildFirst),
        ("K38 a worker with food in hand at the town centre, its search just failed, delivers it before it starts for bed", WorkerDeliversAtCentre),
        ("K38 a badly hurt or feverish hungry parent with food in hand takes it to the store and eats, though its hungry child is in reach", HurtParentTakesFoodHome),
        ("K38 a member walking home from a trip counts any ripe crop, as work walks it home first: inside the grounds and beyond the harvest search, it harvests before bed", TripHomeFirst),
        ("K38 a ripe crop by a danger the member remembers does not keep it from bed: the harvest search keeps clear of it", RipeCropByDanger),
        ("K38 growing crops are not food: beside plots one short of ripe, a hungry worker goes to bed at home", UnripeCropsNotFood),
        ("K38 worn out at its bed with a ripe crop in reach, it beds down hungry; fresh, it gets up to harvest", WornOutBedsDown),
        ("K38 a badly hurt hungry trader on its way home with unsold food sleeps where it stands: a member on a trip is not walked home for needs", ReturningTraderSleeps),
        ("K38 a fit hungry trader on its way home with unsold food carries it on: the trip's food goes into the store and it eats before bed", FitTraderCarriesOn),
        ("K38 a worn-out hungry parent with food in hand keeps it for its hungry child: it rests, then feeds the child before any goes to the store", WornParentFeedsChild),
        ("K38 a worn-out hungry parent arriving at its bed with food in hand, its hungry child in reach, is not put to bed with it: it rests, then feeds the child; a loaded copy the same", WornParentStaysUp),
        ("K38 a thirsty member at the town centre with no water in reach searches again when its cooldown ends, not every few ticks", ThirstyAtCentreWaits),
        ("K38 a hungry member with no house, asleep on the town centre tile, gets up for a refilled store at once, as one asleep in its house does", HomelessSleeperGetsUp),
        ("K38 with the store still empty the hungry sleeper at the town centre sleeps on: it gets up only to search when its cooldown ends, and walks nowhere", HomelessSleeperEmptyStore),
        ("K38 asleep a tile from the town centre it gets up for the refilled store too; walled in where it cannot walk to the store, it sleeps on", SleeperBesideCentre),
        ("K38 the refilled store gets a sleeper up for food only: thirsty beside it, its water search waits for its own cooldown", StoreWakesForFoodOnly),
        ("K38 a sleeper got up by the refilled store: live equals saved and loaded", StoreWakeLiveEqualsLoaded),
        ("K38 a walk indoors whose route is searched a tick late, as the food-search cooldown ends, goes to the house, not past it to the empty store", LateRouteGoesIndoors),
        ("K38 a walk indoors searched again round a blocked way, the food-search cooldown ended meanwhile, goes on to the house, not to the empty store", BlockedRouteGoesIndoors),
        ("K38 resting on is for the hungry, in cold that can hurt: with the weather off, or fed since its search failed, the half-healed at home at -6 degrees do not lie down", RestOnNeedsColdAndHunger),
        ("K38 the town centre reaches one tile: a tile out a worker is not walked home for water, for the stocked store or with food in hand; from two tiles out it is, at once", OneTileIsAtCentre),
        ("K38 resting on is for one's own house: however strong the wish to rest, the half-healed hungry asleep in another's house are not got up to rest there", OwnHouseOnly),
    ];

    private static void Check(bool ok, string message)
    {
        if (!ok) throw new Exception(message);
    }

    // 48x28 open grass with no wild food, a town at (12,12) with one built house. Day 1 is mild (the house goes up); later
    // days are summer at `later` degrees. Hunger neither grows nor hurts here; each test empties the store itself.
    // `weatherOff`: the same temperatures with the weather system off, so the cold hurts no one.
    private static (SimulationWorld World, long Owner, HouseView House) Village(int later, ResourcePlacement[]? food = null,
        VitalsConfig? vitals = null, int plots = 0, BodyConfig? body = null, bool parents = false, bool disease = false, bool weatherOff = false)
    {
        var rows = Enumerable.Range(0, 28).Select(y => y is 0 or 27 ? new string('^', 48) : "^" + new string('.', 46) + "^").ToArray();
        var climate = ClimateConfig.Default with { SpringTemperature = 12, SummerTemperature = later, DailySwing = 0 };
        var weather = (weatherOff ? WeatherConfig.Default : WeatherConfig.Realistic) with { SpringWetPerMille = 0, SummerWetPerMille = 0, SummerDroughtPerMille = 0 };
        var world = new SimulationWorld(new SimulationOptions
        {
            WorldId = W, Seed = 17, MapWidth = 48, MapHeight = 28, Map = MapOverride.FromRows(rows, food ?? []),
            Species = Default, Climate = climate, Weather = weather, Calendar = new CalendarConfig(2400, 1),
            Vitals = vitals ?? new VitalsConfig(0, 0, 0, 0, 200, 250_000, 100_000, 4),
            Mind = MindConfig.Default with { FatiguePerTick = 0 },
            Settlements = SettlementConfig.Default with { FarmPlots = plots, FoodTarget = 0, WoodTarget = 0, HouseCost = 20, ParentsFeedChildren = parents },
            Body = body ?? BodyConfig.Realistic with { GuardsKeepWatch = false },
            Disease = disease ? DiseaseConfig.Default with { Enabled = true, IncubationTicks = 1, FeverDamage = 0, OutbreakPerMille = 0,
                SpreadPerMille = 0, WoundPerMille = 0, CarcassPerMille = 0 } : DiseaseConfig.Default,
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

    /// <summary>The member that is not a guard, housed (moved into the built house if it has none).</summary>
    private static (long Id, HouseView House) Worker(SimulationWorld w)
    {
        long m = w.LivePositionsForTest().Select(p => p.Id).First(i => Of(w, i).Job != Job.Guard);
        if (w.HouseIdOf(m) == 0) w.MoveIntoHouseForTest(m, w.ReadHouses(1).First(h => h.Built).Id);
        return (m, w.ReadHouses(1).Single(h => h.Id == w.HouseIdOf(m)));
    }

    /// <summary>Empties the store and every plot, then ripens the given plots.</summary>
    private static void Famine(SimulationWorld w, params int[] ripe)
    {
        w.SetStorageForTest(1, 0, 100, 0);
        for (int i = 0; i < w.PlotsForTest(1).Length; i++) w.SetCropForTest(1, i, ripe.Contains(i) ? 5 : 0);
    }

    /// <summary>Steps up to `ticks`, until `done`, counting the events of `kind` by `actor` (units, and the first tick).</summary>
    private static (int Units, long First) Watch(SimulationWorld w, long actor, int kind, int ticks, Func<bool>? done = null)
    {
        long cursor = w.ReadEvents(0, 1).LatestSequence, first = -1;
        int units = 0;
        for (int t = 0; t < ticks && !(done?.Invoke() ?? false); t++)
        {
            w.Step();
            var page = w.ReadEvents(cursor, 256);
            cursor = page.NextCursor;
            foreach (var e in page.Records)
                if (e.Kind == kind && e.Actor == actor) { units += (int)e.Amount; if (first < 0) first = e.Tick; }
        }
        return (units, first);
    }

    /// <summary>Steps until `id` is asleep (at most `ticks`): the tick of its first harvest and of its first start for bed, or -1.</summary>
    private static (long Harvest, long Bed) HarvestThenBed(SimulationWorld w, long id, int ticks)
    {
        var events = StepCollect(w, id, ticks, () => w.IsAsleepForTest(id));
        long First(Func<WorldEvent, bool> which) => events.Where(which).Select(e => e.Tick).DefaultIfEmpty(-1).First();
        return (First(e => e.Kind == EventKinds.Harvested), First(e => e.Kind == EventKinds.ActionStarted && e.Reason == (int)ActionKind.Sleep));
    }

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

    // Food in hand is food the member knows of: a worker at the centre delivers it (its work), from 6 tiles out the walk
    // home takes it to the store; either way the load goes into the store before bed (a running work cooldown may hold it
    // up; it is never in bed with it) and it eats there. Before the K38 review both went to bed holding it while the store
    // stayed empty. (The carrier is a worker: the game never lets a guard carry.)
    private static void FoodInHandGoesHome()
    {
        // `searched`: its food search found nothing a moment ago, so it thinks with the cooldown running (as after any
        // action that ends within it) and the K38 rule decides; otherwise its first search fails and work goes on.
        foreach (var (dx, searched) in new[] { (0, false), (6, false), (0, true), (6, true) })
        {
            var (world, _, _) = Village(12);
            RunTo(world, 4402); // in the sleep window
            var (owner, _) = Worker(world);
            world.SetStorageForTest(1, 0, 100, 0);
            world.MoveForTest(owner, CentreX + dx, CentreY);
            world.SetHungerForTest(owner, 600_000);
            world.SetCarryForTest(owner, ResourceKind.Food, 4);
            if (searched) world.SetFoodSearchForTest(owner, world.LastCompletedTick + 100);
            bool inBedWithIt = false, ate = false;
            var events = StepCollect(world, owner, 300, () =>
            {
                inBedWithIt |= world.IsAsleepForTest(owner) && Of(world, owner).CarryAmount > 0;
                return ate = Of(world, owner).Hunger < MindConfig.Default.EatStartNeed;
            });
            var deposit = events.FirstOrDefault(e => e.Kind == EventKinds.Deposited);
            Check(deposit.Kind == EventKinds.Deposited && deposit.Amount == 4 && deposit.Tick <= 4402 + 150,
                $"{dx} tiles out{(searched ? ", searched" : "")}: the load goes into the store ({(deposit.Kind == EventKinds.Deposited ? $"tick {deposit.Tick}" : "never")})");
            Check(!inBedWithIt, $"{dx} tiles out{(searched ? ", searched" : "")}: not in bed with the food");
            Check(ate, $"{dx} tiles out{(searched ? ", searched" : "")}: eats from the store it filled ({world.ActionOf(owner)}, hunger {Of(world, owner).Hunger})");
        }

        // Wood is not food: a hungry member with wood in hand and nothing to eat may go to bed with it, as the fed do.
        var (night, _, _) = Village(12);
        RunTo(night, 4402);
        var (carrier, _) = Worker(night);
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
        var (world, _, _) = Village(12, vitals: new VitalsConfig(0, 0, 417, 0, 100, 250_000, 100_000, 4));
        RunTo(world, 3000);
        var (owner, _) = Worker(world);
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

    // With K24 a sleeper has a roof in any built house, but whoever rests has one only in its own. The wish to rest is set
    // above sleep's here (a valid option), so a sleeper that counted as resting on indoors would get up for it.
    private static void OwnHouseOnly()
    {
        foreach (bool own in new[] { false, true })
        {
            var (world, owner, house) = Village(-8, body: BodyConfig.Realistic with { GuardsKeepWatch = false, InjuredRestScore = 900 });
            long other = world.LivePositionsForTest().Select(p => p.Id).First(i => i != owner);
            long sleeper = own ? owner : other;
            RunTo(world, 2400 + 100);
            world.SetStorageForTest(1, 0, 0, 0);
            Check(own || world.HouseIdOf(other) != house.Id, "the sleeper does not live there");
            world.MoveForTest(sleeper, house.X, house.Y);
            world.SetHealthForTest(sleeper, 600_000);
            world.SetHungerForTest(sleeper, 350_000);
            world.SetFoodSearchForTest(sleeper, world.LastCompletedTick + 300);
            world.SetMindForTest(sleeper, ActionKind.Sleep, resting: true);
            var events = StepCollect(world, sleeper, 100);
            Check(Started(events, ActionKind.Rest) > 0 == own, $"own house {own}: {Started(events, ActionKind.Rest)} rests, {world.ActionOf(sleeper)}");
        }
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

    // Badly hurt (300k), hungry, its search failed, the store empty and one plot ripe, 6 tiles from its house in the cold.
    // It would rest rather than work, so the crop is no food it would fetch: it goes indoors at once (cfb8bbc left it resting
    // outdoors, and with the game's healing rate it died of exposure). Healed past InjuredRestHealth it is fit to work, gets
    // up and harvests: the crop is food it would fetch now, so it does not rest on to RecoveredHealth as those with nothing
    // to eat do (resting on, it harvested 505 ticks later, at health 801,200 instead of 550,200). A copy loaded indoors
    // lives the same life.
    private static void HurtWithRipeCrop()
    {
        var (world, _, _) = Village(-6, plots: 6);
        RunTo(world, 3000);
        var (m, house) = Worker(world);
        Famine(world, 0);
        world.MoveForTest(m, house.X + 6, house.Y);
        world.SetHealthForTest(m, 300_000);
        world.SetHungerForTest(m, 600_000);
        Until(world, () => world.PositionOf(m) == (house.X, house.Y), 60, "indoors");
        using var ms = new MemoryStream();
        world.Save(ms);
        var copy = SimulationWorld.Load(new MemoryStream(ms.ToArray()));
        long cursor = world.ReadEvents(0, 1).LatestSequence;
        int harvested = 0;
        for (int t = 1; t <= 1600 && harvested == 0; t++)
        {
            world.Step();
            copy.Step();
            if (t % 25 == 0) Check(copy.StateHash() == world.StateHash(), $"tick {world.LastCompletedTick}: the loaded copy diverges");
            var page = world.ReadEvents(cursor, 256);
            cursor = page.NextCursor;
            foreach (var e in page.Records)
            {
                if (e.Kind != EventKinds.Harvested || e.Actor != m) continue;
                harvested += (int)e.Amount;
                Check(Of(world, m).Health >= 500_000, $"harvests only once healed ({Of(world, m).Health})");
                Check(Of(world, m).Health < BodyConfig.Realistic.RecoveredHealth,
                    $"fit to work, it gets up for the crop: it does not rest on to RecoveredHealth first (harvest at health {Of(world, m).Health})");
            }
        }
        Check(harvested > 0, $"healed, it harvested (health {Of(world, m).Health})");
    }

    // Feverish, hungry, its search failed, the store empty and one plot ripe, at night in the cold: it would rest rather
    // than work, so it sleeps at home (cfb8bbc kept it resting outdoors all night).
    private static void SickWithRipeCrop()
    {
        var (world, _, _) = Village(-6, plots: 6, disease: true);
        RunTo(world, 4370);
        var (m, house) = Worker(world);
        world.InfectForTest(m);
        Famine(world, 0);
        world.MoveForTest(m, house.X + 6, house.Y);
        world.SetHealthForTest(m, 700_000);
        world.SetHungerForTest(m, 600_000);
        Until(world, () => world.IsAsleepForTest(m) && world.PositionOf(m) == (house.X, house.Y), 200, "asleep at home");
        Check(world.IllnessForTest(m) != Illness.None && world.PlotsForTest(1)[0].Crop == 5, $"feverish ({world.IllnessForTest(m)}), the crop still there");
    }

    // Badly hurt and hungry, holding 4 food, the store empty: it would rest rather than work, so its work would not deliver
    // the load. The walk home takes it to the store, also from where it stands at the centre (there on the spot), and it
    // eats. In the cold it never stands in its house holding the food; it goes indoors after (cfb8bbc rested outdoors
    // holding the food; 128a735 went indoors first and walked the food back from its house). Starving on a mild day at the
    // centre, it used to rest beside the empty store until it died holding the meal, as on main.
    private static void HurtCarrierAtCentre()
    {
        foreach (var (later, dx, dy, hunger, health) in new[]
            { (-6, 0, 0, 600_000L, 300_000L), (-6, 6, 2, 600_000L, 300_000L), (12, 0, 0, VitalsConfig.MaxNeed, 400_000L) })
        {
            var (world, _, _) = Village(later, vitals: later < 0 ? null : new VitalsConfig(0, 0, 417, 0, 100, 250_000, 100_000, 4));
            RunTo(world, 3000);
            var (m, house) = Worker(world);
            Famine(world);
            world.MoveForTest(m, CentreX + dx, CentreY + dy);
            world.SetHealthForTest(m, health);
            world.SetHungerForTest(m, hunger);
            world.SetCarryForTest(m, ResourceKind.Food, 4);
            bool indoorsWithIt = false;
            var events = StepCollect(world, m, 200, () =>
            {
                indoorsWithIt |= world.PositionOf(m) == (house.X, house.Y) && Of(world, m).CarryAmount > 0;
                return Of(world, m).Hunger < MindConfig.Default.EatStartNeed;
            });
            var deposit = events.FirstOrDefault(e => e.Kind == EventKinds.Deposited);
            var meal = events.FirstOrDefault(e => e.Kind == EventKinds.EntityAte);
            string where = $"{later} degrees, {dx} tiles out";
            Check(deposit.Kind == EventKinds.Deposited && deposit.Amount == 4 && meal.Kind == EventKinds.EntityAte && meal.Tick >= deposit.Tick,
                $"{where}: the 4 in the store ({deposit.Amount} at {deposit.Tick}), then a meal (at {meal.Tick}); {world.ActionOf(m)}, carry {Of(world, m).CarryAmount}");
            Check(!indoorsWithIt, $"{where}: never in its house holding the food");
            if (later < 0) Until(world, () => world.PositionOf(m) == (house.X, house.Y), 100, "then indoors");
        }
    }

    // At night, hungry, its search failed, the store empty, standing 10 tiles from the centre (inside the grounds) with the
    // only ripe plot beyond the harvest search's reach (8). The crop is no food it would fetch from here, so it goes to bed;
    // from home the plot is in reach, so it harvests, eats and sleeps (cfb8bbc kept it wandering after the unreachable crop).
    private static void RipeCropOutOfReach()
    {
        var (world, _, _) = Village(-6, plots: 6);
        RunTo(world, 4380);
        var (m, house) = Worker(world);
        (int X, int Y) at = (CentreX + 10, CentreY);
        var plots = world.PlotsForTest(1);
        int far = Enumerable.Range(0, plots.Length).OrderByDescending(i => Math.Max(Math.Abs(plots[i].X - at.X), Math.Abs(plots[i].Y - at.Y))).First();
        Check(Math.Max(Math.Abs(plots[far].X - at.X), Math.Abs(plots[far].Y - at.Y)) > 8, "the ripe plot is beyond the search");
        Famine(world, far);
        world.MoveForTest(m, at.X, at.Y);
        world.SetHealthForTest(m, 700_000);
        world.SetHungerForTest(m, 600_000);
        var harvest = Watch(world, m, EventKinds.Harvested, 410, () => world.IsAsleepForTest(m) && Of(world, m).Hunger < 300_000);
        Check(harvest.Units > 0 && world.IsAsleepForTest(m), $"harvested ({harvest.Units}), ate and asleep ({world.ActionOf(m)} at {world.PositionOf(m)})");
    }

    // In the sleep window, hungry, its search failed a moment ago, the store empty, 12 tiles from the centre: beyond the
    // grounds (10), where work walks a member home before anything else. The only ripe plot is beyond the harvest search
    // from there but in reach from home, so it counts: the member walks home and harvests before it goes to bed.
    private static void RipeCropHomeFirst()
    {
        var (world, _, _) = Village(-6, plots: 6);
        RunTo(world, 4402);
        var (m, _) = Worker(world);
        (int X, int Y) at = (CentreX + 12, CentreY);
        var plots = world.PlotsForTest(1);
        int far = Enumerable.Range(0, plots.Length).OrderByDescending(i => Math.Max(Math.Abs(plots[i].X - at.X), Math.Abs(plots[i].Y - at.Y))).First();
        Check(Math.Max(Math.Abs(plots[far].X - at.X), Math.Abs(plots[far].Y - at.Y)) > 8, "the ripe plot is beyond the search");
        Famine(world, far);
        world.MoveForTest(m, at.X, at.Y);
        world.SetHealthForTest(m, 700_000);
        world.SetHungerForTest(m, 600_000);
        world.SetFoodSearchForTest(m, world.LastCompletedTick + 100);
        var (harvest, bed) = HarvestThenBed(world, m, 410);
        Check(harvest >= 0 && (bed < 0 || bed > harvest) && world.IsAsleepForTest(m),
            $"harvested (tick {harvest}) before it started for bed (tick {bed}), then asleep ({world.ActionOf(m)} at {world.PositionOf(m)})");
    }

    // A hungry parent (600k) holding 4 food, the store empty; its child, hungry (250k), is a tile away. By day it feeds the
    // child from its hands first, as f4f5bbe did, instead of taking the food to the store: main and cfb8bbc took it to the
    // store first (in at tick 3014) and fed the child from the store 20 ticks later. In the sleep window, its search just
    // failed, it feeds the child before it goes to bed (main went to bed and left the child unfed): work would feed the
    // child, so the food in its hands counts.
    private static void ParentFeedsChildFirst()
    {
        foreach (var (start, searched) in new[] { (3000L, false), (4402L, true) })
        {
            var (world, _, _) = Village(12, parents: true);
            RunTo(world, start);
            var (p, house) = Worker(world);
            Famine(world);
            long child = world.SpawnChildForTest(CentreX + 7, CentreY, p);
            world.MoveIntoHouseForTest(child, house.Id);
            world.SetHungerForTest(child, 250_000);
            world.MoveForTest(p, CentreX + 6, CentreY);
            world.SetHungerForTest(p, 600_000);
            world.SetCarryForTest(p, ResourceKind.Food, 4);
            if (searched) world.SetFoodSearchForTest(p, world.LastCompletedTick + 100);
            long cursor = world.ReadEvents(0, 1).LatestSequence, fed = -1, deposited = -1, asleep = -1;
            for (int t = 0; t < 200 && fed < 0; t++)
            {
                world.Step();
                if (asleep < 0 && world.IsAsleepForTest(p)) asleep = world.LastCompletedTick;
                var page = world.ReadEvents(cursor, 256);
                cursor = page.NextCursor;
                foreach (var e in page.Records)
                {
                    if (e.Actor == p && e.Kind == EventKinds.ChildFed && fed < 0) fed = e.Tick;
                    if (e.Actor == p && e.Kind == EventKinds.Deposited && deposited < 0) deposited = e.Tick;
                }
            }
            Check(fed > 0 && deposited < 0 && asleep < 0,
                $"tick {start}: the child was fed first (fed at {fed}, deposited at {deposited}, asleep at {asleep})");
        }
    }

    // In the sleep window, a hungry worker at the town centre holding 4 food, its search just failed, the store empty. Its
    // work delivers the load where it stands, so the food in hand counts: it delivers and eats before it starts for bed.
    // (The walk home does not take a member that works first from the centre, where its work delivers; without the food in
    // hand counting, it starts for bed and turns back only once out of the centre.)
    private static void WorkerDeliversAtCentre()
    {
        var (world, _, _) = Village(12);
        RunTo(world, 4402);
        var (m, _) = Worker(world);
        world.SetStorageForTest(1, 0, 100, 0);
        world.MoveForTest(m, CentreX, CentreY);
        world.SetHungerForTest(m, 600_000);
        world.SetCarryForTest(m, ResourceKind.Food, 4);
        world.SetFoodSearchForTest(m, world.LastCompletedTick + 100);
        var events = StepCollect(world, m, 100, () => Of(world, m).Hunger < MindConfig.Default.EatStartNeed);
        var deposit = events.FirstOrDefault(e => e.Kind == EventKinds.Deposited);
        var bed = events.FirstOrDefault(e => e.Kind == EventKinds.ActionStarted && e.Reason == (int)ActionKind.Sleep);
        Check(deposit.Kind == EventKinds.Deposited && deposit.Amount == 4, "the load goes into the store");
        Check(bed.Kind != EventKinds.ActionStarted, $"before it starts for bed (bed at {bed.Tick}, deposit at {deposit.Tick})");
        Check(Of(world, m).Hunger < MindConfig.Default.EatStartNeed, "and it eats");
    }

    // A hungry parent holding 4 food, the store empty, its hungry child (250k) a tile away. Badly hurt and starving, or
    // feverish, it rests rather than work, so its work would never feed the child from its hands: it takes the food to the
    // store and eats there, as cfb8bbc did (128a735 kept it resting with the food; starving, it died holding the meal).
    private static void HurtParentTakesFoodHome()
    {
        foreach (var (sick, hunger, health) in new[] { (false, VitalsConfig.MaxNeed, 400_000L), (true, 600_000L, 700_000L) })
        {
            var (world, _, _) = Village(12, vitals: new VitalsConfig(0, 0, 417, 0, 100, 250_000, 100_000, 4), parents: true, disease: sick);
            RunTo(world, 3000);
            var (p, house) = Worker(world);
            Famine(world);
            long child = world.SpawnChildForTest(CentreX + 7, CentreY, p);
            world.MoveIntoHouseForTest(child, house.Id);
            world.SetHungerForTest(child, 250_000);
            world.MoveForTest(p, CentreX + 6, CentreY);
            world.SetHungerForTest(p, hunger);
            world.SetHealthForTest(p, health);
            if (sick) world.InfectForTest(p);
            world.SetCarryForTest(p, ResourceKind.Food, 4);
            var events = StepCollect(world, p, 200, () => Of(world, p).Hunger < MindConfig.Default.EatStartNeed);
            var deposit = events.FirstOrDefault(e => e.Kind == EventKinds.Deposited);
            string who = sick ? "feverish" : "badly hurt";
            Check(!sick || world.IllnessForTest(p) != Illness.None, "feverish");
            Check(deposit.Kind == EventKinds.Deposited && deposit.Amount == 4 && events.Any(e => e.Kind == EventKinds.EntityAte),
                $"{who}: the food in the store ({deposit.Amount}) and a meal; {world.ActionOf(p)}, carry {Of(world, p).CarryAmount}");
        }
    }

    // In the sleep window, hungry, its search just failed, the store empty: a member on its way home from a trip, 10 tiles
    // from the centre (inside the grounds) with the only ripe plot beyond the harvest search. Work walks a member on a trip
    // home before anything else, so the crop counts: it walks home and harvests (128a735 slept where it stood, outdoors, as
    // members on a trip do).
    private static void TripHomeFirst()
    {
        var (world, _, _) = Village(-6, plots: 6);
        RunTo(world, 4402);
        var (m, _) = Worker(world);
        (int X, int Y) at = (CentreX + 10, CentreY);
        var plots = world.PlotsForTest(1);
        int far = Enumerable.Range(0, plots.Length).OrderByDescending(i => Math.Max(Math.Abs(plots[i].X - at.X), Math.Abs(plots[i].Y - at.Y))).First();
        Check(Math.Max(Math.Abs(plots[far].X - at.X), Math.Abs(plots[far].Y - at.Y)) > 8, "the ripe plot is beyond the search");
        Famine(world, far);
        var town = world.ReadSettlements()[0];
        world.SetTradeStateForTest(m, 0, true, WorkGoal.ReturnHome);
        world.SetSettlementCountersForTest(1, town.Population, town.Guards, 1);
        world.MoveForTest(m, at.X, at.Y);
        world.SetHealthForTest(m, 700_000);
        world.SetHungerForTest(m, 600_000);
        world.SetFoodSearchForTest(m, world.LastCompletedTick + 100);
        var (harvest, bed) = HarvestThenBed(world, m, 810);
        Check(harvest >= 0 && (bed < 0 || bed > harvest) && world.IsAsleepForTest(m) && FromCentre(world.PositionOf(m)) < 10,
            $"harvested (tick {harvest}) before it started for bed (tick {bed}), then asleep at home ({world.ActionOf(m)} at {world.PositionOf(m)})");
    }

    // In the sleep window, hungry, its search just failed, the store empty, at its house. The only ripe plot is in reach but
    // by a danger it remembers, which the harvest search keeps clear of: no food it would fetch, so it goes to bed (128a735
    // kept it up all night, every harvest search failing). Without the memory, or with the danger remembered elsewhere (not
    // near the plot), it harvests.
    private static void RipeCropByDanger()
    {
        foreach (string memory in new[] { "by the crop", "elsewhere", "none" })
        {
            var (world, _, _) = Village(12, plots: 6);
            RunTo(world, 4402);
            var (m, house) = Worker(world);
            var plots = world.PlotsForTest(1);
            int near = Enumerable.Range(0, plots.Length).OrderBy(i => Math.Max(Math.Abs(plots[i].X - house.X), Math.Abs(plots[i].Y - house.Y))).First();
            Famine(world, near);
            world.MoveForTest(m, house.X, house.Y);
            if (memory == "by the crop") world.RememberDangerForTest(m, plots[near].X, plots[near].Y);
            if (memory == "elsewhere") world.RememberDangerForTest(m, 2, 2);
            world.SetHealthForTest(m, 700_000);
            world.SetHungerForTest(m, 600_000);
            world.SetFoodSearchForTest(m, world.LastCompletedTick + 100);
            var events = StepCollect(world, m, 100);
            int harvested = events.Where(e => e.Kind == EventKinds.Harvested).Sum(e => (int)e.Amount);
            int failedWork = events.Count(e => e.Kind == EventKinds.PathFailed && e.Reason == (int)ActionKind.Work);
            if (memory == "by the crop")
                Check(world.IsAsleepForTest(m) && harvested == 0 && failedWork == 0,
                    $"by the danger: asleep ({world.ActionOf(m)} at {world.PositionOf(m)}), harvested {harvested}, failed work searches {failedWork}");
            else
                Check(harvested > 0, $"danger remembered {memory}: it harvests ({harvested})");
        }
    }

    // In the sleep window, hungry, its search just failed, the store empty, 4 tiles from the centre beside plots that are all
    // growing, one short of ripe: no food in reach, so it goes to bed at home (without the ripeness test any plot counted as
    // food and it stayed up all night beside the fields).
    private static void UnripeCropsNotFood()
    {
        var (world, _, _) = Village(12, plots: 6);
        RunTo(world, 4402);
        var (m, house) = Worker(world);
        Famine(world);
        int unripe = SettlementConfig.Default.HarvestMinCrop - 1;
        for (int i = 0; i < world.PlotsForTest(1).Length; i++) world.SetCropForTest(1, i, unripe);
        world.MoveForTest(m, CentreX + 4, CentreY);
        world.SetHungerForTest(m, 600_000);
        world.SetFoodSearchForTest(m, world.LastCompletedTick + 100);
        Until(world, () => world.IsAsleepForTest(m) && world.PositionOf(m) == (house.X, house.Y), 40, "asleep at home beside the growing crops");
        Check(world.PlotsForTest(1).All(p => p.Crop == unripe), "the crops still one short of ripe");
    }

    // Walking home to bed in the sleep window, hungry, its search just failed, the store empty, a ripe plot in reach of its
    // house. Worn out on arrival (fatigue crosses RestStartFatigue on the way, between two thinks), it would rest rather than
    // work, so the crop is not food it would fetch: it beds down (sleep recovers fatigue faster than rest), and harvests when
    // it wakes. Fresh, the bed-down replans: its work would harvest the crop.
    private static void WornOutBedsDown()
    {
        foreach (bool worn in new[] { true, false })
        {
            var (world, _, _) = Village(12, plots: 6);
            RunTo(world, 4402);
            var (m, house) = Worker(world);
            var plots = world.PlotsForTest(1);
            int near = Enumerable.Range(0, plots.Length).OrderBy(i => Math.Max(Math.Abs(plots[i].X - house.X), Math.Abs(plots[i].Y - house.Y))).First();
            Famine(world, near);
            world.MoveForTest(m, house.X, house.Y);
            world.SetHungerForTest(m, 600_000);
            world.SetFoodSearchForTest(m, world.LastCompletedTick + 100);
            world.SetMindForTest(m, ActionKind.Sleep, false); // arriving home to sleep
            world.SetFatigueForTest(m, worn ? MindConfig.Default.RestStartFatigue : 0);
            world.SleepOrReplanForTest(m);
            Check(world.IsAsleepForTest(m) == worn, $"{(worn ? "worn out: asleep" : "fresh: up to harvest")} ({world.ActionOf(m)}, asleep {world.IsAsleepForTest(m)})");
        }
    }

    // A badly hurt, hungry trader on its way home (on a trip with no partner: its goods sold or the trip failed), holding 4
    // unsold food, in the sleep window, its search just failed, the home store empty. A member on a trip is not walked home
    // for needs, and resting, it does no work that would carry the food home, so it has nothing to eat it would go and get:
    // it sleeps where it stands, as a fed hurt trader does, rather than resting awake beside the food. (An outbound trader's
    // cargo, for sale, is left out by the same checks; a one-town village cannot set one up.)
    private static void ReturningTraderSleeps()
    {
        var (world, _, _) = Village(12);
        RunTo(world, 4402);
        var (m, _) = Worker(world);
        Famine(world);
        var town = world.ReadSettlements()[0];
        world.SetTradeStateForTest(m, 0, true);
        world.SetSettlementCountersForTest(1, town.Population, town.Guards, 1);
        world.MoveForTest(m, CentreX + 6, CentreY + 6);
        world.SetHealthForTest(m, 300_000);
        world.SetHungerForTest(m, 600_000);
        world.SetCarryForTest(m, ResourceKind.Food, 4);
        world.SetFoodSearchForTest(m, world.LastCompletedTick + 100);
        Until(world, () => world.IsAsleepForTest(m), 60, $"the hurt trader asleep ({world.ActionOf(m)} at {world.PositionOf(m)})");
        Check(Of(world, m).CarryAmount == 4 && world.PositionOf(m) == (CentreX + 6, CentreY + 6),
            $"asleep where it stood with the food (carry {Of(world, m).CarryAmount} at {world.PositionOf(m)})");
    }

    // The same trader fit to work. The trip's food in its hands is not its own load, but it is food it would fetch: its
    // work carries the load on home, where the trip ends and the load goes into the store. Hungry at night, its search
    // just failed and the store empty, it does not bed down where it stands: it walks home, the food goes in, it eats,
    // and then it sleeps.
    private static void FitTraderCarriesOn()
    {
        var (world, _, _) = Village(12);
        RunTo(world, 4402);
        var (m, _) = Worker(world);
        Famine(world);
        var town = world.ReadSettlements()[0];
        world.SetTradeStateForTest(m, 0, true);
        world.SetSettlementCountersForTest(1, town.Population, town.Guards, 1);
        world.MoveForTest(m, CentreX + 6, CentreY + 6);
        world.SetHungerForTest(m, 600_000);
        world.SetCarryForTest(m, ResourceKind.Food, 4);
        world.SetFoodSearchForTest(m, world.LastCompletedTick + 100);
        int asleepWithFood = 0;
        var events = StepCollect(world, m, 60, () =>
        {
            if (world.IsAsleepForTest(m) && Of(world, m).CarryAmount > 0) asleepWithFood++;
            return Of(world, m).Hunger < MindConfig.Default.EatStartNeed;
        });
        long deposited = events.Where(e => e.Kind == EventKinds.Deposited && e.Amount == 4).Select(e => e.Tick).FirstOrDefault(-1);
        long ate = events.Where(e => e.Kind == EventKinds.EntityAte).Select(e => e.Tick).FirstOrDefault(-1);
        Check(asleepWithFood == 0 && deposited > 0 && ate >= deposited,
            $"the fit trader carries its food home and eats (in the store at {deposited}, ate at {ate}, {asleepWithFood} ticks asleep with the food in hand)");
        Until(world, () => world.IsAsleepForTest(m), 60, "fed, the trader asleep");
    }

    // A hungry parent holding 4 food, its search just failed, the store empty; its hungry child (250k), of its household,
    // is in reach. Worn out (fatigue past RestStartFatigue), it rests rather than work, but only a while: then its work
    // feeds the child from its hands (R7). So it keeps the food for the child: it rests and feeds the child before any food
    // goes to the store. 627871c took all 4 to the store at once and ate 3 (hunger 600k; the child got the last one some
    // 600 ticks later) or all 4 (800k). Six tiles out main did the same; a tile from the centre main has no walk home.
    private static void WornParentFeedsChild()
    {
        foreach (var (dx, hunger) in new[] { (1, 600_000L), (1, 800_000L), (6, 600_000L), (6, 800_000L) })
        {
            var (world, _, _) = Village(12, parents: true);
            RunTo(world, 3000);
            var (p, house) = Worker(world);
            Famine(world);
            long child = world.SpawnChildForTest(CentreX + 7, CentreY, p);
            world.MoveIntoHouseForTest(child, house.Id);
            world.SetHungerForTest(child, 250_000);
            world.MoveForTest(p, CentreX + dx, CentreY);
            world.SetHungerForTest(p, hunger);
            world.SetCarryForTest(p, ResourceKind.Food, 4);
            world.SetFoodSearchForTest(p, world.LastCompletedTick + 100);
            world.SetFatigueForTest(p, MindConfig.Default.RestStartFatigue + 50_000);
            long cursor = world.ReadEvents(0, 1).LatestSequence, fed = -1, deposited = -1, rested = -1;
            for (int t = 0; t < 1000 && fed < 0; t++)
            {
                world.Step();
                if (rested < 0 && world.ActionOf(p) == ActionKind.Rest) rested = world.LastCompletedTick;
                var page = world.ReadEvents(cursor, 256);
                cursor = page.NextCursor;
                foreach (var e in page.Records)
                {
                    if (e.Actor == p && e.Kind == EventKinds.ChildFed && fed < 0) fed = e.Tick;
                    if (e.Actor == p && e.Kind == EventKinds.Deposited && deposited < 0) deposited = e.Tick;
                }
            }
            Check(rested > 0 && fed > rested && deposited < 0,
                $"{dx} tiles out, hunger {hunger}: rested at {rested}, then fed the child at {fed}; nothing deposited before (at {deposited})");
        }
    }

    // The same parent arriving at its bed in the sleep window (its house; the child beside it). The food it keeps for the
    // child is food to fetch, so the bed-down replans: it rests off the fatigue awake and feeds the child before any food
    // goes to the store. 421f431 asked NothingToEat only whether the walk home would take the food, which a parent with
    // a hungry child in reach does not set out on, and put it to bed with the food in hand. Well worn out (650k) it woke
    // at its next think and rested, the child fed no later. Just worn out (600k), the sleep had taken the fatigue below
    // RestStartFatigue by then, and it slept on with the food: at hunger 350k, which the bed outweighs (430k), all night,
    // the child fed at tick 5302 instead of 4785.
    private static void WornParentStaysUp()
    {
        foreach (var (fatigue, hunger) in new[] { (650_000L, 600_000L), (600_000L, 350_000L) })
        {
            var (world, _, _) = Village(12, parents: true);
            RunTo(world, 4402);
            var (p, house) = Worker(world);
            Famine(world);
            long child = world.SpawnChildForTest(house.X + 1, house.Y, p);
            world.MoveIntoHouseForTest(child, house.Id);
            world.SetHungerForTest(child, 250_000);
            world.MoveForTest(p, house.X, house.Y);
            world.SetHungerForTest(p, hunger);
            world.SetCarryForTest(p, ResourceKind.Food, 4);
            world.SetFoodSearchForTest(p, world.LastCompletedTick + 100);
            world.SetMindForTest(p, ActionKind.Sleep, false); // arriving home to sleep
            world.SetFatigueForTest(p, fatigue);
            world.SleepOrReplanForTest(p);
            Check(!world.IsAsleepForTest(p), $"fatigue {fatigue}, hunger {hunger}: put to bed with {Of(world, p).CarryAmount} food in hand beside its hungry child");
            using var ms = new MemoryStream();
            world.Save(ms);
            var loaded = SimulationWorld.Load(new MemoryStream(ms.ToArray()));
            long cursor = world.ReadEvents(0, 1).LatestSequence, fed = -1, deposited = -1, rested = -1;
            int asleepWithFood = 0;
            for (int t = 1; t <= 1000 && fed < 0; t++)
            {
                world.Step();
                loaded.Step();
                if (t % 10 == 0) Check(world.StateHash() == loaded.StateHash(), $"fatigue {fatigue}, hunger {hunger}: live and loaded diverge {t} ticks on");
                if (rested < 0 && world.ActionOf(p) == ActionKind.Rest) rested = world.LastCompletedTick;
                if (world.IsAsleepForTest(p) && Of(world, p).CarryAmount > 0) asleepWithFood++;
                var page = world.ReadEvents(cursor, 256);
                cursor = page.NextCursor;
                foreach (var e in page.Records)
                {
                    if (e.Actor == p && e.Kind == EventKinds.ChildFed && fed < 0) fed = e.Tick;
                    if (e.Actor == p && e.Kind == EventKinds.Deposited && deposited < 0) deposited = e.Tick;
                }
            }
            Check(asleepWithFood == 0 && rested > 0 && fed > rested && deposited < 0,
                $"fatigue {fatigue}, hunger {hunger}: rested at {rested}, then fed the child at {fed}; nothing deposited before (at {deposited}), "
                + $"never asleep with the food in hand ({asleepWithFood} ticks)");
            Check(world.StateHash() == loaded.StateHash(), $"fatigue {fatigue}, hunger {hunger}: live and loaded diverge once the child is fed");
        }
    }

    // RD's walk home for water is for members away from the town centre: from the centre it would end where it starts, and
    // arriving clears the water-search cooldown. A thirsty member at the centre of a town with no water in reach therefore
    // searches again when its cooldown ends (every 100 ticks; wandering off the centre, it is walked back, which clears it a
    // few times more), not every few ticks.
    private static void ThirstyAtCentreWaits()
    {
        var (world, _, _) = Village(12);
        RunTo(world, 3000); // a mild day, outside the sleep window
        var (m, _) = Worker(world);
        world.MoveForTest(m, CentreX, CentreY);
        world.SetThirstForTest(m, 600_000);
        int searches = 0;
        long last = world.WaterSearchForTest(m);
        for (int t = 0; t < 300; t++)
        {
            world.Step();
            long until = world.WaterSearchForTest(m);
            if (until != last && until > world.LastCompletedTick) searches++;
            last = until;
        }
        Check(searches is > 0 and <= 20, $"{searches} failed water searches in 300 ticks (one every few ticks if the walk home ran from the centre)");
    }

    // Three badly hurt, hungry housemates 4 tiles from their house in the cold, the store empty, their failed food search
    // on cooldown until the next tick: all three set out for the house at once. Two long routes are searched a tick
    // (TradeConfig.RouteSearchesPerTick), so the third's is searched a tick later, when its cooldown has ended. The route
    // then asked the shelter rule again, which for the hungry needs that cooldown, and sent the third to the town centre
    // instead: past its house (tick 3010) to the empty store (3014), a failed search there, and back to rest indoors at
    // 3021, ten ticks after the others. A walk home that is already chosen goes indoors whether or not the cooldown has
    // ended: the third rests a tick after the others. A copy saved while the third route waits lives the same life.
    private static void LateRouteGoesIndoors()
    {
        var (world, _, house) = Village(-6);
        world.SubmitCommand(new SpawnEntityCommand(W, God, CommandModes.God, 14, 12, Human, Sex.Male));
        RunTo(world, 3000);
        world.SetStorageForTest(1, 0, 100, 0);
        long[] ids = world.LivePositionsForTest().Select(p => p.Id).OrderBy(i => i).ToArray();
        foreach (long id in ids)
        {
            if (world.HouseIdOf(id) != house.Id) world.MoveIntoHouseForTest(id, house.Id);
            world.MoveForTest(id, house.X, house.Y - 4);
            world.SetHealthForTest(id, 300_000);
            world.SetHungerForTest(id, 600_000);
            world.SetFoodSearchForTest(id, 3002);
        }
        world.Step();
        Check(ids.Length == 3 && ids.All(id => WalkingHome(world, id)) && world.PendingPathRequests == 1,
            $"three set out for the house and one route waits a tick ({ids.Count(id => WalkingHome(world, id))} of {ids.Length} walking, {world.PendingPathRequests} waiting)");
        using var ms = new MemoryStream();
        world.Save(ms);
        var copy = SimulationWorld.Load(new MemoryStream(ms.ToArray()));
        var atStore = new SortedDictionary<long, long>();
        var indoors = new SortedDictionary<long, long>();
        for (int t = 0; t < 25; t++)
        {
            world.Step();
            copy.Step();
            Check(copy.StateHash() == world.StateHash(), $"tick {world.LastCompletedTick}: the loaded copy diverges");
            foreach (long id in ids)
            {
                if (world.PositionOf(id) == (CentreX, CentreY)) atStore.TryAdd(id, world.LastCompletedTick);
                if (world.PositionOf(id) == (house.X, house.Y) && world.ActionOf(id) == ActionKind.Rest) indoors.TryAdd(id, world.LastCompletedTick);
            }
        }
        Check(atStore.Count == 0, $"nobody walks on to the empty store ({string.Join(", ", atStore.Select(a => $"#{a.Key} there at tick {a.Value}"))})");
        Check(indoors.Count == 3 && indoors.Values.Max() <= indoors.Values.Min() + 1,
            $"all three rest indoors, the last a tick after the first ({string.Join(", ", indoors.Select(a => $"#{a.Key} at tick {a.Value}"))})");
    }

    // The route is also searched again when the way is blocked. One badly hurt, hungry member 8 tiles east of its house in
    // the cold, the store empty, its cooldown ending on the way (tick 3006). A rock is put on its straight way home, 3 tiles
    // from the house: the walk is searched again from the tile before the rock. It goes round the rock to the house (resting
    // there at tick 3025), not on to the empty store two rows south of the house (there at 3023, and indoors at 3030).
    private static void BlockedRouteGoesIndoors()
    {
        var (world, _, house) = Village(-6);
        RunTo(world, 3000);
        long m = Worker(world).Id;
        if (world.HouseIdOf(m) != house.Id) world.MoveIntoHouseForTest(m, house.Id);
        world.SetStorageForTest(1, 0, 100, 0);
        world.MoveForTest(m, house.X + 8, house.Y);
        world.SetHealthForTest(m, 300_000);
        world.SetHungerForTest(m, 600_000);
        world.SetFoodSearchForTest(m, 3006);
        RunTo(world, 3005);
        Check(WalkingHome(world, m) && world.PositionOf(m) == (house.X + 6, house.Y), $"on its way to the house ({world.ActionOf(m)} at {world.PositionOf(m)})");
        world.SubmitCommand(new SetTerrainCommand(W, God, CommandModes.God, house.X + 3, house.Y, Terrain.Mountain));
        long store = -1, indoors = -1;
        for (int t = 0; t < 40 && indoors < 0; t++)
        {
            world.Step();
            if (store < 0 && world.PositionOf(m) == (CentreX, CentreY)) store = world.LastCompletedTick;
            if (world.PositionOf(m) == (house.X, house.Y) && world.ActionOf(m) == ActionKind.Rest) indoors = world.LastCompletedTick;
        }
        Check(world.ReadMap().At(house.X + 3, house.Y) == Terrain.Mountain && FromCentre((house.X, house.Y)) == 2, "the way home is blocked, the store 2 tiles from the house");
        Check(store < 0 && indoors > 0, $"round the rock to the house, not to the empty store (at the store at tick {store}, resting indoors at tick {indoors})");
    }

    // Resting on is for the hungry, in cold that can hurt. At home at -6 degrees, half-healed (600k), the store empty, its
    // food search failed a moment ago: hungry, it lies down again (the measure). With the weather off the cold hurts no one,
    // so there is nothing to shelter from; and a member fed since its search failed (as a child is by its parent) is not
    // kept in by hunger. Neither lies down, as on main.
    private static void RestOnNeedsColdAndHunger()
    {
        foreach (var (weatherOff, hunger) in new[] { (false, 600_000L), (true, 600_000L), (false, 0L) })
        {
            var (world, _, _) = Village(-6, weatherOff: weatherOff);
            RunTo(world, 3000);
            var (m, house) = Worker(world);
            world.SetStorageForTest(1, 0, 100, 0);
            world.MoveForTest(m, house.X, house.Y);
            world.SetHealthForTest(m, 600_000);
            world.SetHungerForTest(m, hunger);
            world.SetFoodSearchForTest(m, world.LastCompletedTick + 100);
            int rests = Started(StepCollect(world, m, 90), ActionKind.Rest); // while the cooldown runs, before the next exposure
            if (!weatherOff && hunger > 0) Check(rests > 0, "hungry, the weather on: it rests on at home in the cold (the measure)");
            else Check(rests == 0, $"{(weatherOff ? "the weather off" : "fed")}: it does not lie down ({rests} rests)");
        }
    }

    // The town centre reaches one tile (AtTownCentre): RD's walk home for needs is for members beyond it. A tile out, a
    // worker thirsty with no water in reach, hungry by the stocked store while its food-search cooldown runs, or hungry with
    // food in hand and the store empty (its work delivers the load) is not walked home: the walk would end where it stands.
    // From two tiles out it is, at once; hungry, it eats at the store on arrival (the load in its hands goes in first). The
    // same on main.
    private static void OneTileIsAtCentre()
    {
        foreach (string need in new[] { "thirsty", "hungry, the store stocked", "hungry, food in hand" })
            foreach (int dx in new[] { 1, 2 })
            {
                var (world, _, _) = Village(12);
                RunTo(world, 3000); // a mild day, outside the sleep window
                var (m, _) = Worker(world);
                world.SetStorageForTest(1, need == "hungry, the store stocked" ? 50 : 0, 100, 0);
                world.MoveForTest(m, CentreX + dx, CentreY);
                if (need == "thirsty") world.SetThirstForTest(m, 600_000);
                else
                {
                    world.SetHungerForTest(m, 600_000);
                    world.SetFoodSearchForTest(m, world.LastCompletedTick + 100);
                    if (need == "hungry, food in hand") world.SetCarryForTest(m, ResourceKind.Food, 4);
                }
                // Where each walk home starts from: a walk starts in the tick it is chosen, before its first step.
                long start = world.LastCompletedTick, first = -1;
                var from = new List<int>();
                bool walking = false;
                var events = StepCollect(world, m, 90, () =>
                {
                    bool now = WalkingHome(world, m);
                    if (now && !walking) from.Add(FromCentre(world.PositionOf(m)));
                    if (now && first < 0) first = world.LastCompletedTick;
                    walking = now;
                    return false;
                });
                string where = $"{need}, {dx} tile{(dx > 1 ? "s" : "")} out";
                if (dx == 1)
                    Check(from.All(d => d > 1), $"{where}: not walked home from within a tile of the centre (walks home started {string.Join(", ", from)} tiles out)");
                else
                    Check(from.Count > 0 && from[0] == 2 && first <= start + 3,
                        $"{where}: walked home at once (first walk home {(from.Count > 0 ? $"from {from[0]} tiles at tick {first}" : "never")}; expected from 2 tiles by tick {start + 3})");
                if (need == "hungry, food in hand")
                    Check(events.Any(e => e.Kind == EventKinds.Deposited && e.Amount == 4), $"{where}: the load goes into the store");
                if (need != "thirsty" && dx == 2)
                    Check(events.Any(e => e.Kind == EventKinds.EntityAte && e.Target == 1 && e.Tick <= start + 10), $"{where}: home, it eats from the store at once");
            }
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

    /// <summary>
    /// Day 2 in the sleep window, the store empty (and no wood, so the second man gets no house): that man, hungry, its
    /// food search just failed, asleep. Its bed is the town centre tile (HomeSpot); with an offset it is bedded down where
    /// it stands, as after a walk to bed that found no way. `walledIn` turns the four tiles around it to rock.
    /// </summary>
    private static (SimulationWorld World, long Id) HomelessAsleep(int dx = 0, int dy = 0, bool walledIn = false)
    {
        var (world, owner, house) = Village(12);
        world.SetStorageForTest(1, 200, 0, 0);
        RunTo(world, (dx, dy) == (0, 0) ? 4390 : 4401); // the sleep window opens at 4400
        long m = world.LivePositionsForTest().Select(p => p.Id).First(i => i != owner);
        Check(world.HouseIdOf(m) == 0, "the second man has no house");
        world.SetStorageForTest(1, 0, 0, 0);
        world.MoveForTest(m, CentreX + dx, CentreY + dy);
        world.SetHungerForTest(m, 600_000); // on the centre tile its own search fails, and it goes to bed there
        if ((dx, dy) != (0, 0))
        {
            world.SetFoodSearchForTest(m, world.LastCompletedTick + 100);
            world.SetMindForTest(m, ActionKind.Sleep, false);
            world.SleepOrReplanForTest(m);
        }
        if (walledIn)
        {
            var around = new[] { (0, -1), (-1, 0), (1, 0), (0, 1) }.Select(d => (X: CentreX + dx + d.Item1, Y: CentreY + dy + d.Item2)).ToArray();
            world.MoveForTest(owner, house.X, house.Y); // off the tiles that turn to rock
            foreach (var (x, y) in around) world.SubmitCommand(new SetTerrainCommand(W, God, CommandModes.God, x, y, Terrain.Mountain));
            world.Step();
            Check(around.All(t => world.ReadMap().At(t.X, t.Y) == Terrain.Mountain), "walled in");
        }
        Until(world, () => world.IsAsleepForTest(m) && world.FoodSearchForTest(m).NoFoodUntil - world.LastCompletedTick > 60, 60,
            "asleep with most of its food-search cooldown to run");
        Check(world.PositionOf(m) == (CentreX + dx, CentreY + dy), $"asleep where it was put ({world.PositionOf(m)})");
        return (world, m);
    }

    // K38 review: the walk home that gets a hungry sleeper up for a refilled store (HungrySleepsAtHome) starts only beyond
    // the town centre. A member with no house beds down on the centre tile itself: it lay beside the refilled store until
    // its food-search cooldown ended, up to 100 ticks, while a sleeper in a house ate within 30.
    private static void HomelessSleeperGetsUp()
    {
        var (world, m) = HomelessAsleep();
        long until = world.FoodSearchForTest(m).NoFoodUntil;
        world.SetStorageForTest(1, 50, 0, 0);
        Until(world, () => Of(world, m).Hunger < MindConfig.Default.EatStartNeed, 30,
            $"asleep on the centre tile with {until - world.LastCompletedTick} ticks of cooldown left: ate from the refilled store at once");
        Check(world.FoodSearchForTest(m).NoFoodUntil == until, "the cooldown is left alone");
        Until(world, () => world.IsAsleepForTest(m), 30, "fed, back to bed");
    }

    // The control: the store stays empty. Nothing starts before the cooldown ends; after that it gets up only to search,
    // once per cooldown (as in HungrySleepsAtHome), and lies down again: no walk home, not a step off the centre tile.
    private static void HomelessSleeperEmptyStore()
    {
        var (world, m) = HomelessAsleep();
        long until = world.FoodSearchForTest(m).NoFoodUntil;
        var events = StepCollect(world, m, (int)(until - world.LastCompletedTick) - 1);
        int started = events.Count(e => e.Kind == EventKinds.ActionStarted);
        Check(started == 0 && world.IsAsleepForTest(m), $"asleep until its cooldown ends ({started} actions started)");
        int asleep = 0, off = 0;
        events = StepCollect(world, m, 300, () =>
        {
            if (world.IsAsleepForTest(m)) asleep++;
            if (world.PositionOf(m) != (CentreX, CentreY)) off++;
            return false;
        });
        int searches = Started(events, ActionKind.Eat), failed = events.Count(e => e.Kind == EventKinds.PathFailed);
        Check(searches is >= 2 and <= 4 && failed == searches, $"searches once per cooldown, in vain ({searches} searches, {failed} failed, in 300 ticks)");
        Check(Started(events, ActionKind.Work) == 0 && off == 0, $"no walk: {Started(events, ActionKind.Work)} work starts, {off} ticks off the centre tile");
        Check(asleep >= 280, $"asleep the rest of the time ({asleep} of 300 ticks)");
    }

    // A tile from the centre is still inside the ring where the walk home does not start: bedded down there (as after a
    // walk to bed that found no way) it gets up for the refilled store too, one step. Two tiles out it is the walk home
    // that gets it up, as before, and arriving clears the cooldown. Walled in on a tile diagonal to the centre it cannot
    // walk to the store and sleeps on: let through, its search would fail, start a new cooldown and leave it awake
    // beside a store it cannot reach.
    private static void SleeperBesideCentre()
    {
        var (world, m) = HomelessAsleep(1, 0);
        long until = world.FoodSearchForTest(m).NoFoodUntil;
        world.SetStorageForTest(1, 50, 0, 0);
        var events = StepCollect(world, m, 30, () => Of(world, m).Hunger < MindConfig.Default.EatStartNeed);
        Check(Of(world, m).Hunger < MindConfig.Default.EatStartNeed, "a tile east of the centre: ate from the refilled store at once");
        Check(Started(events, ActionKind.Work) == 0 && world.FoodSearchForTest(m).NoFoodUntil == until,
            $"a tile east of the centre: no walk home, the cooldown is left alone ({Started(events, ActionKind.Work)} work starts)");

        var (farther, f) = HomelessAsleep(2, 0);
        farther.SetStorageForTest(1, 50, 0, 0);
        events = StepCollect(farther, f, 30, () => Of(farther, f).Hunger < MindConfig.Default.EatStartNeed);
        var first = events.Where(e => e.Kind == EventKinds.ActionStarted).Select(e => (ActionKind)e.Reason).FirstOrDefault();
        Check(Of(farther, f).Hunger < MindConfig.Default.EatStartNeed && first == ActionKind.Work && farther.FoodSearchForTest(f).NoFoodUntil == 0,
            $"two tiles east: the walk home gets it up and arriving clears the cooldown, as before (first {first}, cooldown until {farther.FoodSearchForTest(f).NoFoodUntil})");

        var (walled, w) = HomelessAsleep(-1, 1, walledIn: true);
        until = walled.FoodSearchForTest(w).NoFoodUntil;
        walled.SetStorageForTest(1, 50, 0, 0);
        events = StepCollect(walled, w, (int)(until - walled.LastCompletedTick) - 1);
        int started = events.Count(e => e.Kind == EventKinds.ActionStarted), failed = events.Count(e => e.Kind == EventKinds.PathFailed);
        Check(started == 0 && failed == 0 && walled.IsAsleepForTest(w) && walled.FoodSearchForTest(w).NoFoodUntil == until,
            $"walled in: sleeps on, no search ({started} actions started, {failed} searches failed, asleep {walled.IsAsleepForTest(w)})");
    }

    // The store gets a sleeper up for food, not for water. This town has no water in reach (ThirstyAtCentreWaits), so a
    // thirsty member's search fails and waits 100 ticks. Asleep beside the stocked store with that cooldown running (a
    // cooldown can start before bed and the thirst come in the night), it does not search for water again before the
    // cooldown ends, or is cleared by a walk home: let through the gate for water too, it would search at once.
    private static void StoreWakesForFoodOnly()
    {
        var (world, m) = HomelessAsleep();
        world.SetStorageForTest(1, 50, 0, 0);
        Until(world, () => Of(world, m).Hunger < MindConfig.Default.EatStartNeed, 30, "ate from the refilled store");
        world.SetThirstForTest(m, 600_000);
        Until(world, () => world.WaterSearchForTest(m) - world.LastCompletedTick > 60, 30, "thirsty: its water search failed and waits");
        world.MoveForTest(m, CentreX, CentreY);
        world.SetMindForTest(m, ActionKind.Sleep, true);
        Check(world.IsAsleepForTest(m) && world.ReadSettlements()[0].Food > 0, "asleep on the centre tile, thirsty, the store stocked");
        int early = 0, searches = 0;
        for (int t = 0; t < 150; t++)
        {
            long until = world.WaterSearchForTest(m);
            int started = Started(StepCollect(world, m, 1), ActionKind.Drink);
            searches += started;
            if (until > world.LastCompletedTick) early += started; // started while its cooldown still ran
        }
        Check(early == 0, $"no water search while its cooldown runs ({early} started early)");
        Check(searches > 0, $"it searches again once the cooldown is over ({searches} searches in 150 ticks)");
    }

    // The rule reads saved state only (asleep, where it lies, the store, the terrain): a save taken as the store is
    // refilled loads and stays equal while the sleeper gets up, eats and goes back to bed.
    private static void StoreWakeLiveEqualsLoaded()
    {
        var (world, m) = HomelessAsleep();
        world.SetStorageForTest(1, 50, 0, 0);
        using var ms = new MemoryStream();
        world.Save(ms);
        var loaded = SimulationWorld.Load(new MemoryStream(ms.ToArray()));
        Check(world.StateHash() == loaded.StateHash(), "hash after load");
        int ate = -1;
        for (int k = 1; k <= 60; k++)
        {
            world.Step();
            loaded.Step();
            Check(world.StateHash() == loaded.StateHash(), $"tick +{k}: live and loaded diverge");
            if (ate < 0 && Of(loaded, m).Hunger < MindConfig.Default.EatStartNeed) ate = k;
        }
        Check(ate is > 0 and <= 30 && world.IsAsleepForTest(m), $"both ate within 30 ticks of the refill and went back to bed (ate at +{ate})");
    }
}
