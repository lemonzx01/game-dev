using System.Collections.Generic;
using FantasyWorld.Simulation;
using Game.Integration;
using Godot;

namespace Game.Presentation;

// Draws the bridge's most recent real WorldSnapshot in the isometric view (ADR A018, projection in Iso.cs) with the
// isometric atlas (Assets/Art/iso, imported by tools/art/import_iso_art.py at real proportions). Terrain is an
// isometric TileMapLayer rebuilt once per map revision; houses, farm plots, resources and creatures are drawn from
// simulation read models each frame, culled to the view and sorted back to front. It never invents entities,
// positions, stock or outcomes that are not in the simulation.
public partial class MapRenderer : Node2D
{
    [Export] public NodePath BridgePath = "../SimulationBridge";
    [Export] public Color PlaceholderColor = new(0.9f, 0.85f, 0.2f);
    [Export] public NodePath ObserverPath = "../Observer";
    [Export] public float StartZoom = 3f; // integer zoom keeps the pixel art crisp

    /// <summary>One sprite as drawn: its sheet and region, the region pixel placed on the anchor point, facing and scale.
    /// Name is the atlas sprite (empty for the fallback sheets). Used by the acceptance tests to prove what is drawn.</summary>
    public readonly record struct DrawnSprite(Texture2D Sheet, Rect2 Region, Vector2 Anchor, bool Mirrored, float Scale, string Name);

    // Ground strip columns (tools/art/import_iso_art.py GROUND).
    private const int GrassA = 0, Forest = 3, Rock = 4, Snow = 5, Shallow = 6, Deep = 7, Sand = 10;

    private SimulationBridge bridge = null!;
    private ObserverController? observer;
    private Texture2D iso = null!, props = null!, characters = null!;
    private readonly Dictionary<string, (Rect2 Region, Vector2 Anchor)> atlas = [];
    private TileMapLayer ground = null!;
    private int builtRevision = -1;
    private bool cameraPlaced;
    private IReadOnlyList<ResourceView> nodes = [];
    private long nodesTick = -1;

    public int BuiltRevision => builtRevision;

    public override void _Ready()
    {
        bridge = GetNode<SimulationBridge>(BridgePath);
        observer = GetNodeOrNull<ObserverController>(ObserverPath);
        iso = GD.Load<Texture2D>("res://Assets/Art/iso/iso_atlas.png");
        var sprites = GD.Load<Json>("res://Assets/Art/iso/iso_atlas.json").Data.AsGodotDictionary()["sprites"].AsGodotDictionary();
        foreach (var (name, value) in sprites)
        {
            var s = value.AsGodotDictionary();
            atlas[name.AsString()] = (new Rect2(s["x"].AsInt32(), s["y"].AsInt32(), s["w"].AsInt32(), s["h"].AsInt32()),
                new Vector2(s["ax"].AsInt32(), s["ay"].AsInt32()));
        }
        // Until Antigravity's isometric trees (02b) and dragon (12) arrive, those two keep the previous art.
        props = GD.Load<Texture2D>("res://Assets/Art/environment_props.png");
        characters = GD.Load<Texture2D>("res://Assets/Art/owner_sheet.png");
        TextureFilter = TextureFilterEnum.Nearest;
        ground = MakeGround();
        AddChild(ground);
        BuildTerrain();
        var map = bridge.Map;
        var camera = GetViewport().GetCamera2D()!;
        camera.Position = Iso.ToWorld(map.Width / 2f, map.Height / 2f);
        camera.Zoom = Vector2.One * StartZoom; // close enough to see creatures; wheel zooms out to the whole map
    }

