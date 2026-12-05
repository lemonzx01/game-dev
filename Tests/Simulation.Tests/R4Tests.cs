using FantasyWorld.Simulation;
using System.Collections.Immutable;
using static FantasyWorld.Simulation.SpeciesCatalog;

/// <summary>
/// R4 weather, cold and shelter (WeatherConfig.Enabled): seeded daily weather, exposure drains the unsheltered, houses and
/// forest shelter, heat dries, rain and drought change growth. Balance: docs/reports/R4-weather.md.
/// </summary>
internal static class R4Tests
{
    private const long God = 7;
    private static readonly WorldId W = new(1);

    public static (string, Action)[] Cases =>
    [
        ("R4 the weather follows from seed and day", SeededWeather),
        ("R4 a snowy night harms the unsheltered and not the one at home", SnowyNight),
        ("R4 a fed body takes less from the cold and burns more food", FedAndHungry),
        ("R4 forest shelters animals and each species has its own limit", ForestAndSpecies),
        ("R4 the cold kills with its own death cause", FreezeToDeath),
        ("R4 heat raises thirst", Heat),
        ("R4 rain speeds and drought slows plant and crop growth", Growth),
        ("R4 save and load under changing weather continue identically", SaveLoad),
    ];

    private static void Check(bool ok, string message)
    {
        if (!ok) throw new Exception(message);
    }

    private static WeatherConfig Dry => WeatherConfig.Realistic with
        { SpringWetPerMille = 0, SummerWetPerMille = 0, AutumnWetPerMille = 0, WinterWetPerMille = 0, SummerDroughtPerMille = 0 };

    private static ClimateConfig Flat(int temperature) => ClimateConfig.Default with
        { SpringTemperature = temperature, SummerTemperature = temperature, AutumnTemperature = temperature, WinterTemperature = temperature, DailySwing = 0 };

    // 40x24: grass, with a forest block x 30..36, y 4..10. No needs, no fatigue, no healing, unless overridden.
    private static SimulationWorld Make(ClimateConfig climate, WeatherConfig weather, VitalsConfig? vitals = null, CalendarConfig? calendar = null,
        BodyConfig? body = null, SettlementConfig? towns = null, ResourcePlacement[]? resources = null, bool walledTown = false)
    {
        var rows = Enumerable.Range(0, 24).Select(y => y is 0 or 23 ? new string('^', 40)
            : "^" + new string('.', 29) + new string(y is >= 4 and <= 10 ? 'T' : '.', 7) + "..^").ToList();
        if (walledTown) // a wall around x 8..16, y 8..16 keeps the town's people near home
            for (int y = 7; y <= 17; y++)
                rows[y] = new string(rows[y].Select((c, x) => x is >= 7 and <= 17 && (x is 7 or 17 || y is 7 or 17) ? '^' : c).ToArray());
        return new SimulationWorld(new SimulationOptions
        {
            WorldId = W, Seed = 17, MapWidth = 40, MapHeight = 24, Map = MapOverride.FromRows(rows, resources ?? []),
            Species = Default, Climate = climate, Weather = weather,
            Calendar = calendar ?? CalendarConfig.Default,
            Vitals = vitals ?? new VitalsConfig(0, 0, 0, 0, 0, 250_000, 100_000, 4),
            Mind = MindConfig.Default with { FatiguePerTick = 0 },
            Settlements = towns ?? SettlementConfig.Default,
            Body = body ?? BodyConfig.Default,
            Magic = MagicConfig.Default with { MinScholarshipLevel = 10 },
            Grants = ImmutableSortedDictionary<long, AuthorityGrant>.Empty.Add(God, AuthorityGrant.God),
        });
    }

    private static void Spawn(SimulationWorld w, int x, int y, int species) =>
        w.SubmitCommand(new SpawnEntityCommand(W, God, CommandModes.God, x, y, species, Sex.Male));

    private static void Run(SimulationWorld w, long ticks)
    {
        for (long t = 0; t < ticks; t++) w.Step();
    }

    private static long[] Ids(SimulationWorld w) => w.LivePositionsForTest().Select(p => p.Id).ToArray();
    private static EntityDetails Of(SimulationWorld w, long id) => w.ReadEntityDetails(W, new EntityId(id))!;

