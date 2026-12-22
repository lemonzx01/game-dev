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
// nobody is drawn on a building's wall; trees and bushes dress for the season.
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

    private static string LookFor(SimulationBridge bridge, EntityRow row)
    {
        var d = bridge.Details(row.Id.Value)!;
        bool young = d.Stage == LifeStage.Juvenile;
        return row.VisualKey switch
        {
            SpeciesCatalog.Human => young ? "child" : d.Job != Job.Guard ? "human" : d.Weapon == Weapon.Bow ? "archer" : d.Weapon == Weapon.Crossbow ? "crossbow" : "guard",
            SpeciesCatalog.Demon => young ? "demonchild" : "demon",
            SpeciesCatalog.Sheep => young ? "lamb" : "sheep",
            SpeciesCatalog.Deer => young ? "fawn" : "deer",
            SpeciesCatalog.Rabbit => young ? "kit" : "rabbit",
            SpeciesCatalog.Wolf => young ? "pup" : bridge.Adventure(row.Id.Value)!.TamedTo != 0 ? "tamewolf" : "wolf",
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
            Check(meat == 0 ? b.Sprite is null || b.Sprite.EndsWith("_bones") : b.Sprite is not null && !b.Sprite.EndsWith("_bones"),
                $"{when}: #{id} with {meat} meat left is drawn as {b.Sprite}");
        }
        return bodies.Count;
    }

    // Buildings fill their cell: whoever stands on one is drawn before its walls, whoever crosses one is behind them.
    private static int CheckWalls(SimulationBridge bridge, MapRenderer renderer)
    {
        int crossing = 0;
        foreach (var row in Alive(bridge))
        {
            if (row.VisualKey == SpeciesCatalog.Dragon || renderer.BuildingAt(renderer.DrawnFeet(row)) is not { } cell) continue;
            Check(renderer.DepthOf(row) < Iso.Feet(cell.X, cell.Y).Y - 0.01f, $"#{row.Id.Value} is drawn over the wall of the building at {cell}");
            Check(renderer.SpriteOf(row)!.Value.Name.Contains("_walk_"), $"#{row.Id.Value} stands inside the building at {cell}");
            crossing++;
        }
        return crossing;
    }

    private static void CheckSeason(SimulationBridge bridge, MapRenderer renderer, Season expected)
    {
        var time = bridge.Snapshot.Time;
        Check(time.Season == expected && (expected != Season.Winter || time.DayOfSeason >= 3), $"the test means to look in {expected}, it is day {time.DayOfSeason} of {time.Season}");
        var trees = renderer.DecorItems.Select(d => d.Name).Where(n => n.StartsWith("oak_") || n.StartsWith("pine_")).ToArray();
        Check(trees.Length > 1000, $"there are woods ({trees.Length} trees)");
        var wrong = trees.Where(n => n.EndsWith("_winter") != (expected == Season.Winter) || n.Contains("_autumn")).Distinct().ToArray();
        Check(wrong.Length == 0, $"in {expected} there are trees like {string.Join(", ", wrong.Take(5))}");
    }

    // A shot is seen: whoever has just loosed stands with the bow or crossbow gone off. Who takes up a bow is fixed by the
    // world's seed, so this looks for a young world whose first human guard has one.
    private int CheckShot()
    {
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
            int shots = 0;
            for (int round = 0; round < 40; round++)
            {
                if (Alive(bridge).Where(IsArcher).Cast<EntityRow?>().FirstOrDefault() is not { } guard) break;
                int wolves = 0; // on open ground a few cells from the guard
                for (int dy = -4; dy <= 4 && wolves < 2; dy++)
                    for (int dx = -4; dx <= 4 && wolves < 2; dx++)
                        if (Mathf.Max(Mathf.Abs(dx), Mathf.Abs(dy)) == 4 && bridge.SpawnAt(guard.X + dx, guard.Y + dy, SpeciesCatalog.Wolf).Status == "Queued") wolves++;
                for (int i = 0; i < 120; i++)
                {
                    bridge._Process(0.1);
                    renderer._Process(0.1);
                    foreach (var e in bridge.EventsThisFrame)
                    {
                        if (e.Kind != EventKinds.Shot || Alive(bridge).Where(r => r.Id.Value == e.Actor).Cast<EntityRow?>().FirstOrDefault() is not { } shooter || !IsArcher(shooter)) continue;
                        shots++;
                        if (renderer.SpriteOf(shooter)!.Value.Name.EndsWith("_shoot")) { root.Free(); return shots; }
                    }
                }
            }
            throw new Exception($"no shot is seen in the world of seed {seed} ({shots} shots by people)");
        }
        throw new Exception("none of 20 worlds has a human guard with a bow");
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

            // Everyone alive wears the look of what they are, at real size.
            var seen = new HashSet<string>();
            void CheckLooks()
            {
                foreach (var row in Alive(bridge))
                {
                    string look = LookFor(bridge, row);
                    var sprite = renderer.SpriteOf(row)!.Value;
                    bool guardAsleep = look is "archer" or "crossbow" && sprite.Name == "human_sleep";
                    Check(guardAsleep || sprite.Name.StartsWith(look + "_"), $"#{row.Id.Value}, a {look}, is drawn as {sprite.Name}");
                    Check(sprite.Scale == Iso.ArtPixel, $"{sprite.Name} is drawn at {sprite.Scale}");
                    if (sprite.Name.EndsWith("_front_idle") && Metres.TryGetValue(look, out var range))
                    {
                        float metres = renderer.DrawnBounds(row)!.Value.Size.Y / (Iso.TileW / 6);
                        Check(metres >= range.Low && metres <= range.High, $"a {look} is {metres:F2} m tall");
                    }
                    seen.Add(look);
                }
            }
            for (int i = 0; i < 40; i++) { Frame(2.0); CheckLooks(); } // 80 s: 800 ticks, across several cache refreshes
            int crossing = 0;
            for (int i = 0; i < 2000; i++) { Frame(0.1); crossing += CheckWalls(bridge, renderer); }
            Check(crossing > 0, "somebody walked past a building");

            // The dead, now, after a load and two days later.
            int lying = CheckBodies(bridge, renderer, "opening");
            Check(lying > 0, "somebody died lately");
            string save = ProjectSettings.GlobalizePath("user://art_acceptance.fws");
            bridge.SaveTo(save);
            bridge.LoadFrom(save);
            Frame(0);
            Check(CheckBodies(bridge, renderer, "after a load") == lying, "the bodies are back after a load");
            for (int i = 0; i < bridge.CarcassDecayTicks / 20; i++) Frame(2.0);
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
            for (int i = 0; i < 20; i++) { Frame(2.0); CheckLooks(); }
            string looks = string.Join(",", seen.Order());
            foreach (string look in new[] { "human", "demon", "sheep", "deer", "rabbit" }) Check(seen.Contains(look), $"no {look} seen ({looks})");
            Check(seen.Overlaps(["child", "demonchild"]) && seen.Overlaps(["lamb", "fawn", "kit", "pup"]), $"no young seen ({looks})");

            int shots = CheckShot();
            Check(renderer.FallbackFrames == 0, $"every frame asked for exists ({renderer.FallbackFrames} fell back)");
            GD.Print($"ART_ACCEPTANCE_PASS tick={bridge.Snapshot.Tick} looks={looks} bodies={lying} crossing={crossing} sleepers={asleep} shots={shots}");
            GetTree().Quit();
        }
        catch (Exception error)
        {
            GD.PushError(error.ToString());
            GetTree().Quit(1);
        }
    }
}