    private static TileMapLayer MakeGround()
    {
        var strip = GD.Load<Texture2D>("res://Assets/Art/iso/iso_ground.png");
        var source = new TileSetAtlasSource { Texture = strip, TextureRegionSize = new Vector2I((int)Iso.TileW, (int)Iso.TileH) };
        for (int i = 0; i < strip.GetWidth() / (int)Iso.TileW; i++) source.CreateTile(new Vector2I(i, 0));
        var tiles = new TileSet
        {
            TileShape = TileSet.TileShapeEnum.Isometric,
            TileLayout = TileSet.TileLayoutEnum.DiamondDown,
            TileSize = new Vector2I((int)Iso.TileW, (int)Iso.TileH),
        };
        tiles.AddSource(source, 0);
        var layer = new TileMapLayer { TileSet = tiles, ShowBehindParent = true, Name = "Ground" };
        layer.Position = Iso.Feet(0, 0) - layer.MapToLocal(Vector2I.Zero); // Godot's layout origin onto Iso's
        return layer;
    }

    /// <summary>World centre of a ground tile as the TileMapLayer places it (acceptance: must equal Iso.Feet).</summary>
    public Vector2 GroundCentre(int x, int y) => ground.Position + ground.MapToLocal(new Vector2I(x, y));

    // Rebuilds the ground tiles (start, God terrain edits, load). Water touching land is shallow, grass touching water sand.
    private void BuildTerrain()
    {
        var map = bridge.Map;
        ground.Clear();
        for (int y = 0; y < map.Height; y++)
            for (int x = 0; x < map.Width; x++)
            {
                var kind = map.At(x, y);
                bool shore = kind == Terrain.Water ? Touches(map, x, y, t => t != Terrain.Water) : Touches(map, x, y, t => t == Terrain.Water);
                int tile = kind switch
                {
                    Terrain.Grass => shore ? Sand : GrassA + (int)(CellHash(x, y) % 2),
                    Terrain.Forest => Forest,
                    Terrain.Mountain => Rock,
                    Terrain.Snow => Snow,
                    _ => shore ? Shallow : Deep,
                };
                ground.SetCell(new Vector2I(x, y), 0, new Vector2I(tile, 0));
            }
        builtRevision = bridge.MapRevision;
    }

    private static bool Touches(MapView map, int x, int y, System.Func<Terrain, bool> match) =>
        (y > 0 && match(map.At(x, y - 1))) || (x > 0 && match(map.At(x - 1, y))) ||
        (y + 1 < map.Height && match(map.At(x, y + 1))) || (x + 1 < map.Width && match(map.At(x + 1, y)));

    private static uint CellHash(int x, int y)
    {
        uint h = unchecked((uint)x * 0x85ebca6bu ^ (uint)y * 0xc2b2ae35u);
        h ^= h >> 16;
        return unchecked(h * 0x7feb352du) ^ (h >> 11);
    }

    public override void _Process(double delta)
    {
        if (builtRevision != bridge.MapRevision) BuildTerrain();
        UpdateMotion((float)delta);
        if (!cameraPlaced && bridge.Settlements() is { Count: > 0 } towns) // towns appear on the first tick
        {
            GetViewport().GetCamera2D()!.Position = Iso.Feet(towns[0].X, towns[0].Y);
            cameraPlaced = true;
        }
        QueueRedraw(); // creatures move and the selection ring follows input
    }

    // ---- Depth-sorted drawing ----
    // Everything standing on the ground is drawn back to front by the world y of its feet. Buildings sort at their cell
    // centre, just ahead of anyone on that cell: builders work on the site's own cell, the homeless sleep at the town
    // centre, so those people are drawn in front of the walls. Plots are low and sort at their back corner, so anyone
    // on or next to a plot stands on top of it. Ties break by kind, then by a fixed key (creature id), so overlapping
    // sprites never swap order from frame to frame.
    private enum ItemKind : byte { Resource, Plot, House, Store, Creature }
    private readonly record struct Item(float Y, ItemKind Kind, int Index, long Key);

    private readonly List<Item> items = [];
    private readonly List<EntityRow> rows = [];
    private readonly List<(int X, int Y, int Crop)> plots = [];
    private readonly List<HouseView> houses = [];
    private readonly List<SettlementView> towns = [];
    private Rect2 view;

