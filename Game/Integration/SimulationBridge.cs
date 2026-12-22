using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using FantasyWorld.Simulation;
using Godot;

namespace Game.Integration;

// Owns the only access point to ISimulation on Godot's main thread (the
// owner thread per ARCHITECTURE.md §3/§8). Advances on a fixed simulation
// tick independent of render frame rate, exposes at most one WorldSnapshot
// per rendered frame, and drains WorldEvent via an exclusive cursor instead
// of reading events off the snapshot (N3; ARCHITECTURE.md §3 "Events and
// recovery"). Camera/UI code must read from here, never the reverse.
// Pause, speed, single-step, selection and following are host concerns:
// none of them enters the command stream (A007 §3).
public partial class SimulationBridge : Node
{
    [Export] public int TicksPerSecond = 10;
    [Export] public int MaxTicksPerFrame = 10;
    [Export] public int EventPageLimit = 256;
    [Export] public int MaxEventPagesPerFrame = 8;
    [Export] public ulong Seed = 1;
    // Opening population placed through ordinary God commands (0 = one test entity, as in T007).
    [Export] public int StarterAnimals = 0;
    // Settlers per starter town (human west, demon east); used only when StarterAnimals > 0.
    [Export] public int StarterSettlers = 10;
    // UX1: ticks the opening scene lives through before the first frame (with StarterAnimals > 0), so the player arrives in
    // the morning with everyone already about their day. They are ordinary ticks: the same world as watching from midnight.
    [Export] public int WarmUpTicks = 0;

    private static readonly WorldId World = new(1);
    private const long ScenarioAuthor = 1;

    private SimulationWorld simulation = null!;
    public HostClock Clock { get; private set; } = null!;
    public MapView Map { get; private set; } = null!;
    public WorldSnapshot PreviousSnapshot { get; private set; } = null!;
    internal string StateHash() => simulation.StateHash();
    private long eventCursor;

    public WorldSnapshot Snapshot { get; private set; } = null!;
    public ImmutableArray<WorldEvent> EventsThisFrame { get; private set; } = ImmutableArray<WorldEvent>.Empty;
    public long EventCursor => eventCursor;
    public int TicksRanThisFrame { get; private set; }
    public double BacklogSeconds => (double)Clock.Backlog / TicksPerSecond;
    public (long From, long Through)? LastGap { get; private set; }
    public ImmutableSortedDictionary<int, SpeciesDef> Species => SpeciesCatalog.Default;
    /// <summary>Bumped whenever the terrain view changes (God terrain edits, load) so the renderer rebuilds its texture.</summary>
    public int MapRevision { get; private set; }
    /// <summary>Bumped when the whole world is replaced by a load; observers drop selections and caches.</summary>
    public int WorldGeneration { get; private set; }
    /// <summary>Outcomes of commands the player issued this frame (sequence → event), for the feed.</summary>
    public ImmutableArray<(GameCommand Command, WorldEvent Outcome)> PlayerOutcomesThisFrame { get; private set; } = [];
    private readonly System.Collections.Generic.Dictionary<long, GameCommand> playerCommands = new(); // lookup by sequence only

    public override void _Ready()
    {
        Clock = new HostClock(TicksPerSecond, MaxTicksPerFrame, System.Math.Max(64, MaxTicksPerFrame));
        // Realism preset (R1 bodies/sleep, RB ecology: breeding seasons, winter forage, lasting carcasses); WorldReport uses the same.
        simulation = new SimulationWorld(Realism.Apply(new SimulationOptions
        {
            WorldId = World, Seed = Seed, Species = SpeciesCatalog.Default,
            Grants = ImmutableSortedDictionary<long, AuthorityGrant>.Empty.Add(ScenarioAuthor, AuthorityGrant.God | AuthorityGrant.Possess)
        }));
        Map = simulation.ReadMap();
        if (StarterAnimals <= 0) SpawnOneNearCenter();
        else
        {
            if (StarterSettlers > 0) FoundStarterTowns(StarterSettlers);
            SpawnStarterPopulation(StarterAnimals);
            for (int i = 0; i < WarmUpTicks; i++) simulation.Step();
            if (WarmUpTicks > 0) eventCursor = simulation.ReadEvents(0, 1).LatestSequence; // the night's events are over: no effects or feed lines for them
        }
        PreviousSnapshot = Snapshot = simulation.ReadSnapshot();
    }

