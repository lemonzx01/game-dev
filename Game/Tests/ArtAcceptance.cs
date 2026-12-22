using System;
using System.Collections.Generic;
using System.Linq;
using FantasyWorld.Simulation;
using Game.Integration;
using Game.Presentation;
using Godot;

namespace Game.Tests;

// ISO2 presentation acceptance: the true-size atlas has every frame the renderer can ask for, at real proportions; every
// creature wears the look its state in the simulation calls for (young or grown, a guard's weapon, a tamed wolf's collar);
// the dead lie where they fell for as long as the simulation keeps them, also after a load; sleepers lie on their bedrolls;
// nobody is drawn on a building's wall or in the middle of a bush; everybody faces where they go or shoot; trees, bushes and
// ground dress for the season.
//   godot --headless --path Game res://Tests/ArtAcceptance.tscn
public partial class ArtAcceptance : Node
{
    private const int Days = 24; // lambs, fawns, kits and children are born, and there have been deaths

    public override void _Ready() => CallDeferred(MethodName.Run);

    private static void Check(bool ok, string message)
    {
        if (!ok) throw new Exception(message);
    }

    // The frames each look must have, facing front and back (MapRenderer.Column).
    private static readonly string[] Walk = ["idle", "walk_0", "walk_1", "walk_2", "walk_3"];
    private static readonly Dictionary<string, string[]> Frames = new()
    {
        ["human"] = [.. Walk, "work", "attack"], ["demon"] = [.. Walk, "work", "attack"],
        ["guard"] = [.. Walk, "alert", "attack"], ["archer"] = [.. Walk, "aim", "shoot"], ["crossbow"] = [.. Walk, "aim", "shoot", "reload"],
        ["child"] = Walk, ["demonchild"] = Walk,
        ["sheep"] = [.. Walk, "graze", "rest"], ["lamb"] = [.. Walk, "graze", "rest"],
        ["deer"] = [.. Walk, "graze", "alert"], ["fawn"] = [.. Walk, "graze", "alert"],
        ["rabbit"] = [.. Walk, "graze", "alert"], ["kit"] = [.. Walk, "graze", "alert"],
        ["wolf"] = [.. Walk, "eat", "attack"], ["tamewolf"] = [.. Walk, "eat", "attack"], ["pup"] = [.. Walk, "eat", "attack"],
        ["dragon"] = ["idle"],
    };

    // Real heights in metres of what stands idle, to the top of the head or ears. Rabbits were drawn on the large side.
    private static readonly Dictionary<string, (float Low, float High)> Metres = new()
    {
        ["human"] = (1.6f, 1.8f), ["demon"] = (1.6f, 2.0f), ["guard"] = (1.6f, 2.1f), ["child"] = (1.0f, 1.35f), ["demonchild"] = (1.0f, 1.35f),
        ["sheep"] = (0.85f, 1.2f), ["lamb"] = (0.4f, 0.75f), ["deer"] = (1.4f, 2.1f), ["fawn"] = (0.6f, 1.2f),
        ["rabbit"] = (0.25f, 0.75f), ["kit"] = (0.12f, 0.55f), ["wolf"] = (0.75f, 1.1f), ["pup"] = (0.35f, 0.7f), ["dragon"] = (5f, 8f),
    };

    private static string LookFor(SimulationBridge bridge, EntityRow row) => LookFor(bridge, row.VisualKey, row.Id.Value);

    private static string LookFor(SimulationBridge bridge, int species, long id)
    {
        var d = bridge.Details(id)!;
        bool young = d.Stage == LifeStage.Juvenile;
        return species switch
        {
            SpeciesCatalog.Human => young ? "child" : d.Job != Job.Guard ? "human" : d.Weapon == Weapon.Bow ? "archer" : d.Weapon == Weapon.Crossbow ? "crossbow" : "guard",
            SpeciesCatalog.Demon => young ? "demonchild" : "demon",
            SpeciesCatalog.Sheep => young ? "lamb" : "sheep",
            SpeciesCatalog.Deer => young ? "fawn" : "deer",
            SpeciesCatalog.Rabbit => young ? "kit" : "rabbit",
            SpeciesCatalog.Wolf => young ? "pup" : bridge.Adventure(id)?.TamedTo > 0 ? "tamewolf" : "wolf",
            _ => "dragon",
        };
    }