    private static List<WorldEvent> Events(SimulationWorld w)
    {
        var all = new List<WorldEvent>();
        long cursor = 0;
        EventPage page;
        do
        {
            page = w.ReadEvents(cursor, 256);
            all.AddRange(page.Records);
            cursor = page.NextCursor;
        } while (cursor < page.LatestSequence);
        return all;
    }

    private static void SeededWeather()
    {
        var cal = CalendarConfig.Default;
        var climate = ClimateConfig.Default;
        var cfg = WeatherConfig.Realistic with { SummerDroughtPerMille = 400 };
        Weather[] Days(ulong seed) => Enumerable.Range(0, 400).Select(d => cfg.OnDay(seed, d, cal, climate)).ToArray();
        var a = Days(5);
        Check(a.SequenceEqual(Days(5)), "same seed, same weather");
        Check(!a.SequenceEqual(Days(6)), "another seed, other weather");
        Check(WeatherConfig.Default.OnDay(5, 3, cal, climate) == Weather.Clear, "off means clear");
        for (int d = 0; d < a.Length; d++)
        {
            var season = WorldTime.From((long)d * cal.TicksPerDay, cal).Season;
            Check(a[d] != Weather.Snow || season == Season.Winter, $"snow only when the season is cold ({season})");
            Check(a[d] != Weather.Rain || season != Season.Winter, "no rain in a freezing season");
            Check(a[d] != Weather.Drought || season == Season.Summer, $"drought only in summer ({season})");
            // A drought block holds as a whole (blocks are counted from day 0).
            int first = d / cfg.DroughtSpellDays * cfg.DroughtSpellDays;
            if (season == Season.Summer && WorldTime.From((long)first * cal.TicksPerDay, cal).Season == Season.Summer)
                Check((a[d] == Weather.Drought) == (a[first] == Weather.Drought), $"drought lasts its spell (day {d})");
        }
        foreach (var kind in Enum.GetValues<Weather>()) Check(a.Contains(kind), $"{kind} happens");

        var world = Make(ClimateConfig.Default, WeatherConfig.Realistic);
        var seen = Enumerable.Range(0, 30).Select(d => WeatherConfig.Realistic.OnDay(17, d, cal, ClimateConfig.Default)).ToArray();
        int change = Enumerable.Range(1, 29).First(d => seen[d] != seen[d - 1] && seen[d] != Weather.Clear);
        Run(world, (long)change * cal.TicksPerDay);
        Check(world.ReadWeather() == seen[change] && world.ReadSnapshot().Time.Weather == seen[change], "the world reports the day's weather");
        Check(Events(world).Any(e => e.Kind == EventKinds.WeatherChanged && e.Reason == (int)seen[change] && e.Tick == (long)change * cal.TicksPerDay),
            "a change of weather is announced");
        int expected = ClimateConfig.Default.AirTemperature(world.LastCompletedTick, cal) + WeatherConfig.Realistic.TemperatureOffset(seen[change]);
        Check(expected != ClimateConfig.Default.AirTemperature(world.LastCompletedTick, cal)
            && world.ReadSnapshot().Time.Temperature == expected && world.ReadTemperature(0, 0) == expected + ClimateConfig.Default.MountainOffset,
            $"the weather shifts the temperature ({world.ReadSnapshot().Time.Temperature} vs {expected})");
    }

