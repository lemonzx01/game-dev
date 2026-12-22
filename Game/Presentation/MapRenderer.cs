using System.Collections.Generic;
using System.Linq;
using FantasyWorld.Simulation;
using Game.Integration;
using Godot;

namespace Game.Presentation;

// Draws the bridge's most recent real WorldSnapshot in the isometric view (ADR A018, projection in Iso.cs) with the
// isometric atlas (Assets/Art/iso, cut by tools/art/import_iso_art.py at true size, Iso.ArtPixel). Terrain is an
// isometric TileMapLayer rebuilt once per map revision; houses, farm plots, resources and creatures are drawn from
// simulation read models each frame, culled to the view and sorted back to front. It never invents entities,
// positions, stock or outcomes that are not in the simulation.
public partial class MapRenderer : Node2D
{
    [Export] public NodePath BridgePath = "../SimulationBridge";
    [Export] public Color PlaceholderColor = new(0.9f, 0.85f, 0.2f);
    [Export] public NodePath ObserverPath = "../Observer";
    [Export] public float StartZoom = Iso.TownZoom; // shows a whole town and its people

    /// <summary>One sprite as drawn: its sheet and region, the region pixel placed on the anchor point, facing and scale.
    /// Turned: a standing frame laid on its side, for the kinds that have no lying picture. Name is the atlas sprite. Used by
    /// the acceptance tests to prove what is drawn.</summary>
    public readonly record struct DrawnSprite(Texture2D Sheet, Rect2 Region, Vector2 Anchor, bool Mirrored, float Scale, string Name, bool Turned = false);

    // Drawn surfaces in Assets/Art/iso/iso_ground.png, top to bottom (tools/art/import_iso_art.py SURFACES, terrain.gdshader).
    private const int Surfaces = 7;

    private SimulationBridge bridge = null!;
    private ObserverController? observer;
    private Texture2D iso = null!;
    private readonly Dictionary<string, (Rect2 Region, Vector2 Anchor)> atlas = [];
    private readonly Dictionary<string, float> shadowRadius = []; // by look, in world units: takes in all its feet
    private TileMapLayer ground = null!;
    private int builtRevision = -1;
    private bool cameraPlaced;
    private IReadOnlyList<ResourceView> nodes = [];
    private long nodesTick = -1;

    public int BuiltRevision => builtRevision;

    // The sizes of a tree (oak_0 is the smallest) and the house styles: whatever the atlas has.
    private string[] oaks = [], pines = [], houseStyles = [];
    private string[] Series(string prefix)
    {
        var names = new List<string>();
        foreach (var name in atlas.Keys)
            if (name.StartsWith(prefix, System.StringComparison.Ordinal) && !name[prefix.Length..].Contains('_')) names.Add(name);
        names.Sort(System.StringComparer.Ordinal);
        return [.. names];
    }

    /// <summary>Names of every sprite in the atlas (acceptance).</summary>
    public IEnumerable<string> SpriteNames => atlas.Keys;

    /// <summary>World rectangle of an atlas sprite with its anchor on a point.</summary>
    private Rect2 Placed(string name, Vector2 at)
    {
        var (region, anchor) = atlas[name];
        return new Rect2(at - anchor * Iso.ArtPixel, region.Size * Iso.ArtPixel);
    }

    private float WidthOf(string name) => atlas[name].Region.Size.X * Iso.ArtPixel;

