namespace FantasyWorld.Simulation;

/// <summary>
/// R4 weather and exposure. The day's weather shifts the temperature and the growth of plants and crops. Cold and heat act
/// in one pass every ExposureIntervalTicks, as discrete changes to the vitals anchor (never as anchor rates, which are
/// re-derived on load). Shelter: a built house for the townsfolk living there, or any built house for people
/// asleep in it (K24); forest for animals.
/// </summary>
public sealed partial class SimulationWorld
{
    private WeatherConfig WeatherCfg => options.Weather;

    private Weather WeatherAt(long at) =>
        WeatherCfg.OnDay(options.Seed, at / options.Calendar.TicksPerDay, options.Calendar, options.Climate);

    private int AirAt(long at) => options.Climate.AirTemperature(at, options.Calendar) + WeatherCfg.TemperatureOffset(WeatherAt(at));

    // Growth threshold: a snow cover insulates, so falling snow chills creatures but not the roots under it.
    private int GroundTemperatureAt(int cell, long at) =>
        TemperatureAt(cell, at) - (WeatherAt(at) == Weather.Snow ? WeatherCfg.SnowfallOffset : 0);

    private int WeatherGrowth(int percent, long now) => percent * WeatherCfg.GrowthPercent(WeatherAt(now)) / 100;

    /// <summary>Weather at the last completed tick (Clear while weather is off).</summary>
    public Weather ReadWeather()
    {
        CheckAccess();
        return WeatherAt(tick);
    }

    /// <summary>
    /// Animals shelter in forest; people on their own built house, or asleep in any built house (K24: a family that moves
    /// away at midnight sleeps on where it lies, and one re-housed during the night keeps the roof over it until it wakes).
    /// </summary>
    private bool IsSheltered(EntityState e)
    {
        if (!IsSapient(SpeciesOf(e))) return terrain[Cell(e.X, e.Y)] == Terrain.Forest;
        int cell = Cell(e.X, e.Y);
        if (HouseOf(e) is { } h && IsBuilt(h) && h.Cell == cell) return true;
        return IsAsleep(e) && HouseOnCell(cell) is { } any && IsBuilt(any);
    }

    internal bool IsShelteredForTest(long id) => IsSheltered(entities[FindLive(id)]);

    private void TickWeather(long now)
    {
        if (!WeatherCfg.Enabled) return;
        if (now % options.Calendar.TicksPerDay == 0)
        {
            var today = WeatherAt(now);
            if (today != WeatherAt(now - 1))
                Emit(new WorldEvent(0, now, EventKinds.WeatherChanged, Reason: (int)today, Amount: AirAt(now)));
        }
        if (now % WeatherCfg.ExposureIntervalTicks != 0) return;
        int air = AirAt(now);
        // Deaths mark the entity Dead in place (removed at the start of the next tick), so indexing stays valid.
        for (int i = 0; i < entities.Count; i++)
            if (entities[i].LifeState == LifeStates.Alive)
                Expose(entities[i], air + options.Climate.TerrainOffset(terrain[Cell(entities[i].X, entities[i].Y)]), now);
    }

    private void Expose(EntityState e, int temperature, long now)
    {
        if (SpeciesOf(e) is not { } species) return;
        int below = Math.Min(WeatherCfg.MaxColdDegrees, species.ColdLimit - temperature);
        bool cold = below > 0 && !IsSheltered(e);
        bool hot = temperature > WeatherCfg.HeatLimit && WeatherCfg.HeatThirst > 0;
        if (!cold && !hot) return;

        var v = e.Vitals.At(now, options.Vitals);
        long hunger = v.Hunger, thirst = v.Thirst, health = v.Health;
        if (cold)
        {
            long damage = WeatherCfg.ColdDamagePerDegree * below;
            if (v.Hunger < WeatherCfg.FedHunger) damage = damage * WeatherCfg.FedDamagePercent / 100;
            health = Math.Max(0, health - damage);
            hunger = Math.Min(VitalsConfig.MaxNeed, hunger + WeatherCfg.ColdHunger);
        }
        if (hot) thirst = Math.Min(VitalsConfig.MaxNeed, thirst + WeatherCfg.HeatThirst);
        if (health == 0)
        {
            Die(e, now, DeathCause.Exposure, 0);
            return;
        }
        e.Vitals = new VitalsAnchor(now, hunger, thirst, health);
        ScheduleDeath(e);
        if (health != v.Health) perceptionVersion++; // as every other health change
    }

    internal void SetHungerForTest(long id, long hunger)
    {
        var e = entities[FindLive(id)];
        var v = e.Vitals.At(tick, options.Vitals);
        e.Vitals = new VitalsAnchor(tick, hunger, v.Thirst, v.Health);
        ScheduleDeath(e);
    }
}