    // Day 1 is mild spring (the house gets built); day 2 is a snowing summer (one-day seasons).
    private static void SnowyNight()
    {
        var climate = Flat(12) with { SummerTemperature = -6 };
        var weather = Dry with { SummerWetPerMille = 1000 };
        var world = Make(climate, weather, calendar: new CalendarConfig(2400, 1), body: BodyConfig.Realistic with { GuardsKeepWatch = false },
            towns: SettlementConfig.Default with { FarmPlots = 0, FoodTarget = 0, WoodTarget = 0, HouseCost = 20 }, walledTown: true);
        world.SubmitCommand(new FoundSettlementCommand(W, God, CommandModes.God, 12, 12, Faction.Human, "Homestead"));
        Spawn(world, 12, 12, Human);
        Spawn(world, 13, 12, Human);
        Spawn(world, 36, 20, Human); // far outside the town: no house
        Run(world, 1);
        world.SetStorageForTest(1, 200, 100, 0);
        Run(world, 2398);
        var ids = Ids(world);
        Check(ids.Any(i => world.HouseIdOf(i) > 0), $"somebody has a house ({string.Join("; ", world.ReadHouses(1))}; {world.ReadSettlements()[0]}; {ids.Length} live)");
        long owner = ids.First(i => world.HouseIdOf(i) > 0), loner = ids.First(i => Of(world, i).SettlementId == 0);
        var house = world.ReadHouses(1).Single(h => h.Id == world.HouseIdOf(owner));
        Check(house.Built && world.PositionOf(owner) == (house.X, house.Y) && world.IsAsleepForTest(owner), $"the owner sleeps in a built house ({house}; at {world.PositionOf(owner)}, {world.ActionOf(owner)}, asleep {world.IsAsleepForTest(owner)})");
        Check(Of(world, owner).Health == VitalsConfig.MaxHealth && Of(world, loner).Health == VitalsConfig.MaxHealth, "no harm on the mild day");
        Run(world, 400);
        Check(world.ReadWeather() == Weather.Snow, "it snows");
        Check(world.PositionOf(owner) == (house.X, house.Y), "still at home");
        Check(Of(world, owner).Health == VitalsConfig.MaxHealth, $"sheltered: no harm ({Of(world, owner).Health})");
        Check(Of(world, loner).Health < VitalsConfig.MaxHealth, $"unsheltered: harmed ({Of(world, loner).Health})");
    }

    private static void FedAndHungry()
    {
        var weather = Dry with { ColdDamagePerDegree = 1_000, ColdHunger = 3_000, FedHunger = 500_000, FedDamagePercent = 25 };
        var world = Make(Flat(-10), weather); // people stand 0 °C: ten degrees below
        Spawn(world, 5, 5, Human);
        Spawn(world, 20, 18, Human);
        Run(world, 1);
        var ids = Ids(world);
        world.SetHungerForTest(ids[1], 600_000);
        Run(world, 99);
        Check(world.LastCompletedTick == 100, "one pass");
        var fed = Of(world, ids[0]);
        var hungry = Of(world, ids[1]);
        Check(fed.Health == VitalsConfig.MaxHealth - 2_500, $"fed: a quarter of ten degrees ({fed.Health})");
        Check(hungry.Health == VitalsConfig.MaxHealth - 10_000, $"hungry: all of it ({hungry.Health})");
        Check(fed.Hunger == 3_000 && hungry.Hunger == 603_000, $"cold burns food ({fed.Hunger}, {hungry.Hunger})");

        var off = Make(Flat(-10), WeatherConfig.Default);
        Spawn(off, 5, 5, Human);
        Run(off, 300);
        Check(Of(off, Ids(off)[0]).Health == VitalsConfig.MaxHealth, "weather off: no exposure");
    }

    private static void ForestAndSpecies()
    {
        var world = Make(Flat(-20), Dry with { ExposureIntervalTicks = 2 }); // a pass before anyone has walked anywhere
        Spawn(world, 32, 6, Deer);  // in the forest
        Spawn(world, 5, 5, Deer);   // on grass
        Spawn(world, 5, 18, Dragon);
        Spawn(world, 32, 8, Human); // trees are not a roof for people
        Run(world, 2);
        var ids = Ids(world);
        long Health(int i) => Of(world, ids[i]).Health;
        var trees = world.ReadMap();
        var at = world.PositionOf(ids[0]);
        Check(trees.Cells[at.Y * 40 + at.X] == Terrain.Forest, $"the first deer is still among the trees ({at})");
        Check(Health(0) == VitalsConfig.MaxHealth, $"forest shelters an animal ({Health(0)})");
        Check(Health(1) < VitalsConfig.MaxHealth, "a deer in the open is cold");
        Check(Health(2) == VitalsConfig.MaxHealth, "a dragon does not feel -20");
        Check(Health(3) < Health(1), $"people stand less cold than deer, and forest does not shelter them ({Health(3)} vs {Health(1)})");
    }