    private static IEnumerable<EntityRow> Alive(SimulationBridge bridge) => bridge.Snapshot.Chunks.SelectMany(c => c).Where(r => r.LifeState == LifeStates.Alive);

    // Every death the simulation still keeps a body of, from its own history.
    private static Dictionary<long, WorldEvent> RecentDead(SimulationBridge bridge)
    {
        var dead = new Dictionary<long, WorldEvent>();
        for (var page = bridge.History(0, 256); !page.Records.IsEmpty; page = bridge.History(page.NextCursor, 256))
            foreach (var e in page.Records)
                if (e.Kind == EventKinds.EntityDied && bridge.Snapshot.Tick - e.Tick < bridge.CarcassDecayTicks) dead[e.Target] = e;
        return dead;
    }

    private static readonly Dictionary<long, int> eatenTo = []; // how far each body has been seen eaten: whole, in part, bones

    private static int CheckBodies(SimulationBridge bridge, MapRenderer renderer, string when)
    {
        var dead = RecentDead(bridge);
        var bodies = renderer.Bodies.ToDictionary(b => b.Id);
        Check(dead.Keys.ToHashSet().SetEquals(bodies.Keys), $"{when}: {bodies.Count} bodies drawn, {dead.Count} dead lie in the world");
        foreach (var (id, e) in dead)
        {
            var b = bodies[id];
            Check((b.X, b.Y) == (e.X, e.Y), $"{when}: the body of #{id} lies at ({b.X},{b.Y}), it died at ({e.X},{e.Y})");
            int meat = bridge.CarcassMeat(e.X, e.Y);
            bool latest = !dead.Any(o => o.Key != id && (o.Value.X, o.Value.Y) == (e.X, e.Y) && o.Value.Tick >= e.Tick); // else the meat may be another's
            Check(meat == 0 ? b.Sprite is null || b.Sprite.EndsWith("_bones") : !latest || b.Sprite is not null && !b.Sprite.EndsWith("_bones"),
                $"{when}: #{id} with {meat} meat left is drawn as {b.Sprite}");
            if (b.Sprite is null) continue;
            var d = bridge.Details(id)!;
            string look = LookFor(bridge, d.SpeciesKey, id) switch { "archer" or "crossbow" => "human", "tamewolf" => "wolf", var l => l };
            string[] near = look switch { "lamb" => ["lamb_", "sheep_"], "fawn" => ["fawn_", "deer_"], "kit" => ["kit_", "rabbit_"], "pup" => ["pup_", "wolf_"], _ => [look + "_"] }; // bones are drawn once a species
            Check(near.Any(b.Sprite.StartsWith), $"{when}: the body of #{id}, a {look}, is drawn as {b.Sprite}");
            int stage = b.Sprite.EndsWith("_bones") ? 2 : b.Sprite.EndsWith("_eaten") ? 1 : 0;
            Check(stage >= eatenTo.GetValueOrDefault(id), $"{when}: #{id} is whole again, drawn as {b.Sprite}");
            eatenTo[id] = stage;
        }
        return bodies.Count;
    }

    // Buildings fill their cell: whoever stands on one is drawn before its walls, whoever crosses one is behind them.
    private static int corners; // times somebody was seen going round the front corner of a building

    private static int CheckWalls(SimulationBridge bridge, MapRenderer renderer)
    {
        int crossing = 0;
        foreach (var row in Alive(bridge))
        {
            if (row.VisualKey == SpeciesCatalog.Dragon) continue;
            var feet = renderer.DrawnFeet(row);
            if (renderer.BuildingAt(feet) is not { } cell)
            {
                if (renderer.BuildingAt(feet - new Vector2(0, 0.2f)) is not null) corners++; // along the foot of its front walls
                continue;
            }
            Check(renderer.IndoorsAt(row) == cell && renderer.DepthOf(row) < Iso.Feet(cell.X, cell.Y).Y - 0.01f, $"#{row.Id.Value} is drawn over the wall of the building at {cell}");
            Check(renderer.SpriteOf(row)!.Value.Name.Contains("_walk_"), $"#{row.Id.Value} stands inside the building at {cell}");
            crossing++;
        }
        return crossing;
    }