    private bool InView(Vector2 at) => view.HasPoint(at);

    public override void _Draw()
    {
        WorldSnapshot snapshot = bridge.Snapshot;
        if (snapshot is null)
            return;
        view = (GetGlobalTransformWithCanvas().AffineInverse() * GetViewportRect()).Grow(160); // tall sprites reach in
        items.Clear(); rows.Clear(); plots.Clear(); houses.Clear(); towns.Clear();

        if (nodesTick != snapshot.Tick) { nodes = bridge.ResourceNodes(); nodesTick = snapshot.Tick; }
        for (int i = 0; i < nodes.Count; i++)
            if (nodes[i].Kind is ResourceKind.Food or ResourceKind.Wood && InView(Iso.Feet(nodes[i].X, nodes[i].Y)))
                items.Add(new Item(Iso.Feet(nodes[i].X, nodes[i].Y).Y, ItemKind.Resource, i, nodes[i].Y * 65536L + nodes[i].X));

        foreach (var town in bridge.Settlements())
        {
            towns.Add(town);
            if (InView(Iso.Feet(town.X, town.Y))) items.Add(new Item(Iso.Feet(town.X, town.Y).Y - 0.01f, ItemKind.Store, towns.Count - 1, town.Id));
            foreach (var p in bridge.FarmPlots(town.Id))
            {
                if (!InView(Iso.Feet(p.X, p.Y))) continue;
                plots.Add(p);
                items.Add(new Item(Iso.ToWorld(p.X, p.Y).Y, ItemKind.Plot, plots.Count - 1, p.Y * 65536L + p.X));
            }
            foreach (var house in bridge.Houses(town.Id))
            {
                if (!InView(Iso.Feet(house.X, house.Y))) continue;
                houses.Add(house);
                items.Add(new Item(Iso.Feet(house.X, house.Y).Y - 0.01f, ItemKind.House, houses.Count - 1, house.Y * 65536L + house.X));
            }
        }

        foreach (var chunk in snapshot.Chunks)
            foreach (EntityRow row in chunk)
            {
                var at = DrawnAt(row);
                var feet = Iso.Feet(at.X, at.Y);
                if (!InView(feet)) continue;
                rows.Add(row);
                items.Add(new Item(feet.Y, ItemKind.Creature, rows.Count - 1, row.Id.Value));
            }

        items.Sort((a, b) => a.Y != b.Y ? a.Y.CompareTo(b.Y) : a.Kind != b.Kind ? a.Kind.CompareTo(b.Kind) : a.Key.CompareTo(b.Key));
        foreach (var item in items)
            switch (item.Kind)
            {
                case ItemKind.Resource: DrawResource(nodes[item.Index]); break;
                case ItemKind.Plot: DrawPlot(plots[item.Index]); break;
                case ItemKind.House: DrawHouse(houses[item.Index]); break;
                case ItemKind.Store: DrawAtlas("storehouse", Iso.ToWorld(towns[item.Index].X + 1, towns[item.Index].Y + 1)); break;
                case ItemKind.Creature: DrawCreature(rows[item.Index]); break;
            }
        DrawTownNames(); // on top of everything, readable at any zoom
    }

    private void DrawAtlas(string name, Vector2 at, bool mirrored = false, Color? tint = null)
    {
        var (region, anchor) = atlas[name];
        DrawSetTransform(at, 0, new Vector2(mirrored ? -1 : 1, 1));
        DrawTextureRectRegion(iso, new Rect2(-anchor, region.Size), region, tint ?? Colors.White);
        DrawSetTransform(Vector2.Zero, 0, Vector2.One);
    }

    // Trees and berry bushes keep the previous 32 px props until the isometric ones arrive, bottom-centred on the
    // cell centre at about real size (a tree about 10 m, a bush about 1 m).
    private static Rect2 Prop(int slot) => new(slot * 32, 0, 32, 32);