    // T007 opening scenario: one deer near the centre.
    private void SpawnOneNearCenter()
    {
        int center = Map.Height / 2 * Map.Width + Map.Width / 2;
        for (int offset = 0; offset < Map.Cells.Length; offset++)
        {
            int cell = (center + offset) % Map.Cells.Length;
            if (Map.Cells[cell] is Terrain.Water or Terrain.Mountain) continue;
            simulation.SubmitCommand(new SpawnEntityCommand(World, ScenarioAuthor, CommandModes.God, cell % Map.Width, cell / Map.Width, 1));
            break;
        }
    }

    // Mixed herd spread over land in a fixed pattern (deterministic for a given seed); arrives on tick 1.
    // T015 opening: a human town in the west and a demon town in the east, each with ten settlers, founded through
    // ordinary God commands in the same tick (founding runs first, so the settlers join on arrival).
    private readonly System.Collections.Generic.List<(int X, int Y)> townSites = [];
    private int sheepPlaced;

    private void FoundStarterTowns(int settlersEach)
    {
        var sites = new[] { (Faction.Human, "Ashford", Map.Width / 4), (Faction.Demon, "Cinderhold", Map.Width * 3 / 4) };
        foreach (var (faction, name, column) in sites)
        {
            if (FindTownSite(column) is not { } site) continue;
            townSites.Add(site);
            simulation.SubmitCommand(new FoundSettlementCommand(World, ScenarioAuthor, CommandModes.God, site.X, site.Y, faction, name));
            int species = faction == Faction.Human ? SpeciesCatalog.Human : SpeciesCatalog.Demon;
            for (int k = 0; k < settlersEach; k++)
            {
                int x = site.X - 2 + k % 5, y = site.Y + 1 + k / 5;
                if (x < 0 || y >= Map.Height || Map.At(x, y) is Terrain.Water or Terrain.Mountain) { x = site.X; y = site.Y; }
                simulation.SubmitCommand(new SpawnEntityCommand(World, ScenarioAuthor, CommandModes.God, x, y, species, k % 2 == 0 ? Sex.Female : Sex.Male));
            }
        }
    }

    // First grass tile, scanning outward from the map's middle row in the given column, with grass around it. RD: towns
    // are founded by water (within WaterReach tiles, inside the townsfolk's search range); only if the column has no such
    // site anywhere is a dry site accepted (seed 9 put a town 12 tiles from water and its people died of thirst).
    private const int WaterReach = 6;

    // R3: and by timber where the column allows it, so the town can build houses (members search PerceptionRadius tiles).
    private const int WoodReach = 8, WoodNodesWanted = 4;

    private (int X, int Y)? FindTownSite(int column) =>
        FindTownSite(column, needWater: true, needWood: true) ?? FindTownSite(column, needWater: true, needWood: false)
        ?? FindTownSite(column, needWater: false, needWood: false);

    private bool WoodNear(int x, int y) => simulation.ReadResourceNodes()
        .Count(n => n.Kind == ResourceKind.Wood && System.Math.Abs(n.X - x) <= WoodReach && System.Math.Abs(n.Y - y) <= WoodReach) >= WoodNodesWanted;

    private (int X, int Y)? FindTownSite(int column, bool needWater, bool needWood)
    {
        for (int d = 0; d < Map.Height / 2; d++)
            foreach (int y in new[] { Map.Height / 2 - d, Map.Height / 2 + d })
                for (int dx = -6; dx <= 6; dx++)
                {
                    int x = column + dx;
                    if (x < 3 || y < 3 || x >= Map.Width - 3 || y >= Map.Height - 4) continue;
                    int grass = 0;
                    for (int oy = -2; oy <= 2; oy++)
                        for (int ox = -2; ox <= 2; ox++)
                            if (Map.At(x + ox, y + oy) == Terrain.Grass) grass++;
                    if (Map.At(x, y) == Terrain.Grass && grass >= 18 && (!needWater || WaterNear(x, y)) && (!needWood || WoodNear(x, y))) return (x, y);
                }
        return null;
    }