    private static readonly Image AtlasImage = Image.LoadFromFile(ProjectSettings.GlobalizePath("res://Assets/Art/iso/iso_atlas.png"));
    private static readonly Dictionary<string, Vector2[]> FeetIn = [];

    // The lowest pixel of each foot in a frame, the lowest foot first: where the outline seen from below dips. A spear's butt
    // and a demon child's tail dip too, so those are looked at only where they cannot be taken for a foot.
    private static Vector2[] Feet(MapRenderer.DrawnSprite sprite)
    {
        if (FeetIn.TryGetValue(sprite.Name, out var known)) return known;
        var r = (Rect2I)sprite.Region;
        var low = new int[r.Size.X + 2];
        for (int x = -1; x <= r.Size.X; x++)
        {
            low[x + 1] = -1;
            for (int y = r.Size.Y - 1; y >= 0 && x >= 0 && x < r.Size.X && low[x + 1] < 0; y--)
                if (AtlasImage.GetPixel(r.Position.X + x, r.Position.Y + y).A > 0) low[x + 1] = y;
        }
        var feet = new List<Vector2>();
        for (int a = 1, b; a <= r.Size.X; a = b + 1)
        {
            for (b = a; b < r.Size.X && low[b + 1] == low[a]; b++) ;
            if (low[a] > low[a - 1] && low[a] > low[b + 1]) feet.Add(new Vector2((a + b) / 2f - 0.5f, low[a] + 0.5f));
        }
        return FeetIn[sprite.Name] = feet.OrderByDescending(f => f.Y).ToArray();
    }

    /// <summary>Nobody floats: whoever stands or walks has the lowest foot on its shadow, and whoever stands has all of them there.</summary>
    private static bool CheckShadow(MapRenderer renderer, EntityRow row)
    {
        if (renderer.ShadowOf(row) is not { } shadow || renderer.SpriteOf(row) is not { } sprite || sprite.Turned) return false;
        string look = sprite.Name.Split('_')[0];
        bool idle = sprite.Name.EndsWith("_idle");
        if (look == "dragon" || !idle && !sprite.Name.Contains("_walk_")) return false; // the dragon's tail hangs lower than its feet
        var bounds = renderer.DrawnBounds(row)!.Value;
        var feet = Feet(sprite);
        int reach = look switch { "sheep" or "lamb" or "deer" or "fawn" or "wolf" or "tamewolf" or "pup" => (int)(sprite.Region.Size.Y * 0.42f), "human" or "child" or "demon" => 5, _ => 0 };
        var lowest = feet.Where(f => f.Y == feet[0].Y).MinBy(f => Mathf.Abs(f.X - sprite.Anchor.X)); // not the spear's butt beside it
        foreach (var foot in feet.Where(f => idle && reach > 0 ? feet[0].Y - f.Y <= reach : f == lowest))
        {
            float x = sprite.Mirrored ? sprite.Region.Size.X - foot.X : foot.X;
            var off = (bounds.Position + new Vector2(x, foot.Y) * sprite.Scale - shadow.GetCenter()) / (shadow.Size / 2);
            Check(off.Length() <= (idle ? 0.9f : 1.1f), // a young rabbit's hop reaches just past it
                $"a foot of {sprite.Name} stands beside its shadow, at {off} of its radius");
        }
        return idle;
    }

    private static void CheckSeason(SimulationBridge bridge, MapRenderer renderer, Season expected)
    {
        var time = bridge.Snapshot.Time;
        Check(time.Season == expected && (expected != Season.Winter || time.DayOfSeason >= 3), $"the test means to look in {expected}, it is day {time.DayOfSeason} of {time.Season}");
        var trees = renderer.DecorItems.Select(d => d.Name).Where(n => n.StartsWith("oak_") || n.StartsWith("pine_")).ToArray();
        Check(trees.Length > 1000, $"there are woods ({trees.Length} trees)");
        var wrong = trees.Where(n => n.EndsWith("_winter") != (expected == Season.Winter) || n.Contains("_autumn") != (expected == Season.Autumn && n.StartsWith("oak_"))).Distinct().ToArray();
        Check(wrong.Length == 0, $"in {expected} there are trees like {string.Join(", ", wrong.Take(5))}");
        float snow = (float)((ShaderMaterial)renderer.GetNode<CanvasItem>("Ground").Material).GetShaderParameter("snow_cover");
        Check(expected == Season.Winter ? snow > 0.9f : snow == 0, $"in {expected} snow covers {snow} of the ground");
    }