    private void DrawResource(ResourceView n)
    {
        var feet = Iso.Feet(n.X, n.Y) + new Vector2(0, 4);
        bool tree = n.Kind == ResourceKind.Wood;
        var region = tree ? Prop(n.Amount == 0 ? 2 : CellHash(n.X, n.Y) % 3 == 0 ? 1 : 0) : Prop(n.Amount > 0 ? 3 : 4);
        float size = tree && n.Amount > 0 ? 96 : 32;
        DrawTextureRectRegion(props, new Rect2(feet - new Vector2(size / 2, size), Vector2.One * size), region);
    }

    // Farm plots: bare farmland, then young, tall and ripe crop as it grows (harvestable from 3, of 10).
    private void DrawPlot((int X, int Y, int Crop) p)
    {
        var corner = Iso.ToWorld(p.X + 1, p.Y + 1);
        if (p.Crop <= 0) DrawAtlas("farmland", Iso.Feet(p.X, p.Y));
        else DrawAtlas(p.Crop < 3 ? "crop_young" : p.Crop < 7 ? "crop_tall" : "crop_ripe", corner);
    }

    // A finished house is one of three styles (fixed per cell); a building site shows its stage of construction.
    private void DrawHouse(HouseView house)
    {
        var corner = Iso.ToWorld(house.X + 1, house.Y + 1);
        if (house.Built)
        {
            DrawAtlas((CellHash(house.X, house.Y) % 3) switch { 0 => "house_thatch", 1 => "house_slate", _ => "house_tile" }, corner);
            return;
        }
        float done = (float)house.Labour / Mathf.Max(1, house.LabourNeeded);
        DrawAtlas(done < 1 / 3f ? "site_1" : done < 2 / 3f ? "site_2" : "site_3", corner);
    }

    private void DrawTownNames()
    {
        var font = ThemeDB.FallbackFont;
        float scale = 1f / Mathf.Max(0.05f, GetViewport().GetCamera2D()?.Zoom.X ?? 1f);
        foreach (var town in towns)
        {
            var faction = town.Faction == Faction.Human ? new Color("7fb0ff") : new Color("ff7a7a");
            string label = town.Abandoned ? $"{town.Name} (ruins)" : $"{town.Name} ({town.Population})";
            int fontSize = (int)Mathf.Clamp(14 * scale, 8, 96);
            var at = Iso.Feet(town.X, town.Y) + new Vector2(-Iso.TileW / 2, -72);
            DrawStringOutline(font, at, label, HorizontalAlignment.Left, -1, fontSize, Mathf.Max(1, fontSize / 7), new Color(0.05f, 0.05f, 0.08f));
            DrawString(font, at, label, HorizontalAlignment.Left, -1, fontSize, faction);
        }
    }

    // ---- Character animation (presentation only: reads rows, never changes the simulation) ----
    // Isometric sheets have two facings (front looks down-right, back looks up-right) and are mirrored for the other
    // two directions. Columns per species: idle, walk_0..3, then work/attack for people, graze/rest (sheep),
    // graze/alert (deer, rabbit), eat/attack (wolf). The dragon keeps the previous owner sheet for now.
    private const int Frame = 104, DragonRow = 13;
    private const float DragonScale = 69f / 64f; // its 64 px body to 6.5 m, beside an 18 px (1.7 m) person

    // Guards wear the guard sprite. Job is not on the snapshot row, so it is read from details at most every 20 ticks per person.
    private readonly Dictionary<long, (long Tick, bool Guard)> guardCache = [];

    private bool IsGuard(EntityRow row)
    {
        long now = bridge.Snapshot.Tick;
        if (guardCache.TryGetValue(row.Id.Value, out var c) && now - c.Tick < 20 && now >= c.Tick) return c.Guard;
        bool guard = bridge.Details(row.Id.Value) is { Job: Job.Guard };
        if (guardCache.Count > 4096) guardCache.Clear();
        guardCache[row.Id.Value] = (now, guard);
        return guard;
    }

    private sealed class Motion
    {
        public Vector2 Pos, Target;
        public bool Back, Mirrored;
        public long SeenTick;
    }