    private bool WaterNear(int x, int y)
    {
        for (int oy = -WaterReach; oy <= WaterReach; oy++)
            for (int ox = -WaterReach; ox <= WaterReach; ox++)
            {
                int wx = x + ox, wy = y + oy;
                if (wx >= 0 && wy >= 0 && wx < Map.Width && wy < Map.Height && Map.At(wx, wy) == Terrain.Water) return true;
            }
        return false;
    }

    private void SpawnStarterPopulation(int count)
    {
        // RP: keep in sync with WorldReport Opening.SpawnStarterPopulation. Herbivores spread one per slot (deer, rabbit, sheep,
        // rabbit); wolves come as a female + male pair once every 32 slots (about one wolf per 16 animals, in mated pairs).
        int[] herd = [SpeciesCatalog.Deer, SpeciesCatalog.Rabbit, SpeciesCatalog.Sheep, SpeciesCatalog.Rabbit];
        const int WolfPairEvery = 32; // RP: one wolf pair per this many slots
        int Mix(int slot) => slot % WolfPairEvery == WolfPairEvery - 1 ? SpeciesCatalog.Wolf : herd[slot % herd.Length];
        int placed = 0;
        int step = System.Math.Max(1, Map.Cells.Length / (count * 2)) | 1; // odd stride spreads the herd over the whole map
        for (int cell = 0; cell < Map.Cells.Length && placed < count; cell += step)
        {
            if (Map.Cells[cell] is not (Terrain.Grass or Terrain.Forest)) continue;
            int species = Mix(placed);
            var (sx, sy) = species == SpeciesCatalog.Sheep && FarmCell() is { } farm ? farm : (cell % Map.Width, cell / Map.Width); // RP: livestock lives at the towns
            var receipt = simulation.SubmitCommand(new SpawnEntityCommand(World, ScenarioAuthor, CommandModes.God, sx, sy, species,
                species == SpeciesCatalog.Wolf ? Sex.Female : Sex.Unspecified));
            if (receipt.Status != "Queued") break; // command queue full: stop rather than drop silently
            placed++;
            if (species == SpeciesCatalog.Wolf && placed < count)
            {
                receipt = simulation.SubmitCommand(new SpawnEntityCommand(World, ScenarioAuthor, CommandModes.God, cell % Map.Width, cell / Map.Width, species, Sex.Male));
                if (receipt.Status != "Queued") break;
                placed++;
            }
        }
    }

    // RP: sheep graze around the towns (ring 4–7 tiles from the centre, alternating towns), never on water or mountains.
    private (int X, int Y)? FarmCell()
    {
        if (townSites.Count == 0) return null;
        for (int attempt = 0; attempt < 64; attempt++)
        {
            int k = sheepPlaced + attempt;
            var (tx, ty) = townSites[k % townSites.Count];
            int ring = 4 + (k / townSites.Count) % 4, side = (k / (townSites.Count * 4)) % 8;
            var (dx, dy) = side switch { 0 => (ring, 0), 1 => (-ring, 0), 2 => (0, ring), 3 => (0, -ring), 4 => (ring, ring), 5 => (-ring, ring), 6 => (ring, -ring), _ => (-ring, -ring) };
            int x = tx + dx, y = ty + dy;
            if (x < 0 || y < 0 || x >= Map.Width || y >= Map.Height || Map.At(x, y) is Terrain.Water or Terrain.Mountain) continue;
            sheepPlaced = k + 1;
            return (x, y);
        }
        return null;
    }

    public override void _Process(double delta)
    {
        TicksRanThisFrame = Clock.Update(delta);
        for (int i = 0; i < TicksRanThisFrame; i++)
            simulation.Step();
        if (TicksRanThisFrame > 0)
        {
            PreviousSnapshot = Snapshot;
            Snapshot = simulation.ReadSnapshot();
        }
        DrainEvents();
        ReportPlayerOutcomes();
    }