    // Giant trees stand in the woods, not among the houses.
    private static void CheckGiants(SimulationBridge bridge, MapRenderer renderer, string[] giants)
    {
        int wild = 0, width = bridge.Map.Width;
        foreach (var (name, cell) in renderer.DecorItems.Select(d => (d.Name, d.Cell)))
        {
            if (!giants.Any(g => name == g || name.StartsWith(g + "_"))) continue;
            wild++;
            foreach (var town in bridge.Settlements())
                Check(Mathf.Max(Mathf.Abs(town.X - cell % width), Mathf.Abs(town.Y - cell / width)) > town.Radius, $"a giant {name} stands in {town.Name}");
        }
        Check(wild > 100, $"giant trees stand in the woods ({wild})");
    }

    // Whoever walks shows the side that is turned to the viewer, and nobody stands in the middle of a bush or on a stump.
    private static readonly Dictionary<long, (int X, int Y)> last = [];
    private static int steps, byPlants;

    private static void CheckFacing(SimulationBridge bridge, MapRenderer renderer)
    {
        var fought = bridge.EventsThisFrame.Where(e => e.Kind is EventKinds.Attacked or EventKinds.Shot or EventKinds.SpellCast).Select(e => e.Actor).ToHashSet();
        var plants = bridge.ResourceNodes().Where(n => n.Kind is ResourceKind.Food or ResourceKind.Wood).Select(n => (n.X, n.Y)).ToHashSet();
        foreach (var row in Alive(bridge))
        {
            var from = last.GetValueOrDefault(row.Id.Value, (row.X, row.Y));
            last[row.Id.Value] = (row.X, row.Y);
            var sprite = renderer.SpriteOf(row)!.Value;
            if (sprite.Turned || row.VisualKey == SpeciesCatalog.Dragon) continue;
            var step = Iso.ScreenStep(row.X - from.X, row.Y - from.Y);
            if (sprite.Name.Contains("_walk_") && !fought.Contains(row.Id.Value) && step != default)
            {
                Check(step.Y == 0 || sprite.Name.Contains("_back_") == step.Y < 0, $"#{row.Id.Value} steps {step} and is drawn as {sprite.Name}");
                Check(step.X == 0 || sprite.Mirrored == step.X < 0, $"#{row.Id.Value} steps {step} and is mirrored: {sprite.Mirrored}");
                steps++;
            }
            if (!sprite.Name.EndsWith("_idle") || !plants.Contains((row.X, row.Y))) continue;
            Check(renderer.DrawnFeet(row).DistanceTo(Iso.Feet(row.X, row.Y)) > 8, $"#{row.Id.Value} stands in the middle of the plant at ({row.X},{row.Y})");
            byPlants++;
        }
    }

