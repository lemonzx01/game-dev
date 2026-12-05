namespace FantasyWorld.Simulation;

/// <summary>The day's weather (R4). Values are stable.</summary>
public enum Weather { Clear = 0, Rain = 1, Snow = 2, Drought = 3 }

/// <summary>
/// R4 weather, cold and heat. Off by default (no temperature offset, no growth change, no exposure); the game turns it on.
/// Weather is a pure function of (world seed, day), so nothing about it is saved. Chances are per mille of days; drought is
/// drawn once per DroughtSpellDays block of summer. Every ExposureIntervalTicks, a creature colder than its species'
/// ColdLimit and not sheltered loses ColdDamagePerDegree per degree below (at most MaxColdDegrees; scaled by
/// FedDamagePercent while its hunger is under FedHunger) and burns ColdHunger more food; above HeatLimit it gets thirstier.
/// Values are provisional balance numbers.
/// </summary>
public sealed record WeatherConfig(
    bool Enabled = false,
    int SpringWetPerMille = 350, int SummerWetPerMille = 200, int AutumnWetPerMille = 400, int WinterWetPerMille = 300,
    int SummerDroughtPerMille = 150, int DroughtSpellDays = 3, int SnowBelow = 2,
    int RainOffset = -2, int SnowfallOffset = -4, int DroughtOffset = 4,
    int RainGrowthPercent = 130, int DroughtGrowthPercent = 40,
    int ExposureIntervalTicks = 100, long ColdDamagePerDegree = 8_000, int MaxColdDegrees = 15,
    long FedHunger = 500_000, int FedDamagePercent = 50, long ColdHunger = 5_000,
    int HeatLimit = 28, long HeatThirst = 8_000)
{
    public static WeatherConfig Default { get; } = new();

    /// <summary>The setting used by the game.</summary>
    public static WeatherConfig Realistic { get; } = new(Enabled: true);

    internal void Validate()
    {
        foreach (int v in new[] { SpringWetPerMille, SummerWetPerMille, AutumnWetPerMille, WinterWetPerMille, SummerDroughtPerMille })
        {
            ArgumentOutOfRangeException.ThrowIfNegative(v);
            ArgumentOutOfRangeException.ThrowIfGreaterThan(v, 1000);
        }
        foreach (int t in new[] { SnowBelow, RainOffset, SnowfallOffset, DroughtOffset, HeatLimit })
            if (t is < -100 or > 100) throw new ArgumentOutOfRangeException(nameof(WeatherConfig), "Temperatures must be within ±100 °C.");
        foreach (int g in new[] { RainGrowthPercent, DroughtGrowthPercent, FedDamagePercent })
        {
            ArgumentOutOfRangeException.ThrowIfNegative(g);
            ArgumentOutOfRangeException.ThrowIfGreaterThan(g, 1000);
        }
        ArgumentOutOfRangeException.ThrowIfLessThan(DroughtSpellDays, 1);
        ArgumentOutOfRangeException.ThrowIfLessThan(ExposureIntervalTicks, 1);
        ArgumentOutOfRangeException.ThrowIfNegative(MaxColdDegrees);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(MaxColdDegrees, 200);
        foreach (long v in new[] { ColdDamagePerDegree, FedHunger, ColdHunger, HeatThirst })
        {
            ArgumentOutOfRangeException.ThrowIfNegative(v);
            ArgumentOutOfRangeException.ThrowIfGreaterThan(v, VitalsConfig.MaxHealth);
        }
    }

    /// <summary>The weather of a zero-based day. Same seed and day: same weather.</summary>
    public Weather OnDay(ulong seed, long day, CalendarConfig calendar, ClimateConfig climate)
    {
        if (!Enabled) return Weather.Clear;
        var season = (Season)(day / calendar.DaysPerSeason % CalendarConfig.SeasonsPerYear);
        if (season == Season.Summer && Roll(seed, day / DroughtSpellDays, 1) < SummerDroughtPerMille) return Weather.Drought;
        int wet = season switch
        {
            Season.Spring => SpringWetPerMille,
            Season.Summer => SummerWetPerMille,
            Season.Autumn => AutumnWetPerMille,
            _ => WinterWetPerMille,
        };
        if (Roll(seed, day, 2) >= wet) return Weather.Clear;
        return climate.SeasonTemperature(season) < SnowBelow ? Weather.Snow : Weather.Rain;
    }

    // SplitMix64 finaliser over (seed, index, salt): a stateless draw in 0..999, independent of every world RNG stream.
    private static int Roll(ulong seed, long index, ulong salt)
    {
        unchecked
        {
            ulong x = seed + 0x9E3779B97F4A7C15UL * ((ulong)index * 4 + salt);
            x = (x ^ (x >> 30)) * 0xBF58476D1CE4E5B9UL;
            x = (x ^ (x >> 27)) * 0x94D049BB133111EBUL;
            x ^= x >> 31;
            return (int)(x % 1000);
        }
    }

    public int TemperatureOffset(Weather w) => w switch
    {
        Weather.Rain => RainOffset,
        Weather.Snow => SnowfallOffset,
        Weather.Drought => DroughtOffset,
        _ => 0,
    };

    public int GrowthPercent(Weather w) => w switch
    {
        Weather.Rain => RainGrowthPercent,
        Weather.Drought => DroughtGrowthPercent,
        _ => 100,
    };

    internal void WriteCanonical(BinaryWriter w)
    {
        w.Write(Enabled);
        foreach (int v in new[] { SpringWetPerMille, SummerWetPerMille, AutumnWetPerMille, WinterWetPerMille, SummerDroughtPerMille,
                     DroughtSpellDays, SnowBelow, RainOffset, SnowfallOffset, DroughtOffset, RainGrowthPercent, DroughtGrowthPercent,
                     ExposureIntervalTicks, MaxColdDegrees, FedDamagePercent, HeatLimit })
            w.Write(v);
        foreach (long v in new[] { ColdDamagePerDegree, FedHunger, ColdHunger, HeatThirst })
            w.Write(v);
    }
}