    // Matches drained outcome events to commands the player issued; refreshes the map after applied terrain edits.
    private void ReportPlayerOutcomes()
    {
        if (playerCommands.Count == 0) { PlayerOutcomesThisFrame = []; return; }
        var found = ImmutableArray.CreateBuilder<(GameCommand, WorldEvent)>();
        foreach (var e in EventsThisFrame)
        {
            if (e.Kind is not (EventKinds.CommandApplied or EventKinds.CommandRejected) || !playerCommands.Remove(e.CommandSequence, out var command))
                continue;
            found.Add((command, e));
            if (command is SetTerrainCommand && e.Kind == EventKinds.CommandApplied) RefreshMap();
        }
        PlayerOutcomesThisFrame = found.ToImmutable();
    }

    private void RefreshMap()
    {
        Map = simulation.ReadMap();
        MapRevision++;
    }

    // ---- God tools: the player acts only through ordinary, validated God commands ----

    public CommandReceipt SpawnAt(int x, int y, int species) =>
        Submit(new SpawnEntityCommand(World, ScenarioAuthor, CommandModes.God, x, y, species));

    public CommandReceipt FoundAt(int x, int y, Faction faction, string name) =>
        Submit(new FoundSettlementCommand(World, ScenarioAuthor, CommandModes.God, x, y, faction, name));

    public CommandReceipt PaintTerrain(int x, int y, Terrain terrain) =>
        Submit(new SetTerrainCommand(World, ScenarioAuthor, CommandModes.God, x, y, terrain));

    // ---- Possession (T020): the same player, through ordinary Player commands ----

    public long PossessedId => simulation.ReadPossession(ScenarioAuthor);

    public long PlayerTarget(PlayerVerb verb) => simulation.ReadPlayerTarget(ScenarioAuthor, verb);

    public CommandReceipt PossessEntity(long id) => Submit(new PossessCommand(World, ScenarioAuthor, CommandModes.Player, id));

    public CommandReceipt ReleaseBody() => Submit(new ReleaseCommand(World, ScenarioAuthor, CommandModes.Player));

    public CommandReceipt MoveBody(int dx, int dy) => Submit(new MoveCommand(World, ScenarioAuthor, CommandModes.Player, dx, dy));

    public CommandReceipt ActBody(PlayerVerb verb, long target = 0) =>
        Submit(new InteractCommand(World, ScenarioAuthor, CommandModes.Player, verb, target));

    /// <summary>True while a movement command waits for its tick (one at a time, also while paused).</summary>
    public bool MovePending => playerCommands.Values.Any(c => c is MoveCommand);

    /// <summary>Names of towns whose founding waits for the next tick.</summary>
    public IEnumerable<string> PendingTownNames => playerCommands.Values.OfType<FoundSettlementCommand>().Select(c => c.Name)
        .Concat(Snapshot.Tick == savedTownsTick ? savedTowns : []);

    // Towns that waited for their tick when the loaded save was made; the simulation still has their commands.
    private string[] savedTowns = [];
    private long savedTownsTick = -1;

    private CommandReceipt Submit(GameCommand command)
    {
        var receipt = simulation.SubmitCommand(command);
        if (receipt.CommandSequence is long sequence) playerCommands[sequence] = command;
        return receipt;
    }

    // ---- Save / load (between frames on the owner thread; never inside Step) ----

    public static string QuickSavePath => ProjectSettings.GlobalizePath("user://saves/quicksave.fws");