    // A shot is seen: whoever has just loosed stands with the bow or crossbow gone off. Who takes up a bow is fixed by the
    // world's seed, so this looks for young worlds whose human guard has one, until both have been seen. The shooter faces
    // the target, and what is shot flies to where it is drawn, however it moves.
    private string CheckShot()
    {
        HashSet<string> loosed = [];
        int followed = 0; // frames in which somebody shot at had moved
        Dictionary<long, Vector2> moved = [];
        for (ulong seed = 1; seed <= 20; seed++)
        {
            var root = GD.Load<PackedScene>("res://Presentation/Main.tscn").Instantiate();
            var bridge = root.GetNode<SimulationBridge>("SimulationBridge");
            bridge.Seed = seed;
            bridge.WarmUpTicks = 900;
            AddChild(root);
            var renderer = root.GetNode<MapRenderer>("MapRenderer");
            bool IsArcher(EntityRow r) => r.VisualKey == SpeciesCatalog.Human && bridge.Details(r.Id.Value) is { Job: Job.Guard, Weapon: Weapon.Bow or Weapon.Crossbow };
            if (!Alive(bridge).Any(IsArcher)) { root.Free(); continue; }
            var effects = root.GetNode<EffectsLayer>("FxLayer/Effects");
            int shots = 0;
            bool shown = false;
            for (int round = 0; round < 40 && !shown; round++)
            {
                if (Alive(bridge).Where(IsArcher).Cast<EntityRow?>().FirstOrDefault() is not { } guard) break;
                int wolves = 0; // on open ground a few cells from the guard
                for (int dy = -4; dy <= 4 && wolves < 2; dy++)
                    for (int dx = -4; dx <= 4 && wolves < 2; dx++)
                        if (Mathf.Max(Mathf.Abs(dx), Mathf.Abs(dy)) == 4 && bridge.SpawnAt(guard.X + dx, guard.Y + dy, SpeciesCatalog.Wolf).Status == "Queued") wolves++;
                for (int i = 0; i < 120 && (!shown || followed < 100); i++) // and on until arrows have been followed for a while
                {
                    bridge._Process(0.1);
                    renderer._Process(0.1);
                    effects._Process(0.02); // slower than the world here, so that some are still in the air
                    foreach (var (target, ground) in effects.InFlight)
                        if (renderer.DrawnFeet(target) is { } feet)
                        {
                            Check(feet.DistanceTo(ground) < 1, $"what is shot at #{target} flies to {ground}, it stands at {feet}");
                            followed += feet.DistanceTo(moved.GetValueOrDefault(target, feet)) > 0 ? 1 : 0;
                            moved[target] = feet;
                        }
                    foreach (var e in bridge.EventsThisFrame)
                    {
                        if (shown || e.Kind != EventKinds.Shot || Alive(bridge).Where(r => r.Id.Value == e.Actor).Cast<EntityRow?>().FirstOrDefault() is not { } shooter || !IsArcher(shooter)) continue;
                        shots++;
                        var sprite = renderer.SpriteOf(shooter)!.Value;
                        if (!sprite.Name.EndsWith("_shoot")) continue;
                        string look = LookFor(bridge, shooter);
                        Check(sprite.Name.StartsWith(look + "_"), $"a {look} shoots as {sprite.Name}");
                        var towards = Iso.ScreenStep(e.X - shooter.X, e.Y - shooter.Y);
                        Check(towards.Y == 0 || sprite.Name.Contains("_back_") == towards.Y < 0, $"a {look} shoots {towards} drawn as {sprite.Name}");
                        Check(towards.X == 0 || sprite.Mirrored == towards.X < 0, $"a {look} shoots {towards}, mirrored: {sprite.Mirrored}");
                        shown = true;
                        loosed.Add(look);
                    }
                }
            }
            Check(shown, $"no shot is seen in the world of seed {seed} ({shots} shots by people)");
            root.Free();
            if (loosed.Count == 2 && followed > 10) return $"{string.Join("+", loosed.Order())}/{followed}";
        }
        throw new Exception($"in 20 worlds only these shot: {string.Join(", ", loosed)}; {followed} arrows followed");
    }

    // Late in autumn every oak has turned.
    private void CheckAutumn()
    {
        var root = GD.Load<PackedScene>("res://Presentation/Main.tscn").Instantiate();
        var bridge = root.GetNode<SimulationBridge>("SimulationBridge");
        bridge.WarmUpTicks = 19 * 2400;
        AddChild(root);
        var renderer = root.GetNode<MapRenderer>("MapRenderer");
        bridge._Process(0.1);
        renderer._Process(0.1);
        CheckSeason(bridge, renderer, Season.Autumn);
        root.Free();
    }