    private readonly Dictionary<long, Motion> motion = [];
    private long motionTick = -1;
    private float clock;

    // Each new tick sets targets (and facing from the step as seen on screen); positions glide toward them between ticks.
    private void UpdateMotion(float delta)
    {
        clock += delta;
        var snapshot = bridge.Snapshot;
        if (snapshot is not null && snapshot.Tick != motionTick)
        {
            motionTick = snapshot.Tick;
            int live = 0;
            foreach (var chunk in snapshot.Chunks)
                foreach (var row in chunk)
                {
                    live++;
                    var target = new Vector2(row.X, row.Y);
                    if (!motion.TryGetValue(row.Id.Value, out var m))
                        motion[row.Id.Value] = m = new Motion { Pos = target, Target = target, Mirrored = (row.Id.Value & 1) == 1 };
                    var step = Iso.ScreenStep(target.X - m.Target.X, target.Y - m.Target.Y);
                    if (step.Y != 0) m.Back = step.Y < 0;
                    if (step.X != 0) m.Mirrored = step.X < 0;
                    m.Target = target;
                    if (m.Pos.DistanceTo(target) > 3) m.Pos = target; // teleport, load or long catch-up: no sliding across the map
                    m.SeenTick = snapshot.Tick;
                }
            if (motion.Count > live + 64)
            {
                var gone = new List<long>();
                foreach (var (id, m) in motion) if (m.SeenTick != snapshot.Tick) gone.Add(id);
                foreach (var id in gone) motion.Remove(id);
            }
        }
        float k = 1f - Mathf.Exp(-delta * 14f);
        foreach (var m in motion.Values) m.Pos = m.Pos.Lerp(m.Target, k);
    }

    private Vector2 DrawnAt(EntityRow row) => motion.TryGetValue(row.Id.Value, out var m) ? m.Pos : new Vector2(row.X, row.Y);

    private static int Hash(long id) => (int)(((ulong)id * 2654435761UL >> 7) & 0x7fffffff);

    private string? SpeciesSprite(EntityRow row) => row.VisualKey switch
    {
        SpeciesCatalog.Human => row.LifeState == LifeStates.Alive && IsGuard(row) ? "guard" : "human",
        SpeciesCatalog.Demon => "demon",
        SpeciesCatalog.Sheep => "sheep",
        SpeciesCatalog.Deer => "deer",
        SpeciesCatalog.Rabbit => "rabbit",
        SpeciesCatalog.Wolf => "wolf",
        _ => null,
    };

    private string Column(EntityRow row, string species, bool moving)
    {
        float t = clock + (Hash(row.Id.Value) % 97) * 0.13f;
        var action = (ActionKind)row.Action;
        if (moving) return $"walk_{(int)(t * (action == ActionKind.Flee ? 12f : 8f)) % 4}";
        bool person = species is "human" or "guard" or "demon";
        return action switch
        {
            ActionKind.Work when person => (int)(t * 3f) % 2 == 0 ? "work" : "idle",
            ActionKind.Hunt or ActionKind.Defend when person || species == "wolf" => (int)(t * 4f) % 2 == 0 ? "attack" : "idle",
            ActionKind.Eat or ActionKind.Drink when !person => species == "wolf" ? "eat" : "graze",
            ActionKind.Rest or ActionKind.Sleep when species == "sheep" => "rest",
            ActionKind.Flee when species is "deer" or "rabbit" => "alert",
            _ => "idle",
        };
    }

    // People asleep or dead lie down: their idle frame turned on its side (there is no lying frame yet).
    private static bool Lying(EntityRow row, bool animal) =>
        row.LifeState == LifeStates.Dead || (!animal && (ActionKind)row.Action == ActionKind.Sleep);