    public void SaveTo(string path)
    {
        System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(path)!);
        SaveFiles.Write(simulation, path); // temp + verify + replace with .bak
    }

    /// <summary>Replaces the world with a saved one. Pending receipts, cursors and caches of the old world are dropped (A007 §3).</summary>
    public void LoadFrom(string path)
    {
        var loaded = SaveFiles.Read(path); // throws SaveFormatException and leaves the current world untouched on failure
        var ahead = SaveFiles.Read(path); // a second copy, one tick on, tells which towns are about to be founded
        ahead.Step();
        savedTowns = ahead.ReadSettlements().Select(t => t.Name).Except(loaded.ReadSettlements().Select(t => t.Name)).ToArray();
        simulation = loaded;
        playerCommands.Clear();
        birthRanks.Clear();
        birthCounts.Clear();
        rankedThrough = 0;
        eventCursor = simulation.ReadEvents(0, 1).LatestSequence; // old events belong to the replaced timeline view
        PreviousSnapshot = Snapshot = simulation.ReadSnapshot();
        savedTownsTick = Snapshot.Tick;
        EventsThisFrame = [];
        PlayerOutcomesThisFrame = [];
        LastGap = null;
        RefreshMap();
        WorldGeneration++;
    }

    private void DrainEvents()
    {
        var drained = ImmutableArray.CreateBuilder<WorldEvent>();
        LastGap = null;
        for (int page = 0; page < MaxEventPagesPerFrame; page++)
        {
            EventPage result = simulation.ReadEvents(eventCursor, EventPageLimit);
            if (result.Status == PageStatus.InvalidRequest)
                break;
            if (result.Status == PageStatus.Gap)
            {
                LastGap = (result.MissingFrom!.Value, result.MissingThrough!.Value);
                eventCursor = result.NextCursor;
                continue;
            }
            drained.AddRange(result.Records);
            bool advanced = result.NextCursor != eventCursor;
            eventCursor = result.NextCursor;
            if (!advanced || eventCursor >= result.LatestSequence)
                break;
        }
        EventsThisFrame = drained.ToImmutable();
    }

    // ---- Read-only queries for the observer UI (never mutate, never grant NPC knowledge) ----

    public EntityDetails? Details(long id) => simulation.ReadEntityDetails(World, new EntityId(id));

    public EntityMindView? Mind(long id) => simulation.ReadEntityMind(World, new EntityId(id));

    public AdventureView? Adventure(long id) => simulation.ReadAdventure(World, new EntityId(id));

    public SkillsView? Skills(long id) => simulation.ReadSkills(World, new EntityId(id));

    public HistoryPage History(long after, int limit) => simulation.ReadHistory(after, limit);

    public System.Collections.Generic.IReadOnlyList<SettlementView> Settlements() => simulation.ReadSettlements();

    public System.Collections.Generic.IReadOnlyList<(int X, int Y, int Crop)> FarmPlots(int id) => simulation.ReadFarmPlots(id);

    public System.Collections.Generic.IReadOnlyList<HouseView> Houses(int id) => simulation.ReadHouses(id);

    public System.Collections.Generic.IReadOnlyList<ResourceView> ResourceNodes() => simulation.ReadResourceNodes();

    /// <summary>Meat left in the carcass on a cell (0: none, eaten or rotted away).</summary>
    public int CarcassMeat(int x, int y) => simulation.ReadCarcassMeat(x, y);

    /// <summary>How long a body lies before it has rotted away.</summary>
    public int CarcassDecayTicks => simulation.Options.Ecology.CarcassDecayTicks;

    public ulong WorldSeed => simulation.Options.Seed;

    // How many of the same species and sex came into the world before each person. Ids count every creature, so rabbits
    // born in between would make names picked by id repeat within days. The world never forgets the dead, so the count
    // comes out the same after a load. Each id is looked at once.
    private readonly System.Collections.Generic.Dictionary<long, int> birthRanks = new();
    private readonly System.Collections.Generic.Dictionary<(int Species, Sex Sex), int> birthCounts = new();
    private long rankedThrough;

    /// <summary>Order of birth among this species and sex, from 0. Counted for humans and demons only; 0 for anyone else.</summary>
    public int BirthRank(long id)
    {
        while (rankedThrough < id && Details(rankedThrough + 1) is { } d)
        {
            rankedThrough++;
            if (d.SpeciesKey is not (SpeciesCatalog.Human or SpeciesCatalog.Demon)) continue;
            int rank = birthCounts.GetValueOrDefault((d.SpeciesKey, d.Sex));
            birthRanks[rankedThrough] = rank;
            birthCounts[(d.SpeciesKey, d.Sex)] = rank + 1;
        }
        return birthRanks.GetValueOrDefault(id);
    }

    public int DaysPerSeason => simulation.Options.Calendar.DaysPerSeason;

    public int TicksPerDay => simulation.Options.Calendar.TicksPerDay;

    public string SpeciesName(int key) => Species.TryGetValue(key, out var d) ? d.Name : $"Species {key}";
}
