namespace FantasyWorld.Simulation;

/// <summary>
/// PP option A (owner decision 2026-12-09). With Body on and <see cref="BodyConfig.ArrivalSpecies"/> set (the realism preset sets
/// the wolf), a breeding pair of that species arrives from beyond the map edge at the first tick of each year, the start of
/// spring and of the breeding season, when no wild adult pair of it is left on the map. A closed map with its towns cut out
/// holds only a handful of wolves, and they died out by chance on every long run; immigration at the edge is the one agreed
/// exception to "no animals from nothing".
/// - Wild adult pair: a live female and a live male at life stage Adult (not juvenile, not elder), neither tamed nor living in
///   a settlement. This is what WorldReport measures (wildAdultFemales and wildAdultMales).
/// - Where: an edge tile of grass or forest (as the opening places animals) on the largest 4-connected passable area, so not
///   on a patch cut off by water or mountains; more than town radius + perception from every town centre, abandoned towns
///   included; and more than perception from every live animal of the species, so the local density cap does not stop the
///   pair breeding. The tile is picked by a stateless SplitMix64 hash of (seed, year): nothing is saved and no RNG stream
///   moves for the choice.
/// - Who: a female and then a male on that tile, made the way God spawns are (fresh adults at maturity, full vitals, wild, no
///   parents); each draws its lifespan and traits from the usual streams. Each emits EntityArrived (critical, and kept as a
///   durable milestone like births).
/// - Nothing arrives when no tile qualifies or the entity cap has no room for two.
/// </summary>
public sealed partial class SimulationWorld
{
    private long YearTicks => (long)options.Calendar.TicksPerDay * options.Calendar.DaysPerSeason * CalendarConfig.SeasonsPerYear;

    private void TickArrivals(long now)
    {
        int species = BodyCfg.ArrivalSpecies;
        if (HasWildAdultPair(species, now) || entities.Count + 2 > options.Ecology.MaxEntities) return;
        int cell = ArrivalCell(species, now / YearTicks);
        if (cell < 0) return;
        int x = cell % options.MapWidth, y = cell / options.MapWidth;
        foreach (var sex in new[] { Sex.Female, Sex.Male })
        {
            long id = SpawnEntity(x, y, species, now, sex);
            var arrived = new WorldEvent(0, now, EventKinds.EntityArrived, 0, 0, id, x, y, 0, species);
            long sequence = Emit(arrived, critical: true);
            milestones.Add(arrived with { EventSequence = sequence });
        }
    }

    private bool HasWildAdultPair(int species, long now)
    {
        bool female = false, male = false;
        foreach (var e in entities)
        {
            if (e.LifeState != LifeStates.Alive || e.Species != species || e.TamedTo != 0 || e.SettlementId != 0
                || StageOf(e, now) != LifeStage.Adult)
                continue;
            if (e.Sex == Sex.Female) female = true;
            else if (e.Sex == Sex.Male) male = true;
            if (female && male) return true;
        }
        return false;
    }

    /// <summary>The arrival tile's cell index, or -1 when no edge tile qualifies.</summary>
    private int ArrivalCell(int species, long year)
    {
        int w = options.MapWidth, h = options.MapHeight;
        var land = MainLand();
        if (land is null) return -1;
        int townMargin = TownCfg.Radius + MindCfg.PerceptionRadius, apart = MindCfg.PerceptionRadius;
        var kin = new List<(int X, int Y)>();
        foreach (var e in entities)
            if (e.LifeState == LifeStates.Alive && e.Species == species) kin.Add((e.X, e.Y));
        var candidates = new List<int>();
        for (int cell = 0; cell < terrain.Length; cell++) // ascending cell order
        {
            int x = cell % w, y = cell / w;
            if ((x != 0 && y != 0 && x != w - 1 && y != h - 1) || terrain[cell] is not (Terrain.Grass or Terrain.Forest) || !land[cell])
                continue;
            if (settlements.Exists(s => Math.Max(Math.Abs(x - s.X), Math.Abs(y - s.Y)) <= townMargin)
                || kin.Exists(k => Math.Max(Math.Abs(x - k.X), Math.Abs(y - k.Y)) <= apart))
                continue;
            candidates.Add(cell);
        }
        return candidates.Count == 0 ? -1 : candidates[(int)(ArrivalHash(year) % (ulong)candidates.Count)];
    }

    /// <summary>
    /// Cells of the largest 4-connected area of passable terrain (on a tie, the area found first in ascending cell order), or
    /// null when the map has no passable tile. Movement uses the same four neighbours.
    /// </summary>
    private bool[]? MainLand()
    {
        int w = options.MapWidth, n = terrain.Length;
        var label = new int[n];
        var queue = new Queue<int>();
        int areas = 0, best = 0, bestSize = 0;
        for (int start = 0; start < n; start++)
        {
            if (label[start] != 0 || !TerrainRules.IsPassable(terrain[start])) continue;
            label[start] = ++areas;
            queue.Enqueue(start);
            int size = 0;
            while (queue.Count > 0)
            {
                int c = queue.Dequeue();
                size++;
                int x = c % w, y = c / w;
                foreach (var (dx, dy) in Neighbours)
                {
                    if (!InBounds(x + dx, y + dy)) continue;
                    int next = Cell(x + dx, y + dy);
                    if (label[next] != 0 || !TerrainRules.IsPassable(terrain[next])) continue;
                    label[next] = areas;
                    queue.Enqueue(next);
                }
            }
            if (size > bestSize)
            {
                bestSize = size;
                best = areas;
            }
        }
        if (best == 0) return null;
        var land = new bool[n];
        for (int c = 0; c < n; c++) land[c] = label[c] == best;
        return land;
    }

    // SplitMix64 finaliser over (seed, year), like FeverRoll: a stateless draw, so nothing is saved and no RNG stream moves.
    private ulong ArrivalHash(long year)
    {
        unchecked
        {
            ulong x = options.Seed + 0x9E3779B97F4A7C15UL * (ulong)year + 0x4152_5256_0000UL;
            x = (x ^ (x >> 30)) * 0xBF58476D1CE4E5B9UL;
            x = (x ^ (x >> 27)) * 0x94D049BB133111EBUL;
            return x ^ (x >> 31);
        }
    }
}