    public override void _Ready()
    {
        bridge = GetNode<SimulationBridge>(BridgePath);
        observer = GetNodeOrNull<ObserverController>(ObserverPath);
        iso = GD.Load<Texture2D>("res://Assets/Art/iso/iso_atlas.png");
        var data = GD.Load<Json>("res://Assets/Art/iso/iso_atlas.json").Data.AsGodotDictionary();
        foreach (var (look, radius) in data["shadows"].AsGodotDictionary()) shadowRadius[look.AsString()] = radius.AsSingle() * Iso.ArtPixel;
        var sprites = data["sprites"].AsGodotDictionary();
        foreach (var (name, value) in sprites)
        {
            var s = value.AsGodotDictionary();
            atlas[name.AsString()] = (new Rect2(s["x"].AsInt32(), s["y"].AsInt32(), s["w"].AsInt32(), s["h"].AsInt32()),
                new Vector2(s["ax"].AsInt32(), s["ay"].AsInt32()));
        }
        oaks = Series("oak_");
        pines = Series("pine_");
        houseStyles = Series("house_");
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
            // One of the wheel's own steps, or every step after a stop there would miss the zooms at which art is sharp.
            control.MinZoom = StartZoom * Mathf.Pow(2, Mathf.Floor(4 * Mathf.Log(control.MinZoom / StartZoom) / Mathf.Log(2) + 0.001f) / 4);
        }
    }

    private static TileMapLayer MakeGround()
    {
        // Every cell is the same blank diamond: the shader paints them (BakeFields).
        const int W = (int)Iso.TileW, H = (int)Iso.TileH;
        var blank = Image.CreateEmpty(W, H, false, Image.Format.Rgba8);
        for (int y = 0; y < H; y++)
        {
            int half = 2 * (y < H / 2 ? y + 1 : H - y); // rows of 4, 8 ... 64, 64 ... 4: neighbouring diamonds meet without a gap
            blank.FillRect(new Rect2I(W / 2 - half, y, 2 * half, 1), Colors.White);
        }
        var source = new TileSetAtlasSource { Texture = ImageTexture.CreateFromImage(blank), TextureRegionSize = new Vector2I(W, H) };
        source.CreateTile(Vector2I.Zero);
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

    // Rebuilds the ground (start, God terrain edits, load).
    private void BuildTerrain()
    {
        var map = bridge.Map;
        if (ground.GetUsedRect().Size != new Vector2I(map.Width, map.Height))
        {
            ground.Clear();
            for (int y = 0; y < map.Height; y++)
                for (int x = 0; x < map.Width; x++) ground.SetCell(new Vector2I(x, y), 0, Vector2I.Zero);
        }
        BakeFields(map);
        UpdateMarks(force: true);
        builtRevision = bridge.MapRevision;
    }

    // ---- Scenery (presentation only) ----
    // Forest cells get two or three trees, mountains the odd boulder, shores reeds, so woods read as woods from far away.
    // These are scenery for the terrain itself, not harvestable resources: Wood nodes from the simulation are still drawn
    // on their cell centre (DrawResource), and scenery keeps clear of the centre so the two never stand in one spot.
    private readonly List<Scenery> decor = [];
    private readonly HashSet<int> townWoods = []; // cells within a town's reach: no giant trees there (SizeClass)
    private readonly record struct Scenery(Vector2 Feet, string Kind, int Cell, uint Hash) { public string Name { get; init; } = Kind; } // Name: as dressed for the season
    private readonly HashSet<int> occupied = []; // house and plot cells in view this frame: no scenery on them
    private readonly HashSet<int> plantCells = []; // cells with the tree, stump or bush of a resource node in the middle
    private const int TownClearing = 3;          // cells around a town centre kept free of scenery (fields, houses)

    // ---- Ground marks (GroundMarks: soil, fences, paths, yards), rebuilt when towns, houses or plots change ----
    private readonly GroundMarks marks = new();
    private ImageTexture? marksTexture;
    private long marksSignature = long.MinValue;
    private readonly List<TownMarks> townMarks = [];
    private readonly HashSet<int> homes = []; // cells with a finished house
    private readonly HashSet<int> buildings = []; // cells with a house, finished or not, or a storehouse
    public GroundMarks Marks => marks;

    private void UpdateMarks(bool force)
    {
        long signature = 17;
        townMarks.Clear();
        homes.Clear();
        buildings.Clear();
        foreach (var town in bridge.Settlements())
        {
            buildings.Add(town.Y * bridge.Map.Width + town.X);
            var houseCells = new List<Vector2I>();
            foreach (var house in bridge.Houses(town.Id))
            {
                houseCells.Add(new Vector2I(house.X, house.Y));
                buildings.Add(house.Y * bridge.Map.Width + house.X);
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
    private const float NearZoom = 0.5f; // between two wheel steps: 0.56 and 0.47
    private Node2D shadowLayer = null!, farScenery = null!;
    private Texture2D shadow = null!;
    public bool SceneryBaked => farScenery.Visible;

    private static ImageTexture MakeShadow()
    {
        const int W = 128, H = W / 2;
        var image = Image.CreateEmpty(W, H, false, Image.Format.Rgba8);
        for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                float dx = (x + 0.5f) * 2 / W - 1, dy = (y + 0.5f) * 2 / H - 1;
                image.SetPixel(x, y, dx * dx + dy * dy <= 1 ? ShadowColor : ShadowColor with { A = 0 });
            }
        image.GenerateMipmaps();
        return ImageTexture.CreateFromImage(image);
    }

    private void DrawSceneryShadows()
    {
        foreach (var d in decor)
            if (d.Kind != "reeds") DrawShadowOn(shadowLayer, d.Feet, ShadowUnder(d.Kind));
    }

    private void DrawFarScenery()
    {
        // Trees and bushes of resource nodes stand among the scenery, so all are drawn in one order, back to front.
        var plants = new List<(Vector2 Feet, string Name)>();
        foreach (var n in nodes)
            if (n.Kind is ResourceKind.Food or ResourceKind.Wood) plants.Add((Iso.Feet(n.X, n.Y), ResourceSprite(n)));
        plants.Sort((a, b) => a.Feet.Y != b.Feet.Y ? a.Feet.Y.CompareTo(b.Feet.Y) : a.Feet.X.CompareTo(b.Feet.X));
        foreach (var (feet, name) in plants)
            if (name != "stump") DrawShadowOn(farScenery, feet, ShadowUnder(name));
        int next = 0;
        void Draw(string name, Vector2 feet) => farScenery.DrawTextureRectRegion(iso, Placed(name, feet), atlas[name].Region);
        foreach (var d in decor)
        {
            for (; next < plants.Count && plants[next].Feet.Y <= d.Feet.Y; next++) Draw(plants[next].Name, plants[next].Feet);
            Draw(d.Name, d.Feet);
        }
        for (; next < plants.Count; next++) Draw(plants[next].Name, plants[next].Feet);
    }

    // Felled, grown again, picked or changed with the season: the baked layer shows it at the next tick.
    private int plantsDrawn;

    private void RefreshNodes()
    {
        if (nodesTick == bridge.Snapshot.Tick) return;
        nodesTick = bridge.Snapshot.Tick;
        nodes = bridge.ResourceNodes();
        plantCells.Clear();
        foreach (var n in nodes)
            if (n.Kind is ResourceKind.Food or ResourceKind.Wood) plantCells.Add(n.Y * bridge.Map.Width + n.X);
        if (!farScenery.Visible) return;
        var now = new System.HashCode();
        foreach (var n in nodes)
            if (n.Kind is ResourceKind.Food or ResourceKind.Wood) now.Add(ResourceSprite(n));
        if (now.ToHashCode() == plantsDrawn) return;
        plantsDrawn = now.ToHashCode();
        farScenery.QueueRedraw();
    }

    // A tree's shadow is narrower than its crown; what is low has one as wide as itself.
    private float ShadowUnder(string name) => WidthOf(name) * (name.StartsWith("oak") || name.StartsWith("pine") ? 0.36f : 0.5f);

    // Right under what casts it, with nothing between the feet and the shadow: moved aside, as it once was, it makes people
    // and animals look as if they float (owner, 2026-12-22).
    private void DrawShadowOn(CanvasItem canvas, Vector2 middle, float radius) => canvas.DrawTextureRect(shadow, ShadowRect(middle, radius), false);

    private static Rect2 ShadowRect(Vector2 middle, float radius) => new(middle - new Vector2(radius, radius / 2), new Vector2(radius * 2, radius));

    // A building's shadow falls from the foot of its right wall, away from the light, the further the taller it is. It is
    // drawn just after the building, so that it falls on the crops beside it too.
    private readonly Vector2[] cast = new Vector2[4];

    private void DrawBuildingShadow(int x, int y, string name)
    {
        const float Wall = 0.955f;
        float reach = Mathf.Max(0, atlas[name].Region.Size.Y - 80) * 0.0026f; // in cells; 80: about how deep the ground plan is
        cast[0] = Iso.ToWorld(x + Wall, y + Wall); cast[1] = Iso.ToWorld(x + Wall + reach, y + Wall - reach * 0.4f);
        cast[2] = Iso.ToWorld(x + Wall + reach, y + 1 - Wall - reach * 0.4f); cast[3] = Iso.ToWorld(x + Wall, y + 1 - Wall);
        float dark = DayNightTint.LampStrength((float)bridge.Snapshot.Time.TickOfDay / bridge.TicksPerDay); // no sun, no shadow
        if (dark < 1) DrawColoredPolygon(cast, ShadowColor with { A = ShadowColor.A * (1 - dark) });
    }

    private void PlaceDecor(MapView map)
    {
        decor.Clear();
        townWoods.Clear();
        var settled = bridge.Settlements(); // towns appear on the first tick; UpdateMarks runs this again then
        for (int y = 0; y < map.Height; y++)
            for (int x = 0; x < map.Width; x++)
            {
                var kind = map.At(x, y);
                uint h = CellHash(x + 911, y + 37);
                int cell = y * map.Width + x;
                bool clearing = false;
                foreach (var town in settled)
                {
                    int away = Mathf.Max(Mathf.Abs(town.X - x), Mathf.Abs(town.Y - y));
                    clearing |= away <= TownClearing;
                    if (away <= town.Radius) townWoods.Add(cell);
                }
                if (clearing || marks.PathCells.Contains(cell) || marks.FieldCells.Contains(cell)) continue;
                if (kind == Terrain.Forest)
                {
                    int count = 2 + (int)(h % 2);
                    for (int k = 0; k < count; k++)
                    {
                        uint r = CellHash(x * 4 + k + 1, y * 7 + 3);
                        var off = new Vector2((r & 255) / 255f - 0.5f, ((r >> 8) & 255) / 255f - 0.5f) * 0.9f;
                        if (Mathf.Abs(off.X) < 0.22f && Mathf.Abs(off.Y) < 0.22f) off = off.Normalized() * 0.32f; // keep the centre free
                        var kinds = (r >> 16) % 10 < 7 ? oaks : pines;
                        decor.Add(new Scenery(Iso.ToWorld(x + 0.5f + off.X, y + 0.5f + off.Y), kinds[SizeClass(r >> 20, kinds.Length, cell)], cell, r));
                    }
                }
                else if (kind == Terrain.Mountain && h % 4 == 0)
                    decor.Add(new Scenery(Iso.ToWorld(x + 0.3f + (h >> 8) % 5 * 0.1f, y + 0.3f + (h >> 12) % 5 * 0.1f), "boulders", cell, h));
                else if (kind == Terrain.Grass && h % 3 == 0 && Touches(map, x, y, t => t == Terrain.Water))
                    decor.Add(new Scenery(Iso.ToWorld(x + 0.25f + (h >> 8) % 6 * 0.1f, y + 0.25f + (h >> 12) % 6 * 0.1f), "reeds", cell, h));
            }
        decor.Sort((a, b) => a.Feet.Y != b.Feet.Y ? a.Feet.Y.CompareTo(b.Feet.Y) : a.Feet.X.CompareTo(b.Feet.X)); // back to front
        shadowLayer.QueueRedraw();
        DressForSeason(force: true);
    }

    // ---- Seasons ----
    // The look of the year follows the simulation's calendar. Oaks turn one by one, each by its own hash, over the first
    // days of autumn, stand bare from early winter and are green again in spring; pines and the ground carry snow in winter.
    // Nothing in the simulation depends on it.
    private static readonly string[] AutumnTones = ["orange", "red", "yellow"];
    private const float TurnShare = 0.4f; // of a season, until the last tree has turned
    private long dressedFor = -1, snowTick = -1;

    private void DressForSeason(bool force)
    {
        var time = bridge.Snapshot.Time;
        if (force || time.Tick != snowTick) (ground.Material as ShaderMaterial)?.SetShaderParameter("snow_cover", SnowCover());
        snowTick = time.Tick;
        long moment = time.Tick / (bridge.TicksPerDay / 8);
        if (!force && moment == dressedFor) return;
        dressedFor = moment;
        bool changed = force;
        for (int i = 0; i < decor.Count; i++)
        {
            string name = InSeason(decor[i].Kind, decor[i].Hash);
            if (name == decor[i].Name) continue;
            decor[i] = decor[i] with { Name = name };
            changed = true;
        }
        if (changed) farScenery.QueueRedraw();
    }

    /// <summary>How far the season has come, from 0 to 1.</summary>
    private float SeasonShare() => (bridge.Snapshot.Time.DayOfSeason + (float)bridge.Snapshot.Time.TickOfDay / bridge.TicksPerDay) / bridge.DaysPerSeason;

    /// <summary>Share of the open ground under snow: it settles in the first days of winter and melts in the last.</summary>
    private float SnowCover()
    {
        if (bridge.Snapshot.Time.Season != Season.Winter) return 0;
        float share = SeasonShare();
        return Mathf.Min(1, Mathf.Min(share, 1 - share) * 5);
    }

    private string InSeason(string kind, uint hash)
    {
        bool oak = kind.StartsWith("oak_", System.StringComparison.Ordinal);
        if (!oak && !kind.StartsWith("pine_", System.StringComparison.Ordinal)) return kind;
        var season = bridge.Snapshot.Time.Season;
        bool turned = SeasonShare() >= hash % 1000 / 1000f * TurnShare; // until it has, a tree looks as it did last season
        if (season == Season.Winter && turned) return $"{kind}_winter";
        if (oak && (season == Season.Winter || (season == Season.Autumn && turned))) return $"{kind}_autumn_{AutumnTones[(hash >> 10) % 3]}";
        return kind;
    }

    // A wood has saplings, young and grown trees and a few giants (owner, 2026-12-09: sizes as in the real world). None of
    // the giants stand in a town's own wood, where they would hide the houses behind them: they were felled long ago.
    private int SizeClass(uint r, int sizes, int cell)
    {
        int share = (int)(r % 100);
        if (townWoods.Contains(cell)) sizes--;
        return Mathf.Min(sizes - 1, share < 26 ? 0 : share < 62 ? 1 : share < 90 ? 2 : 3);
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
        if (ground.Material is not ShaderMaterial material)
        {
            material = new ShaderMaterial { Shader = GD.Load<Shader>("res://Presentation/Shaders/terrain.gdshader") };
            material.SetShaderParameter("tiles", LoadSurfaces());
        }
        material.SetShaderParameter("fields", fieldTexture);
        material.SetShaderParameter("map_size", new Vector2(w, h));
        ground.Material = material;
    }

    private static Texture2DArray LoadSurfaces()
    {
        using var sheet = GD.Load<Texture2D>("res://Assets/Art/iso/iso_ground.png").GetImage();
        var size = new Vector2I(sheet.GetWidth(), sheet.GetHeight() / Surfaces);
        var layers = new Godot.Collections.Array<Image>();
        for (int i = 0; i < Surfaces; i++)
        {
            var layer = sheet.GetRegion(new Rect2I(new Vector2I(0, i * size.Y), size));
            layer.GenerateMipmaps();
            layers.Add(layer);
        }
        var array = new Texture2DArray();
        array.CreateFromImages(layers);
        return array;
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
        looks.Clear();
        acts.Clear();
        bodies.Clear();
        nameTags.Clear();
        historyCursor = 0;
        motionTick = nodesTick = -1;
    }

    public override void _Process(double delta)
    {
        ForgetOldWorld();
        if (builtRevision != bridge.MapRevision) BuildTerrain();
        else UpdateMarks(force: false);
        float zoom = GetViewport().GetCamera2D()?.Zoom.X ?? 1f;
        if (farScenery.Visible != zoom < NearZoom) (farScenery.Visible, nodesTick) = (zoom < NearZoom, -1);
        RefreshNodes();
        DressForSeason(force: false);
        // Drawn pixels stay hard-edged from one screen pixel each upwards; below that several share one and are averaged. Down
        // to two by two the plain picture still does that, and sharper than its mipmaps.
        float art = zoom * Iso.ArtPixel;
        TextureFilter = art >= 0.999f ? TextureFilterEnum.Nearest : art >= 0.499f ? TextureFilterEnum.Linear : TextureFilterEnum.LinearWithMipmaps;
        foreach (var e in bridge.EventsThisFrame)
            if (e.Kind is EventKinds.Shot or EventKinds.EntityAte or EventKinds.EntityDrank or EventKinds.Harvested or EventKinds.Gathered) acts[e.Actor] = (e.Tick, e.Kind);
        UpdateMotion((float)delta);
        FaceTheirFoes();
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
    // centre. They fill the cell, so whoever the simulation has on it stands in front of the walls (Doorsteps): builders
    // on the site's own cell, the homeless at the town centre. Whoever sleeps in a finished house, or crosses a building on
    // the way, is indoors, behind it (DepthOf). Plots are low and sort at their back corner, so anyone on or next to a plot
    // stands on top of it. Ties break by kind, then by a fixed key (creature id), so overlapping sprites never swap order
    // from frame to frame.
    private enum ItemKind : byte { Decor, Resource, Plot, Fence, House, Store, HouseShade, StoreShade, Body, Creature }
    private readonly record struct Item(float Y, ItemKind Kind, int Index, long Key);

    private readonly List<Item> items = [];
    private readonly List<EntityRow> rows = [];
    private readonly List<(int X, int Y, int Crop)> plots = [];
    private readonly List<(HouseView House, bool Ruin)> houses = [];
    private readonly List<SettlementView> towns = [];
    private Rect2 view;

    private bool InView(Vector2 at) => view.HasPoint(at);

    /// <summary>The line a creature is sorted by: its feet, or just behind the building it is in.</summary>
    public float DepthOf(EntityRow row)
    {
        if (InBedAtHome(row)) return HomeDepth(row.X, row.Y);
        var feet = DrawnFeet(row);
        return IndoorsAt(row) is { } cell ? HomeDepth(cell.X, cell.Y) : feet.Y;
    }

    private float DepthOf(Body b) => homes.Contains(b.Cell) ? HomeDepth(b.X, b.Y) : b.At.Y;

    /// <summary>The cell of the building a creature is walking through (null: none); the dragon is too big for any.</summary>
    public Vector2I? IndoorsAt(EntityRow row) =>
        row.VisualKey != SpeciesCatalog.Dragon && motion.TryGetValue(row.Id.Value, out var m) && m.Indoors ? BuildingAt(m.Pos) : null;

    private const float Walls = 0.92f; // how far a building reaches from the middle of its cell to the edge

    /// <summary>The cell of the building whose walls stand around a world point (null: open ground).</summary>
    public Vector2I? BuildingAt(Vector2 at)
    {
        var cell = Iso.CellAt(at);
        var off = (at - Iso.Feet(cell.X, cell.Y)).Abs();
        return off.X / (Iso.TileW / 2) + off.Y / (Iso.TileH / 2) < Walls && buildings.Contains(cell.Y * bridge.Map.Width + cell.X) ? cell : null;
    }

    // Whoever walks through a building stays indoors until out of it again. Whoever goes from one place in front of it (or
    // beside it) to another would cut its front corner, and walks along the foot of the walls instead.
    private void MeetWalls(Motion m, Vector2 was)
    {
        if (BuildingAt(m.Pos) is not { } cell) { m.Indoors = false; return; }
        if (m.Indoors) return;
        var middle = Iso.Feet(cell.X, cell.Y);
        bool before = m.From.Y > middle.Y - 1 && m.Goal.Y > middle.Y - 1;
        if (!before || BuildingAt(was) is not null) m.Indoors = true; // or the building has just been begun around it
        else m.Pos.Y = middle.Y + (Walls + 0.001f - Mathf.Abs(m.Pos.X - middle.X) / (Iso.TileW / 2)) * (Iso.TileH / 2);
    }

    private static float HomeDepth(int x, int y) => Iso.Feet(x, y).Y - 0.02f;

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
        items.Clear(); rows.Clear(); plots.Clear(); houses.Clear(); towns.Clear(); occupied.Clear(); standing.Clear();

        for (int i = 0; i < nodes.Count && !farScenery.Visible; i++)
            if (nodes[i].Kind is ResourceKind.Food or ResourceKind.Wood && InView(Iso.Feet(nodes[i].X, nodes[i].Y)))
                items.Add(new Item(Iso.Feet(nodes[i].X, nodes[i].Y).Y, ItemKind.Resource, i, nodes[i].Y * 65536L + nodes[i].X));
        // Shadows under standing trees and berry bushes (scenery shadows are in SceneryShadows).
        foreach (var item in items)
            if (nodes[item.Index].Kind == ResourceKind.Food || nodes[item.Index].Amount > 0)
                DrawShadowOn(this, Iso.Feet(nodes[item.Index].X, nodes[item.Index].Y), ShadowUnder(ResourceSprite(nodes[item.Index])));

        foreach (var town in bridge.Settlements())
        {
            towns.Add(town);
            if (InView(Iso.Feet(town.X, town.Y)))
            {
                items.Add(new Item(Iso.Feet(town.X, town.Y).Y - 0.01f, ItemKind.Store, towns.Count - 1, town.Id));
                items.Add(new Item(Iso.Feet(town.X, town.Y).Y + 0.01f, ItemKind.StoreShade, towns.Count - 1, town.Id));
            }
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
                houses.Add((house, town.Abandoned));
                occupied.Add(house.Y * bridge.Map.Width + house.X);
                items.Add(new Item(Iso.Feet(house.X, house.Y).Y - 0.01f, ItemKind.House, houses.Count - 1, house.Y * 65536L + house.X));
                items.Add(new Item(Iso.Feet(house.X, house.Y).Y + 0.01f, ItemKind.HouseShade, houses.Count - 1, house.Y * 65536L + house.X));
            }
        }

        for (int i = 0; i < marks.Fences.Count; i++)
            if (InView(marks.Fences[i].Mid))
                items.Add(new Item(marks.Fences[i].SortY, ItemKind.Fence, i, i));

        // Zoomed out, trees and other scenery come from the baked layer, under everything drawn here.
        for (int i = 0; i < decor.Count && !farScenery.Visible; i++)
            if (InView(decor[i].Feet) && !occupied.Contains(decor[i].Cell))
                items.Add(new Item(decor[i].Feet.Y, ItemKind.Decor, i, i));

        for (int i = 0; i < bodies.Count; i++)
            if (InView(bodies[i].At))
                items.Add(new Item(DepthOf(bodies[i]), ItemKind.Body, i, bodies[i].Id));

        foreach (var chunk in snapshot.Chunks)
            foreach (EntityRow row in chunk)
            {
                if (row.LifeState == LifeStates.Dead) continue; // one of the bodies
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
                case ItemKind.Fence: DrawAtlas("fence", marks.Fences[item.Index].Mid, marks.Fences[item.Index].Mirrored); break;
                case ItemKind.House: DrawHouse(houses[item.Index].House, HouseSprite(houses[item.Index])); break;
                case ItemKind.HouseShade: DrawBuildingShadow(houses[item.Index].House.X, houses[item.Index].House.Y, HouseSprite(houses[item.Index])); break;
                case ItemKind.Store: DrawSeeThrough(StoreSprite(towns[item.Index]), Iso.ToWorld(towns[item.Index].X + 1, towns[item.Index].Y + 1)); break;
                case ItemKind.StoreShade: DrawBuildingShadow(towns[item.Index].X, towns[item.Index].Y, StoreSprite(towns[item.Index])); break;
                case ItemKind.Body: DrawBody(bodies[item.Index]); break;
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
        if (hidden is null && observer is { SelectedId: not 0 })
            foreach (var b in bodies)
                if (b.Id == observer.SelectedId && BodySprite(b) is not null) hidden = (b.At, DepthOf(b));
    }

    /// <summary>Whether something drawn from this sprite with its foot at a point should be thin now.</summary>
    public bool IsInTheWay(string name, Vector2 at)
    {
        var body = Placed(name, at);
        if (body.Size.Y < 30) return false; // bushes, saplings and stumps hide nobody
        float depth = IsBuilding(name) ? at.Y - Iso.TileH / 2 - 0.01f : at.Y; // buildings stand on their cell's front corner but sort at its centre
        return body.GrowIndividual(-body.Size.X * 0.1f, 0, -body.Size.X * 0.1f, 0).HasPoint(pointer)
            || (hidden is { } who && depth > who.Depth && body.Intersects(new Rect2(who.Feet - new Vector2(8, 20), new Vector2(16, 20))));
    }

    private static bool IsBuilding(string name) => name.StartsWith("house", System.StringComparison.Ordinal) || name.StartsWith("store", System.StringComparison.Ordinal) || name.StartsWith("ruin", System.StringComparison.Ordinal); // asked for every tree: comparing by language is slow in Thai

    private void DrawSeeThrough(string name, Vector2 at)
    {
        float now = thinned.GetValueOrDefault(at, 1f);
        float next = Mathf.MoveToward(now, IsInTheWay(name, at) ? (IsBuilding(name) ? ThinHouse : ThinTree) : 1f, FadePerSecond * (float)GetProcessDeltaTime());
        if (next >= 1f) thinned.Remove(at); else thinned[at] = next;
        DrawAtlas(name, at, tint: new Color(1, 1, 1, next));
    }

    private void DrawAtlas(string name, Vector2 at, bool mirrored = false, Color? tint = null)
    {
        var region = atlas[name].Region;
        if (!mirrored) // one draw call: scenery can mean hundreds per frame
        {
            DrawTextureRectRegion(iso, Placed(name, at), region, tint ?? Colors.White);
            return;
        }
        DrawSetTransform(at, 0, new Vector2(-1, 1));
        DrawTextureRectRegion(iso, Placed(name, Vector2.Zero), region, tint ?? Colors.White);
        DrawSetTransform(Vector2.Zero, 0, Vector2.One);
    }

    private static readonly Color ShadowColor = new(0.04f, 0.07f, 0.03f, 0.32f); // of a flat 2:1 ellipse

    // Trees worth felling (never a sapling), stumps and berry bushes, the base on the cell centre. Never mirrored: the art is
    // lit from the upper left like everything else.
    private void DrawResource(ResourceView n) => DrawSeeThrough(ResourceSprite(n), Iso.Feet(n.X, n.Y));

    private string ResourceSprite(ResourceView n)
    {
        if (n.Kind != ResourceKind.Wood)
            return n.Amount > 0 ? "berry_full" : bridge.Snapshot.Time.Season switch { Season.Autumn => "berry_autumn", Season.Winter => "berry_winter", _ => "berry_bare" };
        if (n.Amount == 0) return "stump";
        uint r = CellHash(n.X, n.Y);
        var kinds = r % 5 < 3 ? oaks : pines;
        return InSeason(kinds[Mathf.Max(1, SizeClass(r >> 8, kinds.Length, n.Y * bridge.Map.Width + n.X))], r >> 4);
    }

    // Farm plots: bare farmland, then young, tall and ripe crop as it grows (harvestable from 3, of 10).
    private void DrawPlot((int X, int Y, int Crop) p)
    {
        var corner = Iso.ToWorld(p.X + 1, p.Y + 1);
        if (p.Crop <= 0) return; // bare soil: the ground shader paints the furrows (GroundMarks)
        string crop = p.Crop < 3 ? "crop_young" : p.Crop < 7 ? "crop_tall" : "crop_ripe";
        if (p.Crop >= 3) standing[p.Y * bridge.Map.Width + p.X] = crop;
        DrawAtlas(crop, corner);
    }

    // A finished house has one of the atlas's styles (fixed per cell) and is a ruin once the town is abandoned; a building
    // site shows its stage of construction.
    private void DrawHouse(HouseView house, string sprite)
    {
        var corner = Iso.ToWorld(house.X + 1, house.Y + 1);
        if (house.Built) DrawSeeThrough(sprite, corner);
        else DrawAtlas(sprite, corner);
    }

    private string HouseSprite((HouseView House, bool Ruin) h)
    {
        if (h.House.Built)
        {
            string style = houseStyles[CellHash(h.House.X, h.House.Y) % (uint)houseStyles.Length];
            return h.Ruin ? "ruin_" + style["house_".Length..] : style;
        }
        float done = (float)h.House.Labour / Mathf.Max(1, h.House.LabourNeeded);
        return done < 1 / 3f ? "site_1" : done < 2 / 3f ? "site_2" : "site_3";
    }

    private static string StoreSprite(SettlementView town) => town.Abandoned ? "ruin_store" : "storehouse";

    // UX1: a town is packed with houses and trees, so people awake carry their name overhead once the view is close;
    // it shows above whatever hides them. Names that would cover another are left out; the selected person's always shows.
    private const float NameZoom = 1.8f; // just over one wheel step below the opening zoom: whatever step the way back in lands on, names show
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
        float top = Lying(row) ? body.Position.Y : Placed($"{LookOf(row)}_front_idle", DrawnFeet(row)).Position.Y;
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
    // two directions. Every look has idle and walk_0..3 (the dragon only idle), then: work/attack (human, demon),
    // alert/attack (guard), aim/shoot (archer) and reload (crossbow), graze/rest (sheep, lamb), graze/alert (deer, fawn,
    // rabbit, kit), eat/attack (wolf, tamewolf, pup). Lying: {look}_sleep, _dead, _eaten, _bones, where drawn.

    // Which sprite set a creature wears: its species, young or grown, a guard's weapon, a tamed wolf's collar. None of that is
    // on the snapshot row, so it is read from the details at most every LookTicks per creature.
    private const int LookTicks = 20;
    private readonly Dictionary<long, (long Tick, string? Look)> looks = [];

    private string? LookOf(EntityRow row)
    {
        long id = row.Id.Value, now = bridge.Snapshot.Tick;
        bool known = looks.TryGetValue(id, out var last);
        if (known && (row.LifeState == LifeStates.Dead || (now - last.Tick < LookTicks && now >= last.Tick))) return last.Look;
        string? look = ReadLook(id, row.VisualKey);
        looks[id] = (known ? now : now - Hash(id) % LookTicks, look); // first reads are spread out, so later ones are too
        return look;
    }

    private string? ReadLook(long id, int species)
    {
        var d = bridge.Details(id);
        bool young = d is not null && bridge.Species.TryGetValue(species, out var def) && d.Age < def.MaturityTicks; // the dead have no Stage
        return species switch
        {
            SpeciesCatalog.Human when young => "child",
            SpeciesCatalog.Human => d is not { Job: Job.Guard } ? "human" : d.Weapon switch { Weapon.Bow => "archer", Weapon.Crossbow => "crossbow", _ => "guard" },
            SpeciesCatalog.Demon => young ? "demonchild" : "demon",
            SpeciesCatalog.Sheep => young ? "lamb" : "sheep",
            SpeciesCatalog.Deer => young ? "fawn" : "deer",
            SpeciesCatalog.Rabbit => young ? "kit" : "rabbit",
            SpeciesCatalog.Wolf when young => "pup",
            SpeciesCatalog.Wolf => bridge.Adventure(id) is { TamedTo: not 0 } ? "tamewolf" : "wolf",
            SpeciesCatalog.Dragon => "dragon",
            _ => null,
        };
    }

    private sealed class Motion
    {
        public Vector2 Cell;       // the cell the simulation has it on
        public Vector2 Pos, From, Goal;  // world px: where its feet are drawn, where they set out from and where they are going
        public float Speed;        // px per second
        public bool Back, Mirrored;
        public bool Moved;         // took part of a step this frame
        public bool Indoors;       // inside the walls of a building
        public int Slot = -1;
        public bool Shared;        // the cell was full: its slot is someone else's
        public long SeenTick;
        public long Left, Arrived = -1;  // when it last set out, and when it last came to a stand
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
            FindBodies(snapshot.Tick);
            if (motion.Count > live + 64)
            {
                var gone = new List<long>();
                foreach (var (id, m) in motion) if (m.SeenTick != snapshot.Tick) gone.Add(id);
                foreach (var id in gone) { motion.Remove(id); nameTags.Remove(id); looks.Remove(id); acts.Remove(id); }
            }
        }
        foreach (var m in motion.Values)
        {
            var was = m.Pos;
            m.Pos = was.MoveToward(m.Goal, m.Speed * delta);
            MeetWalls(m, was);
            if (was != m.Goal && m.Pos == m.Goal) m.Arrived = bridge.Snapshot.Tick;
            m.Moved = m.Pos != was;
        }
    }

    // Whoever strikes, shoots or casts turns to the one it is aimed at, and stays so until its next step.
    private void FaceTheirFoes()
    {
        foreach (var e in bridge.EventsThisFrame)
        {
            if (e.Kind is not (EventKinds.Shot or EventKinds.Attacked or EventKinds.SpellCast) || !motion.TryGetValue(e.Actor, out var m)) continue;
            var towards = Iso.ScreenStep(e.X - m.Cell.X, e.Y - m.Cell.Y);
            if (towards.Y != 0) m.Back = towards.Y < 0;
            if (towards.X != 0) m.Mirrored = towards.X < 0;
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
                var goal = Iso.Feet(m.Cell.X, m.Cell.Y) + PlacesOn(row.Y * bridge.Map.Width + row.X)[m.Slot];
                if (m.Shared) goal += new Vector2(row.Id.Value % 2 == 0 ? 6 : -6, 2.5f); // two on one place: both can be seen
                if (m.Speed == 0 || m.Pos.DistanceTo(goal) > 3 * Iso.TileW) m.Pos = m.From = goal; // new, or a load or long catch-up: no sliding across the map
                else if (m.Goal == goal) continue;
                int ticks = bridge.Species.TryGetValue(row.VisualKey, out var species) ? species.MoveTicksPerTile : 1;
                (m.From, m.Left) = (m.Pos, snapshot.Tick);
                m.Goal = goal;
                m.Speed = Mathf.Max(1f, m.Pos.DistanceTo(goal)) / (ticks * tick * StepSlack);
            }
    }

    // UX1: creatures sharing a cell stand side by side. The simulation lets any number share one; drawn on one spot they
    // looked like a single odd animal. The first takes the centre and nobody who stays put is moved by a newcomer. Beyond
    // seven on a cell, latecomers share a place until one falls free.
    private static readonly Vector2[] Slots = [new(0, 0), new(-15, 1), new(15, 1), new(-8, 9), new(8, 9), new(-27, 0), new(27, 0)];

    // On a building's cell: along the foot of its two front walls, the first at the door. No two buildings touch
    // (IsHouseSite), so these places are always open ground.
    private static readonly Vector2[] Doorsteps = [new(18.5f, 12), new(-18.5f, 12), new(0, 21), new(9, 17), new(-9, 17), new(28, 7), new(-28, 7)];

    // On the cell of a tree, a stump or a bush: beside it and in front, not in the middle of its leaves.
    private static readonly Vector2[] ByPlant = [new(-14, 7), new(14, 7), new(0, 11.5f), new(-24, 2), new(24, 2), new(-7, 10), new(7, 10)];

    private Vector2[] PlacesOn(int cell) => buildings.Contains(cell) ? Doorsteps : plantCells.Contains(cell) ? ByPlant : Slots;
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

    /// <summary>The same by id, for what is aimed at a creature (null: not drawn).</summary>
    public Vector2? DrawnFeet(long id) => motion.TryGetValue(id, out var m) ? m.Pos : null;

    private static int Hash(long id) => (int)(((ulong)id * 2654435761UL >> 7) & 0x7fffffff);

    // Eating, drinking, harvesting, felling and shooting each take a single tick in the simulation, reported by an event, and
    // the action named after them is mostly the walk there. So the frame for one is held for a moment after its event.
    private readonly Dictionary<long, (long Tick, int Kind)> acts = [];
    private const int HoldTicks = 12;

    private string Column(EntityRow row, string look, bool moving)
    {
        float t = clock + (Hash(row.Id.Value) % 97) * 0.13f;
        var action = (ActionKind)row.Action;
        if (look == "dragon") return "idle";
        if (moving) return $"walk_{(int)(t * (action == ActionKind.Flee ? 12f : 8f)) % 4}";
        bool stroke = (int)(t * 4f) % 2 == 0;
        if (acts.TryGetValue(row.Id.Value, out var act) && bridge.Snapshot.Tick - act.Tick is >= 0 and var since)
        {
            // The bow or crossbow has just gone off, or the crossbow is being loaded again (24 ticks).
            if (act.Kind == EventKinds.Shot && look is "archer" or "crossbow")
            {
                // Whoever loosed on the last of a step shows it on arrival.
                long still = motion.TryGetValue(row.Id.Value, out var m) && m.Left <= act.Tick && m.Arrived > act.Tick ? m.Arrived : act.Tick;
                if (since < HoldTicks && bridge.Snapshot.Tick - still < 3) return "shoot";
                if (look == "crossbow" && since < 20) return "reload";
            }
            else if (since < HoldTicks)
                switch (act.Kind)
                {
                    case EventKinds.Harvested or EventKinds.Gathered: action = ActionKind.Work; break;
                    case EventKinds.EntityAte or EventKinds.EntityDrank: action = ActionKind.Eat; break;
                }
        }
        return (look, action) switch
        {
            ("human" or "demon", ActionKind.Work) => (int)(t * 3f) % 2 == 0 ? "work" : "idle",
            ("human" or "demon" or "wolf" or "tamewolf" or "pup", ActionKind.Hunt or ActionKind.Defend) => stroke ? "attack" : "idle",
            ("guard", ActionKind.Defend) => stroke ? "attack" : "alert",
            ("archer" or "crossbow", ActionKind.Defend) => "aim",
            ("wolf" or "tamewolf" or "pup", ActionKind.Eat or ActionKind.Drink) => "eat",
            ("sheep" or "lamb" or "deer" or "fawn" or "rabbit" or "kit", ActionKind.Eat or ActionKind.Drink) => "graze",
            ("sheep" or "lamb", ActionKind.Rest or ActionKind.Sleep) => "rest",
            ("deer" or "fawn" or "rabbit" or "kit", ActionKind.Flee) => "alert",
            _ => "idle",
        };
    }

    private bool Lying(EntityRow row) => row.LifeState == LifeStates.Dead || InBed(row);

    // Where those asleep in one house lie, by the place they had on the cell: apart, and inside the walls.
    private static readonly Vector2[] Beds = [new(0, 0), new(-17, -1), new(17, -1), new(-9, -8), new(9, -8), new(-9, 6), new(9, 6)];

    /// <summary>World point a creature's sprite is placed on: its feet, or its bed.</summary>
    private Vector2 PlaceOf(EntityRow row) =>
        InBedAtHome(row) && motion.TryGetValue(row.Id.Value, out var m) ? Iso.Feet(row.X, row.Y) + Beds[m.Slot] : DrawnFeet(row);

    // ---- The dead ----
    // A body lies where it fell for as long as the simulation keeps it (CarcassDecayTicks): the snapshot shows the dead on
    // one tick only, so they come from the history of deaths, which a loaded world has too. What is left of it follows the
    // meat on its cell. Eaten up, animals leave their bones and people nothing.
    private readonly record struct Body(long Id, string? Look, int Meat, int X, int Y, int Cell, Vector2 At, bool Mirrored, long Died, bool Begun = false, bool Eaten = false);
    private readonly List<Body> bodies = [];
    private readonly Dictionary<int, int> meatAtFirst = []; // by cell, of the bodies on it: the simulation keeps one heap of meat per cell
    private long historyCursor;

    /// <summary>The bodies lying in the world, with the sprite each is drawn with now (null: nothing left; acceptance).</summary>
    public IEnumerable<(long Id, int X, int Y, string? Sprite)> Bodies
    {
        get { foreach (var b in bodies) yield return (b.Id, b.X, b.Y, BodySprite(b)?.Name); }
    }

    private void FindBodies(long now)
    {
        int keep = bridge.CarcassDecayTicks;
        int changed = bodies.RemoveAll(b => now - b.Died >= keep);
        bool afresh = historyCursor == 0; // a new or loaded world
        for (int i = 0; i < bodies.Count; i++) // before new meat falls on the same cell, which is not theirs
        {
            var b = bodies[i];
            if (b.Eaten) continue;
            int left = bridge.CarcassMeat(b.X, b.Y);
            if (left == 0) { bodies[i] = b with { Eaten = true }; changed++; }
            else if (!b.Begun && InPart(b, left)) bodies[i] = b with { Begun = true };
        }
        for (var page = bridge.History(historyCursor, 256); page.Status == PageStatus.Ok; page = bridge.History(historyCursor, 256))
        {
            historyCursor = page.NextCursor;
            if (page.Records.IsEmpty) break;
            foreach (var e in page.Records)
                if (e.Kind == EventKinds.EntityDied && now - e.Tick < keep) { AddBody(e); changed++; }
        }
        if (changed == 0) return;
        if (afresh)
            foreach (var cell in bodies.GroupBy(b => b.Cell).Where(g => g.Count() > 1).ToArray())
            {
                var latest = cell.OrderByDescending(b => b.Died).ToArray();
                int whole = NotEaten(bridge.CarcassMeat(latest[0].X, latest[0].Y), latest.Select(b => b.Meat));
                foreach (var b in latest.Skip(whole)) bodies[bodies.IndexOf(b)] = b with { Eaten = true };
            }
        meatAtFirst.Clear();
        foreach (var b in bodies) if (!b.Eaten) meatAtFirst[b.Cell] = meatAtFirst.GetValueOrDefault(b.Cell) + b.Meat;
    }

    /// <summary>How many of the bodies on a cell, the latest first, the meat left there can be from. Nothing in a saved world
    /// tells whose it is, and those who died first were eaten first.</summary>
    public static int NotEaten(int left, IEnumerable<int> meats)
    {
        int count = 0;
        foreach (int meat in meats)
        {
            if (left <= 0) break;
            left -= meat;
            count++;
        }
        return count;
    }

    private void AddBody(WorldEvent e)
    {
        if (bridge.Details(e.Target) is not { } d) return;
        string? look = looks.TryGetValue(e.Target, out var last) ? last.Look : ReadLook(e.Target, d.SpeciesKey);
        int meat = bridge.Species.TryGetValue(d.SpeciesKey, out var def) ? def.MeatYield : 0;
        // Where it stood on its cell; after a load, one of the places by its id, so that several do not lie in one spot.
        int slot = motion.TryGetValue(e.Target, out var m) && m.Cell == new Vector2(e.X, e.Y) && m.Slot >= 0 ? m.Slot : Hash(e.Target) % Slots.Length;
        int cell = e.Y * bridge.Map.Width + e.X;
        bodies.Add(new Body(e.Target, look, meat, e.X, e.Y, cell, Iso.Feet(e.X, e.Y) + (homes.Contains(cell) ? Beds : PlacesOn(cell))[slot], m?.Mirrored ?? (e.Target & 1) == 1, e.Tick));
    }

    private bool InPart(Body b, int left) => left * 3 < meatAtFirst[b.Cell] * 2; // a third of it is gone

    private DrawnSprite? BodySprite(Body b)
    {
        if (b.Look is null) return null;
        int left = b.Eaten ? 0 : bridge.CarcassMeat(b.X, b.Y);
        if (left == 0) return atlas.ContainsKey($"{b.Look}_bones") ? Pose($"{b.Look}_bones", b.Mirrored) : null;
        return (b.Begun || InPart(b, left)) && atlas.ContainsKey($"{b.Look}_eaten") ? Pose($"{b.Look}_eaten", b.Mirrored) : LyingSprite(b.Look, "dead", b.Mirrored);
    }

    private void DrawBody(Body b)
    {
        if (BodySprite(b) is not { } sprite) return;
        if (observer?.SelectedId == b.Id) DrawRing(b.At, 12);
        DrawSprite(sprite, b.At, sprite.Turned ? new Color(0.78f, 0.76f, 0.8f) : Colors.White);
    }

    private void DrawCreature(EntityRow row)
    {
        var at = PlaceOf(row);
        string? look = LookOf(row);
        float width = look is null ? 12 : WidthOf($"{look}_front_idle"); // one size, whatever the frame
        if (observer is not null && row.Id.Value == observer.SelectedId) DrawRing(at, Mathf.Max(12, width * 0.4f));
        if (SpriteOf(row) is not { } sprite)
        {
            DrawRect(new Rect2(at - new Vector2(6, 12), new Vector2(12, 12)), PlaceholderColor);
            return;
        }
        float wheat = Lying(row) ? 0 : CropHeight(at, sprite.Region.Size.X * sprite.Scale * 0.3f);
        if (wheat == 0 && ShadowOf(row) is { } under) DrawTextureRect(shadow, under, false);
        // The wheat in front hides the legs up to its height, but no small animal by more than half.
        if (wheat > 0) sprite = sprite with { Region = sprite.Region.GrowSide(Side.Bottom, -(sprite.Region.Size.Y - sprite.Anchor.Y + Mathf.Round(Mathf.Min(wheat / sprite.Scale, sprite.Anchor.Y * 0.45f)))) };
        DrawSprite(sprite, at, Colors.White);
    }

    private readonly Dictionary<int, string> standing = []; // the crop on each plot in view that is tall enough to wade through

    // How high the crop stands around a place, in world px: 0 beside a field and at its edge.
    private float CropHeight(Vector2 at, float reach)
    {
        string? crop = null;
        for (int side = -1; side <= 1; side++)
        {
            var cell = Iso.CellAt(at + new Vector2(side * reach, 0));
            if (!standing.TryGetValue(cell.Y * bridge.Map.Width + cell.X, out crop)) return 0;
        }
        return atlas[crop!].Region.Size.Y * Iso.ArtPixel - Iso.TileH;
    }

    /// <summary>The world rectangle of the round shadow someone up and about stands in (null: lying down; acceptance).</summary>
    public Rect2? ShadowOf(EntityRow row) =>
        !Lying(row) && LookOf(row) is { } look && shadowRadius.TryGetValue(look, out float radius) ? ShadowRect(PlaceOf(row), radius) : null;

    private void DrawRing(Vector2 at, float radius)
    {
        DrawSetTransform(at, 0, new Vector2(1, 0.5f)); // flat on the ground
        DrawArc(Vector2.Zero, radius, 0, Mathf.Tau, 48, new Color("ffe066"), 2);
        DrawSetTransform(Vector2.Zero, 0, Vector2.One);
    }

    private void DrawSprite(DrawnSprite sprite, Vector2 at, Color tint)
    {
        float turn = sprite.Turned ? Mathf.Pi / 2 * (sprite.Mirrored ? -1 : 1) : 0;
        DrawSetTransform(sprite.Turned ? at + TurnedRest : at, turn, new Vector2(sprite.Mirrored ? -sprite.Scale : sprite.Scale, sprite.Scale));
        DrawTextureRectRegion(sprite.Sheet, new Rect2(-sprite.Anchor, sprite.Region.Size), sprite.Region, tint);
        DrawSetTransform(Vector2.Zero, 0, Vector2.One);
    }

    private static readonly Vector2 TurnedRest = new(0, -2); // a turned frame pivots on its feet and settles onto the ground

    /// <summary>
    /// The sheet, source frame, anchor and facing a creature is drawn with this frame (null: no sprite, placeholder
    /// square). Also used by the acceptance tests to prove what is actually drawn.
    /// </summary>
    public DrawnSprite? SpriteOf(EntityRow row)
    {
        if (LookOf(row) is not { } look) return null;
        motion.TryGetValue(row.Id.Value, out var m);
        bool mirrored = m is { Mirrored: true };
        if (Lying(row)) return LyingSprite(look, row.LifeState == LifeStates.Dead ? "dead" : "sleep", mirrored);
        // At high speed a whole step fits in one frame, so having moved counts as well as having some way to go.
        bool moving = m is not null && (m.Moved || m.Pos.DistanceSquaredTo(m.Goal) > 0.25f);
        bool back = m is { Back: true };
        // Builders work on the wall behind them on the screen, not on the air in front of them.
        if (!moving && m is { Slot: >= 0 } && (ActionKind)row.Action == ActionKind.Work && buildings.Contains(row.Y * bridge.Map.Width + row.X))
            (back, mirrored) = (true, Doorsteps[m.Slot].X > 0);
        string name = $"{look}_{(back ? "back" : "front")}_{Column(row, look, moving)}";
        if (!atlas.ContainsKey(name))
        {
            FallbackFrames++; // a frame the atlas lacks: counted so the acceptance can prove none is missing
            name = $"{look}_front_idle"; // every look has this one
        }
        return Pose(name, mirrored);
    }

    private DrawnSprite Pose(string name, bool mirrored, bool turned = false) =>
        new(iso, atlas[name].Region, atlas[name].Anchor, mirrored, Iso.ArtPixel, name, turned);

    // Asleep or dead: the picture drawn for it, or for kinds that have none the standing one laid on its side. The archer and
    // the crossbowman wear a villager's clothes under their gear, so they lie down as villagers.
    private DrawnSprite LyingSprite(string look, string state, bool mirrored)
    {
        string name = $"{(look is "archer" or "crossbow" ? "human" : look)}_{state}";
        return atlas.ContainsKey(name) ? Pose(name, mirrored) : Pose($"{look}_front_idle", mirrored, turned: true);
    }

    /// <summary>How many times a creature asked for a frame the atlas lacks and got its idle frame instead.</summary>
    public int FallbackFrames { get; private set; }

    /// <summary>World rectangle of a creature's sprite where it is drawn now, standing or lying (null: not drawn as a sprite).
    /// Clicks are tested against this, so they hit what the player sees.</summary>
    public Rect2? DrawnBounds(EntityRow row)
    {
        if (SpriteOf(row) is not { } sprite) return null;
        var at = PlaceOf(row);
        var (size, anchor) = (sprite.Region.Size * sprite.Scale, sprite.Anchor * sprite.Scale);
        if (!sprite.Turned) return new Rect2(at - (sprite.Mirrored ? new Vector2(size.X - anchor.X, anchor.Y) : anchor), size);
        // Turned a quarter about the feet (DrawSprite): the head points right, or left when mirrored.
        return new Rect2(at + TurnedRest + new Vector2(sprite.Mirrored ? -anchor.Y : anchor.Y - size.Y, -anchor.X), new Vector2(size.Y, size.X));
    }
}