    private void Run()
    {
        try
        {
            var root = GD.Load<PackedScene>("res://Presentation/Main.tscn").Instantiate();
            var bridge = root.GetNode<SimulationBridge>("SimulationBridge");
            bridge.WarmUpTicks = Days * 2400 + 700;
            AddChild(root);
            var renderer = root.GetNode<MapRenderer>("MapRenderer");
            void Frame(double seconds)
            {
                bridge._Process(seconds);
                renderer._Process(seconds);
            }
            Frame(0.1);

            // The ground's shader compiles, and the wheel's way out and back in passes through the crisp zooms.
            var uniforms = ((ShaderMaterial)renderer.GetNode<CanvasItem>("Ground").Material).Shader.GetShaderUniformList().Select(u => u.AsGodotDictionary()["name"].AsString()).ToHashSet();
            Check(uniforms.IsSupersetOf(["fields", "marks", "tiles", "snow_cover"]), $"the ground's shader has only these: {string.Join(", ", uniforms)}");
            float out4 = Mathf.Log(Iso.FullZoom / root.GetNode<CameraController>("Camera2D").MinZoom) / Mathf.Log(2) * 4;
            Check(Mathf.Abs(out4 - Mathf.Round(out4)) < 0.001f, $"zoomed out all the way is {out4} wheel steps from full size");

            var names = renderer.SpriteNames.ToHashSet();
            foreach (var (look, frames) in Frames)
                foreach (string frame in frames)
                    foreach (string side in new[] { "front", "back" })
                        Check(names.Contains($"{look}_{side}_{frame}"), $"the atlas lacks {look}_{side}_{frame}");
            string[] others = ["human_sleep", "guard_sleep", "demon_sleep", "child_sleep", "demonchild_sleep", "human_dead", "guard_dead", "demon_dead",
                "child_dead", "demonchild_dead", "sheep_dead", "deer_dead", "deer_eaten", "deer_bones", "rabbit_dead", "rabbit_bones",
                "storehouse", "ruin_store", "site_1", "site_2", "site_3", "crop_young", "crop_tall", "crop_ripe", "fence", "stump",
                "berry_full", "berry_bare", "boulders", "reeds"];
            foreach (string name in others) Check(names.Contains(name), $"the atlas lacks {name}");
            var styles = names.Where(n => n.StartsWith("house_")).ToArray();
            Check(styles.Length >= 2 && styles.All(s => names.Contains("ruin_" + s["house_".Length..])), $"houses come in styles, each with its ruin ({string.Join(", ", styles)})");
            var oaks = names.Where(n => n.StartsWith("oak_") && n.Count(c => c == '_') == 1).ToArray();
            var pines = names.Where(n => n.StartsWith("pine_") && n.Count(c => c == '_') == 1).ToArray();
            Check(oaks.Length >= 3 && pines.Length >= 3, "trees come small and large");
            foreach (string tree in oaks.Concat(pines)) Check(names.Contains($"{tree}_winter"), $"the atlas lacks {tree} in winter");
            foreach (string tree in oaks)
                foreach (string tone in new[] { "orange", "red", "yellow" }) Check(names.Contains($"{tree}_autumn_{tone}"), $"the atlas lacks {tree} in autumn {tone}");
            Check(names.Contains("berry_autumn") && names.Contains("berry_winter"), "the atlas lacks the berry bush in autumn or winter");
            CheckSeason(bridge, renderer, Season.Winter);
            CheckGiants(bridge, renderer, [oaks.Order().Last(), pines.Order().Last()]);

            // Everyone alive wears the look of what they are, at real size.
            HashSet<string> seen = [], stood = [];
            void CheckLooks()
            {
                foreach (var row in Alive(bridge))
                {
                    string look = LookFor(bridge, row);
                    var sprite = renderer.SpriteOf(row)!.Value;
                    bool guardAsleep = look is "archer" or "crossbow" && sprite.Name == "human_sleep";
                    Check(guardAsleep || sprite.Name.StartsWith(look + "_"), $"#{row.Id.Value}, a {look}, is drawn as {sprite.Name}");
                    Check(sprite.Scale == Iso.ArtPixel, $"{sprite.Name} is drawn at {sprite.Scale}");
                    if (CheckShadow(renderer, row)) stood.Add(look);
                    if (sprite.Name.EndsWith("_front_idle") && Metres.TryGetValue(look, out var range))
                    {
                        float metres = renderer.DrawnBounds(row)!.Value.Size.Y / (Iso.TileW / 6);
                        Check(metres >= range.Low && metres <= range.High, $"a {look} is {metres:F2} m tall");
                    }
                    seen.Add(look);
                }
            }
            // A frame is at most 10 ticks, and a look is read again every 20: two frames, so that growing up has been noticed.
            void Look(int times) { for (int i = 0; i < times; i++) { Frame(2.0); Frame(2.0); CheckLooks(); } }
            Look(40);
            Check(MapRenderer.NotEaten(5, [10, 10]) == 1 && MapRenderer.NotEaten(15, [10, 10]) == 2 && MapRenderer.NotEaten(0, [10]) == 0, "the meat left is of those who died last");
            int crossing = 0;
            for (int i = 0; i < 2000; i++) { Frame(0.1); crossing += CheckWalls(bridge, renderer); CheckFacing(bridge, renderer); }
            Check(steps > 100 && byPlants > 0, $"somebody walked ({steps} steps) and somebody stood by a plant ({byPlants})");
            Check(crossing > 0 && corners > 0, $"somebody walked past a building ({crossing}) and round a front corner ({corners})");

            // The dead, now, after a load and two days later.
            int lying = CheckBodies(bridge, renderer, "opening");
            Check(lying > 0, "somebody died lately");
            string save = ProjectSettings.GlobalizePath("user://art_acceptance.fws");
            bridge.SaveTo(save);
            bridge.LoadFrom(save);
            Frame(0);
            foreach (var cell in RecentDead(bridge).Values.GroupBy(e => (e.X, e.Y)).Where(g => g.Count() > 1)) // whose meat is left is guessed again
                foreach (var e in cell) eatenTo.Remove(e.Target);
            Check(CheckBodies(bridge, renderer, "after a load") == lying, "the bodies are back after a load");
            for (int i = 0; i < bridge.CarcassDecayTicks / 10; i++) { Frame(2.0); if (i % 8 == 0) CheckBodies(bridge, renderer, "since then"); }
            CheckBodies(bridge, renderer, "two days later");

            // At night people lie on their bedrolls, drawn for it.
            int asleep = 0;
            for (int i = 0; i < 2 * bridge.TicksPerDay / 10 && asleep < 200; i++)
            {
                Frame(1.0);
                foreach (var row in Alive(bridge))
                    if (Names.IsPerson(row.VisualKey) && (ActionKind)row.Action == ActionKind.Sleep && renderer.SpriteOf(row)!.Value is var bed && !bed.Name.Contains("_walk_"))
                    {
                        Check(bed.Name.EndsWith("_sleep") && !bed.Turned, $"a sleeper is drawn as {bed.Name}, turned {bed.Turned}");
                        asleep++;
                    }
            }
            Check(asleep >= 200, $"people sleep ({asleep})");

            while (bridge.Snapshot.Time.Season == Season.Winter) Frame(2.0);
            Frame(0.1);
            CheckSeason(bridge, renderer, Season.Spring);
            Look(20);
            string looks = string.Join(",", seen.Order());
            Check(stood.IsSupersetOf(["human", "demon", "sheep", "deer", "rabbit"]), $"few stood still to have their shadow looked at ({string.Join(",", stood.Order())})");
            foreach (string look in new[] { "human", "demon", "sheep", "deer", "rabbit" }) Check(seen.Contains(look), $"no {look} seen ({looks})");
            Check(seen.Overlaps(["child", "demonchild"]) && seen.Overlaps(["lamb", "fawn", "kit", "pup"]), $"no young seen ({looks})");

            Check(renderer.FallbackFrames == 0, $"every frame asked for exists ({renderer.FallbackFrames} fell back)");
            long tick = bridge.Snapshot.Tick;
            root.Free();
            string shots = CheckShot();
            CheckAutumn();
            GD.Print($"ART_ACCEPTANCE_PASS tick={tick} looks={looks} bodies={lying} crossing={crossing} sleepers={asleep} shots={shots}");
            GetTree().Quit();
        }
        catch (Exception error)
        {
            GD.PushError(error.ToString());
            GetTree().Quit(1);
        }
    }
}