    private void DrawCreature(EntityRow row)
    {
        bool dead = row.LifeState == LifeStates.Dead;
        var at = DrawnAt(row);
        var feet = Iso.Feet(at.X, at.Y);
        if (observer is not null && row.Id.Value == observer.SelectedId)
        {
            DrawSetTransform(feet, 0, new Vector2(1, 0.5f)); // a ring flat on the ground
            DrawArc(Vector2.Zero, 12, 0, Mathf.Tau, 32, new Color("ffe066"), 2);
            DrawSetTransform(Vector2.Zero, 0, Vector2.One);
        }
        if (SpriteOf(row) is not { } sprite)
        {
            DrawRect(new Rect2(feet - new Vector2(6, 12), new Vector2(12, 12)), dead ? new Color(0.45f, 0.45f, 0.45f, 0.8f) : PlaceholderColor);
            return;
        }
        bool animal = row.VisualKey != SpeciesCatalog.Human && row.VisualKey != SpeciesCatalog.Demon;
        float turn = Lying(row, animal) ? Mathf.Pi / 2 * (sprite.Mirrored ? -1 : 1) : 0;
        // Lying sprites pivot on the feet and settle so the body rests on the ground.
        var origin = turn == 0 ? feet : feet + new Vector2(0, -2);
        DrawSetTransform(origin, turn, new Vector2(sprite.Mirrored ? -sprite.Scale : sprite.Scale, sprite.Scale));
        DrawTextureRectRegion(sprite.Sheet, new Rect2(-sprite.Anchor, sprite.Region.Size), sprite.Region,
            dead ? new Color(0.78f, 0.76f, 0.8f, 0.9f) : Colors.White);
        DrawSetTransform(Vector2.Zero, 0, Vector2.One);
    }

    /// <summary>
    /// The sheet, source frame, anchor and facing a creature is drawn with this frame (null: no sprite, placeholder
    /// square). Also used by the acceptance tests to prove what is actually drawn.
    /// </summary>
    public DrawnSprite? SpriteOf(EntityRow row)
    {
        bool dead = row.LifeState == LifeStates.Dead;
        motion.TryGetValue(row.Id.Value, out var m);
        bool moving = !dead && m is not null && m.Pos.DistanceSquaredTo(m.Target) > 0.0004f;
        bool mirrored = m is { Mirrored: true };
        if (row.VisualKey == SpeciesCatalog.Dragon)
        {
            int col = dead ? 12 : moving ? 2 + (int)(clock * 8f) % 4 : 0; // owner sheet: idle 0, walk 2-5, dead 12
            return new DrawnSprite(characters, new Rect2(col * Frame, DragonRow * Frame, Frame, Frame), new Vector2(Frame / 2f, Frame - 2),
                mirrored, DragonScale, "");
        }
        if (SpeciesSprite(row) is not { } species) return null;
        string name = $"{species}_{(m is { Back: true } ? "back" : "front")}_{(dead ? "idle" : Column(row, species, moving))}";
        if (!atlas.ContainsKey(name))
        {
            FallbackFrames++; // a frame the atlas lacks: counted so the acceptance can prove none is missing
            name = $"{species}_front_idle"; // every species has this one
        }
        var s = atlas[name];
        // Anchored on the frame's true middle, so a mirrored sprite stays on the same feet (odd widths too).
        return new DrawnSprite(iso, s.Region, new Vector2(s.Region.Size.X / 2f, s.Anchor.Y), mirrored, 1f, name);
    }

    /// <summary>How many times a creature asked for a frame the atlas lacks and got its idle frame instead.</summary>
    public int FallbackFrames { get; private set; }

    /// <summary>World rectangle of a creature's upright sprite where it is drawn now (null: not drawn as a sprite).
    /// Clicks are tested against this, so they hit what the player sees.</summary>
    public Rect2? DrawnBounds(EntityRow row)
    {
        if (SpriteOf(row) is not { } sprite) return null;
        var at = DrawnAt(row);
        var feet = Iso.Feet(at.X, at.Y);
        return new Rect2(feet - sprite.Anchor * sprite.Scale, sprite.Region.Size * sprite.Scale);
    }
}