    private static void FreezeToDeath()
    {
        var world = Make(Flat(-30), Dry with { ColdDamagePerDegree = 40_000 });
        Spawn(world, 5, 5, Human);
        Run(world, 1);
        long id = Ids(world)[0];
        Run(world, 400);
        Check(Ids(world).Length == 0, "frozen");
        var death = Events(world).Single(e => e.Kind == EventKinds.EntityDied);
        Check(death.Target == id && death.Reason == (int)DeathCause.Exposure, $"cause is exposure ({(DeathCause)death.Reason})");
        using var stream = new MemoryStream();
        world.Save(stream);
        stream.Position = 0;
        var loaded = SimulationWorld.Load(stream);
        Check(loaded.StateHash() == world.StateHash() && Of(loaded, id).DeathCause == DeathCause.Exposure, "the death record survives save and load");
    }

    private static void Heat()
    {
        var hot = Make(Flat(35), Dry with { HeatThirst = 4_000 });
        var warm = Make(Flat(20), Dry with { HeatThirst = 4_000 });
        foreach (var w in new[] { hot, warm }) { Spawn(w, 5, 5, Human); Run(w, 300); }
        Check(Of(hot, Ids(hot)[0]).Thirst == 12_000, $"three passes of heat ({Of(hot, Ids(hot)[0]).Thirst})");
        Check(Of(warm, Ids(warm)[0]).Thirst == 0, "no heat, no extra thirst");
    }

    private static void Growth()
    {
        // Ticks until one unit of food grows back, from a harvest at the start of day 2 (summer, one-day seasons).
        long Regrow(WeatherConfig weather)
        {
            var food = new ResourcePlacement(5, 5, ResourceKind.Food, ResourceConfig.Default.Food.Capacity);
            var world = Make(Flat(15) with { SummerGrowthPercent = 100 }, weather, calendar: new CalendarConfig(2400, 1), resources: [food]);
            Run(world, 2400);
            world.SubmitCommand(new TakeResourceCommand(W, God, CommandModes.God, 5, 5, ResourceKind.Food, 5));
            Run(world, 1);
            int left = world.ReadResource(5, 5, ResourceKind.Food)!.Value.Amount;
            long from = world.LastCompletedTick;
            while (world.ReadResource(5, 5, ResourceKind.Food)!.Value.Amount == left) world.Step();
            return world.LastCompletedTick - from;
        }
        long interval = ResourceConfig.Default.Food.RegrowIntervalTicks;
        long clear = Regrow(Dry), rain = Regrow(Dry with { SummerWetPerMille = 1000 }), drought = Regrow(Dry with { SummerDroughtPerMille = 1000 });
        Check(clear == interval && rain == interval * 100 / 130 && drought == interval * 100 / 40, $"food: {clear} clear, {rain} rain, {drought} drought");

        int Crops(WeatherConfig weather)
        {
            var world = Make(Flat(15), weather, towns: SettlementConfig.Default with { FoodTarget = 0, WoodTarget = 0 });
            world.SubmitCommand(new FoundSettlementCommand(W, God, CommandModes.God, 12, 12, Faction.Human, "Farm"));
            Run(world, 500); // short of the crop ceiling
            return world.ReadFarmPlots(1).Sum(p => p.Crop);
        }
        int dryCrop = Crops(Dry), wetCrop = Crops(Dry with { SpringWetPerMille = 1000 });
        Check(dryCrop > 0 && wetCrop > dryCrop, $"crops grow faster in rain ({wetCrop} vs {dryCrop})");
    }

    private static void SaveLoad()
    {
        var weather = WeatherConfig.Realistic with { SpringWetPerMille = 500, ExposureIntervalTicks = 70 };
        var world = Make(Flat(-4) with { SummerTemperature = 33 }, weather, calendar: new CalendarConfig(600, 1),
            vitals: VitalsConfig.Default, body: BodyConfig.Realistic);
        for (int i = 0; i < 8; i++) Spawn(world, 3 + i * 4, 5 + i, i % 2 == 0 ? Human : Deer);
        SimulationWorld? loaded = null;
        for (int t = 1; t <= 1500; t++)
        {
            world.Step();
            loaded?.Step();
            if (t % 97 != 0) continue;
            if (loaded is not null) Check(loaded.StateHash() == world.StateHash(), $"identical after loading (tick {t})");
            using var stream = new MemoryStream();
            world.Save(stream);
            stream.Position = 0;
            loaded = SimulationWorld.Load(stream);
            Check(loaded.StateHash() == world.StateHash(), $"loads as saved (tick {t})");
        }
    }
}
