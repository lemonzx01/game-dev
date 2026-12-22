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
    [Export] public float StartZoom = 2f; // integer zoom keeps the pixel art crisp; 2 shows a whole town and its people

    /// <summary>One sprite as drawn: its sheet and region, the region pixel placed on the anchor point, facing and scale.
    /// Name is the atlas sprite (empty for the fallback sheets). Used by the acceptance tests to prove what is drawn.</summary>
    public readonly record struct DrawnSprite(Texture2D Sheet, Rect2 Region, Vector2 Anchor, bool Mirrored, float Scale, string Name);

    // Ground strip columns (tools/art/import_iso_art.py GROUND).
    private const int GrassA = 0, Forest = 3, Rock = 4, Snow = 5, Shallow = 6, Deep = 7, Sand = 10;

    private SimulationBridge bridge = null!;
    private ObserverController? observer;
    private Texture2D iso = null!;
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
        TextureFilter = TextureFilterEnum.Nearest;
        ground = MakeGround();
        AddChild(ground);
        shadow = MakeShadow();
        // Static layers under everything drawn per frame; Godot keeps their draw commands until the map changes.
        shadowLayer = new Node2D { ShowBehindParent = true, Name = "SceneryShadows" };
        shadowLayer.Draw += DrawSceneryShadows;
        AddChild(shadowLayer);
        farScenery = new Node2D { ShowBehindParent = true, Name = "FarScenery", Visible = false };
        farScenery.Draw += DrawFarScenery;
        AddChild(farScenery);
        BuildTerrain();
        var map = bridge.Map;
        var camera = GetViewport().GetCamera2D()!;
        camera.Position = Iso.ToWorld(map.Width / 2f, map.Height / 2f);
        camera.Zoom = Vector2.One * StartZoom; // close enough to see creatures; wheel zooms out to the whole map
        if (camera is CameraController control) // the wheel can zoom out until the whole map diamond fits on screen
        {
            var screen = GetViewportRect().Size;
            float span = map.Width + map.Height;
            control.MinZoom = Mathf.Min(control.MinZoom, Mathf.Min(screen.X / (span * Iso.TileW / 2f), screen.Y / (span * Iso.TileH / 2f)));
        }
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
        BakeFields(map);
        UpdateMarks(force: true);
        builtRevision = bridge.MapRevision;
    }

    // ---- Scenery (presentation only) ----
    // Forest cells get two or three trees, mountains the odd boulder, shores reeds, so woods read as woods from far away.
    // These are scenery for the terrain itself, not harvestable resources: Wood nodes from the simulation are still drawn
    // on their cell centre (DrawResource), and scenery keeps clear of the centre so the two never stand in one spot.
    private readonly List<(Vector2 Feet, string Name, int Cell)> decor = [];
    private readonly HashSet<int> occupied = []; // house and plot cells in view this frame: no scenery on them
    private readonly HashSet<int> nodeFront = []; // zoomed out: cells whose scenery is redrawn over a resource node
    private const int TownClearing = 3;          // cells around a town centre kept free of scenery (fields, houses)

    // ---- Ground marks (GroundMarks: soil, fences, paths, yards), rebuilt when towns, houses or plots change ----
    private readonly GroundMarks marks = new();
    private ImageTexture? marksTexture;
    private long marksSignature = long.MinValue;
    private readonly List<TownMarks> townMarks = [];
    private readonly HashSet<int> homes = []; // cells with a finished house
    public GroundMarks Marks => marks;

    private void UpdateMarks(bool force)
    {
        long signature = 17;
        townMarks.Clear();
        homes.Clear();
        foreach (var town in bridge.Settlements())
        {
            var houseCells = new List<Vector2I>();
            foreach (var house in bridge.Houses(town.Id))
            {
                houseCells.Add(new Vector2I(house.X, house.Y));
                if (house.Built) homes.Add(house.Y * bridge.Map.Width + house.X);
            }
            var plotCells = new List<Vector2I>();
            foreach (var plot in bridge.FarmPlots(town.Id)) plotCells.Add(new Vector2I(plot.X, plot.Y));
            townMarks.Add(new TownMarks(new Vector2I(town.X, town.Y), houseCells, plotCells));
            signature = signature * 31 + town.Id * 7919 + town.X * 131 + town.Y;
            foreach (var c in houseCells) signature = signature * 31 + c.X * 257 + c.Y + 1;
            foreach (var c in plotCells) signature = signature * 31 + c.X * 263 + c.Y + 2;
        }
        if (!force && signature == marksSignature) return;
        marksSignature = signature;
        var map = bridge.Map;
        marks.Build(map, townMarks);
        if (marksTexture == null || marksTexture.GetWidth() != marks.Mask.GetWidth() || marksTexture.GetHeight() != marks.Mask.GetHeight())
            marksTexture = ImageTexture.CreateFromImage(marks.Mask);
        else
            marksTexture.Update(marks.Mask);
        (ground.Material as ShaderMaterial)?.SetShaderParameter("marks", marksTexture);
        PlaceDecor(map); // paths and fields push scenery aside
    }
    public int DecorCount => decor.Count;
    /// <summary>Every scenery item's cell and sprite (acceptance: none on a path, a field or a town clearing).</summary>
    public IEnumerable<(int Cell, string Name)> DecorItems { get { foreach (var d in decor) yield return (d.Cell, d.Name); } }
    // Zoomed in, scenery is depth-sorted with creatures each frame (someone can walk behind a tree). Zoomed out there are
    // thousands of trees and creatures are a few pixels tall, so scenery is drawn once into FarScenery instead.
    private const float NearZoom = 0.75f;
    private Node2D shadowLayer = null!, farScenery = null!;
    private Texture2D shadow = null!;
    public bool SceneryBaked => farScenery.Visible;

    private static ImageTexture MakeShadow()
    {
        var image = Image.CreateEmpty(32, 16, false, Image.Format.Rgba8);
        for (int y = 0; y < 16; y++)
            for (int x = 0; x < 32; x++)
            {
                float dx = (x + 0.5f - 16) / 16f, dy = (y + 0.5f - 8) / 8f;
                if (dx * dx + dy * dy <= 1) image.SetPixel(x, y, ShadowColor);
            }
        return ImageTexture.CreateFromImage(image);
    }

    private void DrawSceneryShadows()
    {
        foreach (var (feet, name, _) in decor)
            if (name != "reeds") DrawShadowOn(shadowLayer, feet, name == "boulders" ? 9f : 15f);
    }

    private void DrawFarScenery()
    {
        foreach (var (feet, name, _) in decor)
        {
            var (region, anchor) = atlas[name];
            farScenery.DrawTextureRectRegion(iso, new Rect2(feet - anchor, region.Size), region);
        }
    }

    private void DrawShadowOn(CanvasItem canvas, Vector2 feet, float radius) =>
        canvas.DrawTextureRect(shadow, new Rect2(feet + new Vector2(radius * 0.35f - radius, 1 - radius / 2), new Vector2(radius * 2, radius)), false);

    private void PlaceDecor(MapView map)
    {
        decor.Clear();
        var settled = bridge.Settlements(); // towns appear on the first tick; UpdateMarks runs this again then
        for (int y = 0; y < map.Height; y++)
            for (int x = 0; x < map.Width; x++)
            {
                var kind = map.At(x, y);
                uint h = CellHash(x + 911, y + 37);
                int cell = y * map.Width + x;
                bool clearing = false;
                foreach (var town in settled)
                    clearing |= Mathf.Max(Mathf.Abs(town.X - x), Mathf.Abs(town.Y - y)) <= TownClearing;
                if (clearing || marks.PathCells.Contains(cell) || marks.FieldCells.Contains(cell)) continue;
                if (kind == Terrain.Forest)
                {
                    int count = 2 + (int)(h % 2);
                    for (int k = 0; k < count; k++)
                    {
                        uint r = CellHash(x * 4 + k + 1, y * 7 + 3);
                        var off = new Vector2((r & 255) / 255f - 0.5f, ((r >> 8) & 255) / 255f - 0.5f) * 0.9f;
                        if (Mathf.Abs(off.X) < 0.22f && Mathf.Abs(off.Y) < 0.22f) off = off.Normalized() * 0.32f; // keep the centre free
                        string tree = (r >> 16) % 10 < 7 ? Trees[(r >> 20) % 3] : Trees[3 + (r >> 20) % 2];
                        decor.Add((Iso.ToWorld(x + 0.5f + off.X, y + 0.5f + off.Y), tree, cell));
                    }
                }
                else if (kind == Terrain.Mountain && h % 4 == 0)
                    decor.Add((Iso.ToWorld(x + 0.3f + (h >> 8) % 5 * 0.1f, y + 0.3f + (h >> 12) % 5 * 0.1f), "boulders", cell));
                else if (kind == Terrain.Grass && h % 3 == 0 && Touches(map, x, y, t => t == Terrain.Water))
                    decor.Add((Iso.ToWorld(x + 0.25f + (h >> 8) % 6 * 0.1f, y + 0.25f + (h >> 12) % 6 * 0.1f), "reeds", cell));
            }
        decor.Sort((a, b) => a.Feet.Y != b.Feet.Y ? a.Feet.Y.CompareTo(b.Feet.Y) : a.Feet.X.CompareTo(b.Feet.X)); // back to front
        shadowLayer.QueueRedraw();
        farScenery.QueueRedraw();
    }

    // ---- Smooth ground (Shaders/terrain.gdshader) ----
    // One signed distance field per terrain class, in cells (+ inside, - outside, 0 on the border between cell centres),
    // clamped to +-FieldRange and packed into one RGBA8 texel per cell: r water, g forest, b mountain, a snow.
    private const float FieldRange = 4f;
    private static readonly Terrain[] FieldClasses = [Terrain.Water, Terrain.Forest, Terrain.Mountain, Terrain.Snow];
    private Image? fieldImage;
    private ImageTexture? fieldTexture;

    private void BakeFields(MapView map)
    {
        int w = map.Width, h = map.Height;
        var bytes = new byte[w * h * 4];
        for (int c = 0; c < FieldClasses.Length; c++)
        {
            var kind = FieldClasses[c];
            var toInside = Chamfer(map, t => t == kind);   // distance to the nearest cell of this class
            var toOutside = Chamfer(map, t => t != kind);  // distance to the nearest cell of any other class
            for (int i = 0; i < w * h; i++)
            {
                float sd = map.Cells[i] == kind ? toOutside[i] - 0.5f : 0.5f - toInside[i];
                sd = Mathf.Clamp(sd, -FieldRange, FieldRange);
                bytes[i * 4 + c] = (byte)Mathf.RoundToInt((sd + FieldRange) / (2 * FieldRange) * 255f);
            }
        }
        fieldImage = Image.CreateFromData(w, h, false, Image.Format.Rgba8, bytes);
        if (fieldTexture == null || fieldTexture.GetWidth() != w || fieldTexture.GetHeight() != h)
            fieldTexture = ImageTexture.CreateFromImage(fieldImage);
        else
            fieldTexture.Update(fieldImage);
        var material = ground.Material as ShaderMaterial ?? new ShaderMaterial { Shader = GD.Load<Shader>("res://Presentation/Shaders/terrain.gdshader") };
        material.SetShaderParameter("fields", fieldTexture);
        material.SetShaderParameter("map_size", new Vector2(w, h));
        ground.Material = material;
    }

    // Two-pass chamfer distance (1 and sqrt 2) from every cell to the nearest cell matching `source`.
    private static float[] Chamfer(MapView map, System.Func<Terrain, bool> source)
    {
        int w = map.Width, h = map.Height;
        const float Far = 1e6f, Diagonal = 1.41421356f;
        var d = new float[w * h];
        for (int i = 0; i < d.Length; i++) d[i] = source(map.Cells[i]) ? 0f : Far;
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                int i = y * w + x;
                if (x > 0) d[i] = Mathf.Min(d[i], d[i - 1] + 1f);
                if (y > 0)
                {
                    d[i] = Mathf.Min(d[i], d[i - w] + 1f);
                    if (x > 0) d[i] = Mathf.Min(d[i], d[i - w - 1] + Diagonal);
                    if (x + 1 < w) d[i] = Mathf.Min(d[i], d[i - w + 1] + Diagonal);
                }
            }
        for (int y = h - 1; y >= 0; y--)
            for (int x = w - 1; x >= 0; x--)
            {
                int i = y * w + x;
                if (x + 1 < w) d[i] = Mathf.Min(d[i], d[i + 1] + 1f);
                if (y + 1 < h)
                {
                    d[i] = Mathf.Min(d[i], d[i + w] + 1f);
                    if (x + 1 < w) d[i] = Mathf.Min(d[i], d[i + w + 1] + Diagonal);
                    if (x > 0) d[i] = Mathf.Min(d[i], d[i + w - 1] + Diagonal);
                }
            }
        return d;
    }

    /// <summary>The terrain the ground shader paints at a cell's centre, decoded from the baked fields exactly as the
    /// shader does without its noise warp (acceptance: must equal the simulation map everywhere).</summary>
    public Terrain GroundClassAt(int x, int y)
    {
        var p = fieldImage!.GetPixel(x, y);
        float[] sd = [p.R * 2 * FieldRange - FieldRange, p.G * 2 * FieldRange - FieldRange, p.B * 2 * FieldRange - FieldRange, p.A * 2 * FieldRange - FieldRange];
        if (sd[0] > 0) return Terrain.Water;
        float m = Mathf.Max(sd[1], Mathf.Max(sd[2], sd[3]));
        if (m <= 0) return Terrain.Grass;
        return m == sd[1] ? Terrain.Forest : m == sd[2] ? Terrain.Mountain : Terrain.Snow;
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

    private int seenGeneration;

    // A load replaces the world, perhaps at the very same tick: everything remembered about its creatures goes.
    private void ForgetOldWorld()
    {
        if (seenGeneration == bridge.WorldGeneration) return;
        seenGeneration = bridge.WorldGeneration;
        motion.Clear();
        guardCache.Clear();
        nameTags.Clear();
        motionTick = nodesTick = -1;
    }

    public override void _Process(double delta)
    {
        ForgetOldWorld();
        if (builtRevision != bridge.MapRevision) BuildTerrain();
        else UpdateMarks(force: false);
        farScenery.Visible = GetViewport().GetCamera2D() is { } eye && eye.Zoom.X < NearZoom;
        UpdateMotion((float)delta);
        if (!cameraPlaced && bridge.Settlements() is { Count: > 0 } towns) // towns appear on the first tick
        {
            GetViewport().GetCamera2D()!.Position = Iso.Feet(towns[0].X, towns[0].Y);
            cameraPlaced = true;
        }
        FindPointers();
        QueueRedraw(); // creatures move and the selection ring follows input
    }

    // ---- Depth-sorted drawing ----
    // Everything standing on the ground is drawn back to front by the world y of its feet. Buildings sort at their cell
    // centre, just ahead of anyone on that cell: builders work on the site's own cell, the homeless sleep at the town
    // centre, so those people are drawn in front of the walls. Whoever sleeps in a finished house is indoors, behind it
    // (DepthOf). Plots are low and sort at their back corner, so anyone
    // on or next to a plot stands on top of it. Ties break by kind, then by a fixed key (creature id), so overlapping
    // sprites never swap order from frame to frame.
    private enum ItemKind : byte { Decor, Resource, Plot, Fence, House, Store, Creature }
    private readonly record struct Item(float Y, ItemKind Kind, int Index, long Key);

    private readonly List<Item> items = [];
    private readonly List<EntityRow> rows = [];
    private readonly List<(int X, int Y, int Crop)> plots = [];
    private readonly List<HouseView> houses = [];
    private readonly List<SettlementView> towns = [];
    private Rect2 view;

    private bool InView(Vector2 at) => view.HasPoint(at);

    /// <summary>The line a creature is sorted by: its feet, or just behind the house it sleeps in.</summary>
    public float DepthOf(EntityRow row) => InBedAtHome(row) ? Iso.Feet(row.X, row.Y).Y - 0.02f : DrawnFeet(row).Y;

    // The simulation puts someone to sleep on the very tick of their last step; on screen they first have to get there.
    private bool InBed(EntityRow row) =>
        (ActionKind)row.Action == ActionKind.Sleep && Names.IsPerson(row.VisualKey) && row.LifeState == LifeStates.Alive
            && (!motion.TryGetValue(row.Id.Value, out var m) || m.Pos.DistanceSquaredTo(m.Goal) <= 0.25f);

    private bool InBedAtHome(EntityRow row) => InBed(row) && homes.Contains(row.Y * bridge.Map.Width + row.X);

    public override void _Draw()
    {
        WorldSnapshot snapshot = bridge.Snapshot;
        if (snapshot is null)
            return;
        view = (GetGlobalTransformWithCanvas().AffineInverse() * GetViewportRect()).Grow(160); // tall sprites reach in
        items.Clear(); rows.Clear(); plots.Clear(); houses.Clear(); towns.Clear(); occupied.Clear();

        if (nodesTick != snapshot.Tick) { nodes = bridge.ResourceNodes(); nodesTick = snapshot.Tick; }
        for (int i = 0; i < nodes.Count; i++)
            if (nodes[i].Kind is ResourceKind.Food or ResourceKind.Wood && InView(Iso.Feet(nodes[i].X, nodes[i].Y)))
                items.Add(new Item(Iso.Feet(nodes[i].X, nodes[i].Y).Y, ItemKind.Resource, i, nodes[i].Y * 65536L + nodes[i].X));
        // Soft shadows under standing trees (scenery shadows are in SceneryShadows): light comes from the upper left.
        foreach (var item in items)
            if (nodes[item.Index].Kind == ResourceKind.Wood && nodes[item.Index].Amount > 0)
                DrawShadowOn(this, Iso.Feet(nodes[item.Index].X, nodes[item.Index].Y), 15f);

        foreach (var town in bridge.Settlements())
        {
            towns.Add(town);
            if (InView(Iso.Feet(town.X, town.Y))) items.Add(new Item(Iso.Feet(town.X, town.Y).Y - 0.01f, ItemKind.Store, towns.Count - 1, town.Id));
            foreach (var p in bridge.FarmPlots(town.Id))
            {
                if (!InView(Iso.Feet(p.X, p.Y))) continue;
                plots.Add(p);
                occupied.Add(p.Y * bridge.Map.Width + p.X);
                items.Add(new Item(Iso.ToWorld(p.X, p.Y).Y + GroundMarks.PlotSortOffset, ItemKind.Plot, plots.Count - 1, p.Y * 65536L + p.X));
            }
            foreach (var house in bridge.Houses(town.Id))
            {
                if (!InView(Iso.Feet(house.X, house.Y))) continue;
                houses.Add(house);
                occupied.Add(house.Y * bridge.Map.Width + house.X);
                items.Add(new Item(Iso.Feet(house.X, house.Y).Y - 0.01f, ItemKind.House, houses.Count - 1, house.Y * 65536L + house.X));
            }
        }

        for (int i = 0; i < marks.Fences.Count; i++)
            if (InView(marks.Fences[i].Mid))
                items.Add(new Item(marks.Fences[i].SortY, ItemKind.Fence, i, i));

        // Zoomed out, scenery comes from the baked layer, under everything drawn here. A tree from a Wood or Food node
        // would then cover baked trees standing in front of it, so scenery on a node's cell and the cells in front of it is
        // drawn again here, sorted, over the baked copy.
        if (farScenery.Visible)
        {
            nodeFront.Clear();
            int mw = bridge.Map.Width;
            foreach (var item in items)
                if (item.Kind == ItemKind.Resource)
                {
                    var n = nodes[item.Index];
                    nodeFront.Add(n.Y * mw + n.X); nodeFront.Add(n.Y * mw + n.X + 1);
                    nodeFront.Add((n.Y + 1) * mw + n.X); nodeFront.Add((n.Y + 1) * mw + n.X + 1);
                }
        }
        for (int i = 0; i < decor.Count; i++)
            if (InView(decor[i].Feet) && !occupied.Contains(decor[i].Cell) && (!farScenery.Visible || nodeFront.Contains(decor[i].Cell)))
                items.Add(new Item(decor[i].Feet.Y, ItemKind.Decor, i, i));

        foreach (var chunk in snapshot.Chunks)
            foreach (EntityRow row in chunk)
            {
                var feet = DrawnFeet(row);
                if (!InView(feet)) continue;
                rows.Add(row);
                items.Add(new Item(DepthOf(row), ItemKind.Creature, rows.Count - 1, row.Id.Value));
            }

        items.Sort((a, b) => a.Y != b.Y ? a.Y.CompareTo(b.Y) : a.Kind != b.Kind ? a.Kind.CompareTo(b.Kind) : a.Key.CompareTo(b.Key));
        foreach (var item in items)
            switch (item.Kind)
            {
                case ItemKind.Decor: DrawSeeThrough(decor[item.Index].Name, decor[item.Index].Feet); break;
                case ItemKind.Resource: DrawResource(nodes[item.Index]); break;
                case ItemKind.Plot: DrawPlot(plots[item.Index]); break;
                case ItemKind.Fence: DrawAtlas("fence", marks.Fences[item.Index].Mid + new Vector2(0, 7), marks.Fences[item.Index].Mirrored); break;
                case ItemKind.House: DrawHouse(houses[item.Index]); break;
                case ItemKind.Store: DrawSeeThrough("storehouse", Iso.ToWorld(towns[item.Index].X + 1, towns[item.Index].Y + 1)); break;
                case ItemKind.Creature: DrawCreature(rows[item.Index]); break;
            }
        DrawPeopleNames();
        DrawTownNames(); // on top of everything, readable at any zoom
    }

    // UX2: a building or tree under the mouse, or in front of the selected creature, turns thin so what is behind it shows.
    // Trees thin further than houses, because several often stand in a row.
    private const float ThinHouse = 0.28f, ThinTree = 0.1f, FadePerSecond = 6f;
    private readonly Dictionary<Vector2, float> thinned = []; // opacity by foot point, for what is not fully solid
    private Vector2 pointer;
    private (Vector2 Feet, float Depth)? hidden; // the selected creature

    /// <summary>Where the mouse points, in world pixels; tests set it.</summary>
    public Vector2? PointerOverride { get; set; }

    private void FindPointers()
    {
        // On a button or a panel the mouse points at that, not at the house behind it.
        pointer = PointerOverride ?? (GetViewport().GuiGetHoveredControl() is null ? GetGlobalMousePosition() : Vector2.Inf);
        hidden = observer?.SelectedRow() is { } row ? (DrawnFeet(row), DepthOf(row)) : null;
    }

    /// <summary>Whether something drawn from this sprite with its foot at a point should be thin now.</summary>
    public bool IsInTheWay(string name, Vector2 at)
    {
        var (region, anchor) = atlas[name];
        if (region.Size.Y < 30) return false; // bushes and stumps hide nobody
        var body = new Rect2(at - anchor, region.Size);
        float depth = IsBuilding(name) ? at.Y - Iso.TileH / 2 - 0.01f : at.Y; // buildings stand on their cell's front corner but sort at its centre
        return body.GrowIndividual(-region.Size.X * 0.1f, 0, -region.Size.X * 0.1f, 0).HasPoint(pointer)
            || (hidden is { } who && depth > who.Depth && body.Intersects(new Rect2(who.Feet - new Vector2(8, 20), new Vector2(16, 20))));
    }

    private static bool IsBuilding(string name) => name.StartsWith("house", System.StringComparison.Ordinal) || name.StartsWith("store", System.StringComparison.Ordinal); // asked for every tree: comparing by language is slow in Thai

    private void DrawSeeThrough(string name, Vector2 at)
    {
        float now = thinned.GetValueOrDefault(at, 1f);
        float next = Mathf.MoveToward(now, IsInTheWay(name, at) ? (IsBuilding(name) ? ThinHouse : ThinTree) : 1f, FadePerSecond * (float)GetProcessDeltaTime());
        if (next >= 1f) thinned.Remove(at); else thinned[at] = next;
        DrawAtlas(name, at, tint: new Color(1, 1, 1, next));
    }

    private void DrawAtlas(string name, Vector2 at, bool mirrored = false, Color? tint = null)
    {
        var (region, anchor) = atlas[name];
        if (!mirrored) // one draw call: scenery can mean hundreds per frame
        {
            DrawTextureRectRegion(iso, new Rect2(at - anchor, region.Size), region, tint ?? Colors.White);
            return;
        }
        DrawSetTransform(at, 0, new Vector2(-1, 1));
        DrawTextureRectRegion(iso, new Rect2(-anchor, region.Size), region, tint ?? Colors.White);
        DrawSetTransform(Vector2.Zero, 0, Vector2.One);
    }

    private static readonly string[] Trees = ["tree_a", "tree_b", "tree_c", "pine_a", "pine_b"];
    private static readonly Color ShadowColor = new(0.04f, 0.07f, 0.03f, 0.32f); // flat 2:1 ellipse, shifted lower right

    private void DrawResource(ResourceView n)
    {
        // Trees, stumps and berry bushes from Antigravity's 02b art at real size, the base on the cell centre. Never
        // mirrored: the art is lit from the upper left like everything else.
        string name = n.Kind == ResourceKind.Wood
            ? (n.Amount == 0 ? "stump" : Trees[CellHash(n.X, n.Y) % (uint)Trees.Length])
            : (n.Amount > 0 ? "berry_full" : "berry_bare");
        DrawSeeThrough(name, Iso.Feet(n.X, n.Y));
    }

    // Farm plots: bare farmland, then young, tall and ripe crop as it grows (harvestable from 3, of 10).
    private void DrawPlot((int X, int Y, int Crop) p)
    {
        var corner = Iso.ToWorld(p.X + 1, p.Y + 1);
        if (p.Crop <= 0) return; // bare soil: the ground shader paints the furrows (GroundMarks)
        DrawAtlas(p.Crop < 3 ? "crop_young" : p.Crop < 7 ? "crop_tall" : "crop_ripe", corner);
    }

    // A finished house is one of three styles (fixed per cell); a building site shows its stage of construction.
    private void DrawHouse(HouseView house)
    {
        var corner = Iso.ToWorld(house.X + 1, house.Y + 1);
        if (house.Built)
        {
            DrawSeeThrough((CellHash(house.X, house.Y) % 3) switch { 0 => "house_thatch", 1 => "house_slate", _ => "house_tile" }, corner);
            return;
        }
        float done = (float)house.Labour / Mathf.Max(1, house.LabourNeeded);
        DrawAtlas(done < 1 / 3f ? "site_1" : done < 2 / 3f ? "site_2" : "site_3", corner);
    }

    // UX1: a town is packed with houses and trees, so people awake carry their name overhead once the view is close;
    // it shows above whatever hides them. Names that would cover another are left out; the selected person's always shows.
    private const float NameZoom = 1.82f; // just over one wheel step below the opening zoom of 2: whatever step the way back in lands on, names show
    private const int NameSize = 13, NameOutline = 4;
    private static readonly Color NameColor = new("f4f1e4"), SelectedName = new("ffe066"), LabelOutline = new(0.05f, 0.05f, 0.08f);
    // Names by id, shaped once: a name never changes, and Godot remembers only a few dozen shaped strings itself, so with
    // more names than that on screen it shaped every one again each frame (10 ms for 75 names).
    private readonly Dictionary<long, TextLine> nameTags = [];
    private readonly List<Rect2> nameBoxes = [];

    private void DrawPeopleNames()
    {
        float zoom = GetViewport().GetCamera2D()?.Zoom.X ?? 1f;
        if (zoom < NameZoom) return;
        nameBoxes.Clear();
        foreach (var town in towns) // people's names keep clear of the town's
        {
            var at = TownNameAt(town, zoom);
            nameBoxes.Add(new Rect2(at - new Vector2(0, 18 / zoom), new Vector2(18 * 0.6f * (town.Name.Length + 5), 22) / zoom));
        }
        long selected = observer?.SelectedId ?? 0;
        foreach (var row in rows)
            if (row.Id.Value == selected && Names.IsPerson(row.VisualKey) && row.LifeState == LifeStates.Alive) DrawPersonName(row, zoom, true); // asleep too
        foreach (var row in rows)
            if (row.Id.Value != selected && ShownOnTop(row)) DrawPersonName(row, zoom, false);
    }

    private bool ShownOnTop(EntityRow row) => Names.IsPerson(row.VisualKey) && !Lying(row);

    private void DrawPersonName(EntityRow row, float zoom, bool selected)
    {
        if (DrawnBounds(row) is not { } body) return;
        if (!nameTags.TryGetValue(row.Id.Value, out var tag))
        {
            nameTags[row.Id.Value] = tag = new TextLine();
            tag.AddString(Names.Of(bridge, row.Id.Value), ThemeDB.FallbackFont, NameSize);
        }
        var extent = tag.GetSize() / zoom;
        // One height, whatever the frame: some are shorter, and the name would hop with every stroke of work.
        float top = Lying(row) ? body.Position.Y : DrawnFeet(row).Y - atlas[$"{SpeciesSprite(row)}_front_idle"].Anchor.Y;
        var box = new Rect2(body.GetCenter().X - extent.X / 2, top - 1 - extent.Y, extent);
        var outlined = box.GrowIndividual(NameOutline / zoom, 0, NameOutline / zoom, 0); // the outline is drawn outside the text
        foreach (var other in nameBoxes)
            if (other.Intersects(outlined))
            {
                if (!selected) return;
                float up = outlined.End.Y - other.Position.Y; // only town names are placed before the selected person's: stand above it
                box.Position -= new Vector2(0, up);
                outlined.Position -= new Vector2(0, up);
            }
        nameBoxes.Add(outlined);
        DrawSetTransform(box.Position, 0, Vector2.One / zoom);
        tag.DrawOutline(GetCanvasItem(), Vector2.Zero, NameOutline, LabelOutline);
        tag.Draw(GetCanvasItem(), Vector2.Zero, selected ? SelectedName : NameColor);
        DrawSetTransform(Vector2.Zero, 0, Vector2.One);
    }

    /// <summary>Text at its real screen size, whatever the zoom: small world-size text would be magnified into blocks.</summary>
    private void DrawLabel(Vector2 at, string text, int size, float scale, Color color)
    {
        var font = ThemeDB.FallbackFont;
        DrawSetTransform(at, 0, Vector2.One * scale);
        DrawStringOutline(font, Vector2.Zero, text, HorizontalAlignment.Left, -1, size, NameOutline, LabelOutline);
        DrawString(font, Vector2.Zero, text, HorizontalAlignment.Left, -1, size, color);
        DrawSetTransform(Vector2.Zero, 0, Vector2.One);
    }

    // Above the storehouse roof, and closer to it when zoomed in so far that the name would leave the screen.
    private Vector2 TownNameAt(SettlementView town, float zoom) =>
        Iso.Feet(town.X, town.Y) + new Vector2(-Iso.TileW / 2, Mathf.Max(-100, -(GetViewportRect().Size.Y / 2 - 74) / zoom));

    private void DrawTownNames()
    {
        float scale = 1f / Mathf.Max(0.05f, GetViewport().GetCamera2D()?.Zoom.X ?? 1f);
        foreach (var town in towns)
        {
            var faction = town.Faction == Faction.Human ? new Color("7fb0ff") : new Color("ff7a7a");
            string label = town.Abandoned ? $"{town.Name} (ร้าง)" : $"{town.Name} ({town.Population})";
            var at = TownNameAt(town, 1f / scale);
            DrawLabel(at, label, 18, scale, faction);
        }
    }

    // ---- Character animation (presentation only: reads rows, never changes the simulation) ----
    // Isometric sheets have two facings (front looks down-right, back looks up-right) and are mirrored for the other
    // two directions. Columns per species: idle, walk_0..3, then work/attack for people, graze/rest (sheep),
    // graze/alert (deer, rabbit), eat/attack (wolf); the dragon has idle, walk, attack.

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
        public Vector2 Cell;       // the cell the simulation has it on
        public Vector2 Pos, Goal;  // world px: where its feet are drawn, and where they are going
        public float Speed;        // px per second
        public bool Back, Mirrored;
        public bool Moved;         // took part of a step this frame
        public int Slot = -1;
        public bool Shared;        // the cell was full: its slot is someone else's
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
                    var cell = new Vector2(row.X, row.Y);
                    if (!motion.TryGetValue(row.Id.Value, out var m))
                        motion[row.Id.Value] = m = new Motion { Cell = cell, Mirrored = (row.Id.Value & 1) == 1 };
                    var step = Iso.ScreenStep(cell.X - m.Cell.X, cell.Y - m.Cell.Y);
                    if (step.Y != 0) m.Back = step.Y < 0;
                    if (step.X != 0) m.Mirrored = step.X < 0;
                    if (m.Cell != cell) (m.Slot, m.Shared) = (-1, false); // a new cell: choose a place again
                    m.Cell = cell;
                    m.SeenTick = snapshot.Tick;
                }
            AssignSlots(snapshot);
            SetGoals(snapshot);
            if (motion.Count > live + 64)
            {
                var gone = new List<long>();
                foreach (var (id, m) in motion) if (m.SeenTick != snapshot.Tick) gone.Add(id);
                foreach (var id in gone) { motion.Remove(id); nameTags.Remove(id); }
            }
        }
        foreach (var m in motion.Values)
        {
            var was = m.Pos;
            m.Pos = was.MoveToward(m.Goal, m.Speed * delta);
            m.Moved = m.Pos != was;
        }
    }

    // UX2: feet cross a cell in the time the simulation gives that species for one, at a steady pace. They used to dash over
    // and wait, which looked like floating. The pace is a little slow (StepSlack), so a walker is still arriving when the
    // next step comes and never stops in between.
    private const float StepSlack = 1.15f;

    private void SetGoals(WorldSnapshot snapshot)
    {
        float tick = 1f / (bridge.TicksPerSecond * Mathf.Max(1, bridge.Clock.Speed));
        foreach (var chunk in snapshot.Chunks)
            foreach (var row in chunk)
            {
                var m = motion[row.Id.Value];
                var goal = Iso.Feet(m.Cell.X, m.Cell.Y) + Slots[m.Slot];
                if (m.Speed == 0 || m.Pos.DistanceTo(goal) > 3 * Iso.TileW) m.Pos = goal; // new, or a load or long catch-up: no sliding across the map
                else if (m.Goal == goal) continue;
                int ticks = bridge.Species.TryGetValue(row.VisualKey, out var species) ? species.MoveTicksPerTile : 1;
                m.Goal = goal;
                m.Speed = Mathf.Max(1f, m.Pos.DistanceTo(goal)) / (ticks * tick * StepSlack);
            }
    }

    // UX1: creatures sharing a cell stand side by side. The simulation lets any number share one; drawn on one spot they
    // looked like a single odd animal. The first takes the centre and nobody who stays put is moved by a newcomer. No slot
    // is above the centre, so builders stay in front of their walls. Beyond seven on a cell, latecomers
    // share a place until one falls free.
    private static readonly Vector2[] Slots = [new(0, 0), new(-15, 1), new(15, 1), new(-8, 9), new(8, 9), new(-27, 0), new(27, 0)];
    public static int SlotCount => Slots.Length;
    private readonly Dictionary<Vector2, int> slotsTaken = []; // bit per slot, by cell

    private void AssignSlots(WorldSnapshot snapshot)
    {
        slotsTaken.Clear();
        foreach (var chunk in snapshot.Chunks)
            foreach (var row in chunk)
                if (motion[row.Id.Value] is { Slot: >= 0, Shared: false } m) slotsTaken[m.Cell] = slotsTaken.GetValueOrDefault(m.Cell) | 1 << m.Slot;
        foreach (var chunk in snapshot.Chunks)
            foreach (var row in chunk)
            {
                var m = motion[row.Id.Value];
                if (m.Slot >= 0 && !m.Shared) continue;
                int taken = slotsTaken.GetValueOrDefault(m.Cell), slot = 0;
                if (m.Slot >= 0 && (taken & 1 << m.Slot) == 0) slot = m.Slot; // whose place it was has left
                else if (m.Shared && InBed(row)) continue; // asleep: not moved for a better place
                else while (slot < Slots.Length && (taken & 1 << slot) != 0) slot++;
                if (slot < Slots.Length)
                {
                    (m.Slot, m.Shared) = (slot, false);
                    slotsTaken[m.Cell] = taken | 1 << slot;
                }
                else if (m.Slot < 0) (m.Slot, m.Shared) = ((int)(row.Id.Value % Slots.Length), true);
            }
    }

    /// <summary>Which standing place of its cell a creature has (-1: not drawn yet).</summary>
    public int SlotOf(long id) => motion.TryGetValue(id, out var m) ? m.Slot : -1;

    /// <summary>World pixel of a creature's feet where it is drawn now.</summary>
    public Vector2 DrawnFeet(EntityRow row) => motion.TryGetValue(row.Id.Value, out var m) ? m.Pos : Iso.Feet(row.X, row.Y);

    private static int Hash(long id) => (int)(((ulong)id * 2654435761UL >> 7) & 0x7fffffff);

    private string? SpeciesSprite(EntityRow row) => row.VisualKey switch
    {
        SpeciesCatalog.Human => row.LifeState == LifeStates.Alive && IsGuard(row) ? "guard" : "human",
        SpeciesCatalog.Demon => "demon",
        SpeciesCatalog.Sheep => "sheep",
        SpeciesCatalog.Deer => "deer",
        SpeciesCatalog.Rabbit => "rabbit",
        SpeciesCatalog.Wolf => "wolf",
        SpeciesCatalog.Dragon => "dragon",
        _ => null,
    };

    private string Column(EntityRow row, string species, bool moving)
    {
        float t = clock + (Hash(row.Id.Value) % 97) * 0.13f;
        var action = (ActionKind)row.Action;
        if (species == "dragon")
        {
            if (moving) return (int)(t * 6f) % 2 == 0 ? "walk" : "idle";
            return action is ActionKind.Hunt or ActionKind.Defend && (int)(t * 4f) % 2 == 0 ? "attack" : "idle";
        }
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
    private bool Lying(EntityRow row) => row.LifeState == LifeStates.Dead || InBed(row);

    private void DrawCreature(EntityRow row)
    {
        bool dead = row.LifeState == LifeStates.Dead;
        var feet = DrawnFeet(row);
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
        float turn = Lying(row) ? Mathf.Pi / 2 * (sprite.Mirrored ? -1 : 1) : 0;
        if (turn == 0) DrawShadowOn(this, feet, atlas[$"{SpeciesSprite(row)}_front_idle"].Region.Size.X * 0.55f); // one size, whatever the frame
        // Lying sprites pivot on the feet and settle so the body rests on the ground.
        var origin = turn == 0 ? feet : feet + new Vector2(0, -2);
        DrawSetTransform(origin, turn, new Vector2(sprite.Mirrored ? -sprite.Scale : sprite.Scale, sprite.Scale));
        DrawTextureRectRegion(sprite.Sheet, new Rect2(-sprite.Anchor, sprite.Region.Size), sprite.Region,
            dead ? new Color(0.78f, 0.76f, 0.8f) : Colors.White);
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
        // At high speed a whole step fits in one frame, so having moved counts as well as having some way to go.
        bool moving = !Lying(row) && m is not null && (m.Moved || m.Pos.DistanceSquaredTo(m.Goal) > 0.25f);
        bool mirrored = m is { Mirrored: true };
        if (m is { Slot: > 0 } && InBedAtHome(row)) mirrored = Slots[m.Slot].X > 0 != m.Slot <= 2; // the two beside the middle point outwards, clear of whoever lies there; the rest inwards, or they would stick out of the walls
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

    /// <summary>World rectangle of a creature's sprite where it is drawn now, standing or lying (null: not drawn as a sprite).
    /// Clicks are tested against this, so they hit what the player sees.</summary>
    public Rect2? DrawnBounds(EntityRow row)
    {
        if (SpriteOf(row) is not { } sprite) return null;
        var feet = DrawnFeet(row);
        var (size, anchor) = (sprite.Region.Size * sprite.Scale, sprite.Anchor * sprite.Scale);
        if (!Lying(row)) return new Rect2(feet - anchor, size);
        // Turned a quarter about the feet (DrawCreature): the head points right, or left when mirrored.
        return new Rect2(feet + new Vector2(sprite.Mirrored ? -anchor.Y : anchor.Y - size.Y, -2 - anchor.X), new Vector2(size.Y, size.X));
    }
}
