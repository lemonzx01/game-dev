using System;
using System.IO;
using System.Linq;
using FantasyWorld.Simulation;
using Game.Integration;
using Game.Presentation;
using Godot;

namespace Game.Tests;

// T018 playable-build acceptance: God tools go through validated commands; terrain edits refresh the view; in-game
// save/load restores the exact world and continues identically; a corrupt save leaves the world untouched.
//   godot --headless --path Game res://Tests/GodToolsAcceptance.tscn
public partial class GodToolsAcceptance : Node
{
    public override void _Ready() => CallDeferred(MethodName.Run);

    private static void Check(bool ok, string message)
    {
        if (!ok) throw new Exception(message);
    }

    private void Run()
    {
        string dir = Path.Combine(Path.GetTempPath(), "fws-god-" + Guid.NewGuid().ToString("N"));
        try
        {
            var root = GD.Load<PackedScene>("res://Presentation/Main.tscn").Instantiate();
            root.GetNode<SimulationBridge>("SimulationBridge").StarterAnimals = 0;
            AddChild(root);
            var bridge = root.GetNode<SimulationBridge>("SimulationBridge");
            var god = root.GetNode<GodTools>("GodTools");
            var feed = root.GetNode<EventFeed>("UI/Feed");
            var renderer = root.GetNode<MapRenderer>("MapRenderer");
            var observer = root.GetNode<ObserverController>("Observer");
            void Frame(double dt) { bridge._Process(dt); feed._Process(dt); renderer._Process(dt); observer._Process(dt); }
            Frame(0.1);

            // UX2: the bar's buttons do what the keys do, and follow the keys.
            var bar = root.GetNode<Hotbar>("UI/Hotbar");
            void Press(string text) { bar.Find(text)!.EmitSignal(BaseButton.SignalName.Pressed); bar._Process(0); }
            Press("หยุด");
            Check(bridge.Clock.Paused && bar.Find("หยุด")!.ButtonPressed, "pause button");
            Press("x4");
            Check(!bridge.Clock.Paused && bridge.Clock.Speed == 4 && bar.Find("x4")!.ButtonPressed, "speed button resumes");
            observer.SetSpeed(1);
            Check(!bar.Find("มังกร")!.IsVisibleInTree(), "powers hidden outside God mode");
            Press("พลังพระเจ้า (G)");
            Press("มังกร");
            Check(god.Enabled && god.CurrentSpecies == SpeciesCatalog.Dragon && bar.Find("มังกร")!.ButtonPressed, "spawn button");
            Press("น้ำ");
            Check(god.Current == GodTools.Tool.Terrain && god.CurrentTerrain == Terrain.Water && !bar.Find("มังกร")!.ButtonPressed, "terrain button");
            god.Toggle();
            god.Select(GodTools.Tool.Spawn);

            // Spawn: God mode off does nothing; on, a wolf is placed through a command.
            Check(god.ApplyAt(1, 1) is null, "tools inactive outside God mode");
            god.Toggle();
            god.Select(GodTools.Tool.Spawn);
            while (god.CurrentSpecies != SpeciesCatalog.Wolf) god.CycleOption();
            var map = bridge.Map;
            int grass = Enumerable.Range(0, map.Cells.Length).First(c => map.Cells[c] == Terrain.Grass && !Occupied(bridge, c % map.Width, c / map.Width));
            int gx = grass % map.Width, gy = grass / map.Width;
            Check(god.ApplyAt(gx, gy)!.Status == "Queued", "spawn queued");
            Frame(0.1);
            var wolf = bridge.Snapshot.Chunks.SelectMany(c => c).Single(r => r.VisualKey == SpeciesCatalog.Wolf);
            Check(wolf.X == gx && wolf.Y == gy, "wolf placed on the clicked tile");
            Check(feed.Lines.Any(l => l.Contains("คุณเสกหมาป่า")), "feed reports the spawn");

            // Terrain brush: water on a mountain tile (no resources there); the view refreshes.
            god.Select(GodTools.Tool.Terrain);
            while (god.CurrentTerrain != Terrain.Water) god.CycleOption();
            int mountain = Enumerable.Range(0, map.Cells.Length).First(c => map.Cells[c] == Terrain.Mountain);
            int mx = mountain % map.Width, my = mountain / map.Width;
            int revision = bridge.MapRevision;
            god.ApplyAt(mx, my);
            Frame(0.1);
            Check(bridge.Map.At(mx, my) == Terrain.Water && bridge.MapRevision > revision && renderer.BuiltRevision == bridge.MapRevision, "terrain painted and texture rebuilt");

            // A command the world refuses is reported, not applied.
            while (god.CurrentTerrain != Terrain.Mountain) god.CycleOption();
            var row = bridge.Snapshot.Chunks.SelectMany(c => c).First();
            god.ApplyAt(row.X, row.Y);
            Frame(0.1);
            Check(feed.Lines.Any(l => l.Contains("ไม่ได้: มีบางอย่างอยู่ตรงนั้น")) && bridge.Map.At(row.X, row.Y) != Terrain.Mountain, "occupied tile refused");

            // Save, continue, load: exact restore and identical continuation.
            Directory.CreateDirectory(dir);
            god.SavePathOverride = Path.Combine(dir, "quick.fws");
            observer.Select(wolf.Id.Value);
            god.QuickSave();
            long savedTick = bridge.Snapshot.Tick;
            string savedHash = bridge.StateHash();
            for (int i = 0; i < 5; i++) Frame(1.0);
            string later = bridge.StateHash();
            long laterTick = bridge.Snapshot.Tick;
            god.QuickLoad();
            Frame(0.0);
            Check(bridge.Snapshot.Tick == savedTick && bridge.StateHash() == savedHash, "load restores the saved world");
            Check(feed.Lines.Count == 1 && feed.Lines.First() == "โหลดเกมแล้ว", "the feed forgets the replaced world");
            Check(observer.SelectedId == 0 && bridge.EventsThisFrame.IsEmpty, "selection and old events dropped on load");
            Check(bridge.Map.At(mx, my) == Terrain.Water && renderer.BuiltRevision == bridge.MapRevision, "loaded terrain shown");
            while (bridge.Snapshot.Tick < laterTick) Frame(1.0);
            Check(bridge.StateHash() == later, "continuation after load is identical");

            // UX1 review: two worlds saved at the same tick with one creature on different cells: the view must not keep the first.
            var spots = Enumerable.Range(0, map.Cells.Length).Where(c => map.Cells[c] == Terrain.Grass && !Occupied(bridge, c % map.Width, c / map.Width)).ToArray();
            int[] placed = [spots[0], spots[^1]];
            string baseSave = Path.Combine(dir, "base.fws");
            bridge.SaveTo(baseSave);
            foreach (int k in new[] { 0, 1 })
            {
                bridge.LoadFrom(baseSave);
                bridge.SpawnAt(placed[k] % map.Width, placed[k] / map.Width, SpeciesCatalog.Sheep);
                Frame(0.1);
                bridge.SaveTo(Path.Combine(dir, $"world{k}.fws"));
            }
            bridge.Clock.Paused = true;
            foreach (int k in new[] { 0, 1 })
            {
                bridge.LoadFrom(Path.Combine(dir, $"world{k}.fws"));
                Frame(0.0);
                var lone = bridge.Snapshot.Chunks.SelectMany(c => c).OrderBy(r => r.Id.Value).Last();
                Check(renderer.DrawnFeet(lone).DistanceTo(Iso.Feet(lone.X, lone.Y)) < 30 && observer.PickAt(renderer.DrawnBounds(lone)!.Value.GetCenter()) == lone.Id.Value,
                    $"world {k}: the sheep is drawn and picked on its own cell");
            }
            bridge.Clock.Paused = false;

            // UX1 review: ten creatures crowd one cell and drift apart: whenever a cell has room, each has its own place.
            for (int i = 0; i < 10; i++) bridge.SpawnAt(gx, gy, SpeciesCatalog.Sheep);
            int crowd = 0;
            bool thinnedOut = false;
            for (int i = 0; i < 600; i++)
            {
                Frame(0.1);
                foreach (var cell in bridge.Snapshot.Chunks.SelectMany(c => c).GroupBy(r => (r.X, r.Y)))
                {
                    crowd = Math.Max(crowd, cell.Count());
                    thinnedOut |= crowd > MapRenderer.SlotCount && cell.Count() is > 1 and <= 7;
                    Check(cell.Select(r => renderer.SlotOf(r.Id.Value)).Distinct().Count() == Math.Min(cell.Count(), MapRenderer.SlotCount), $"places shared on {cell.Key} with {cell.Count()} there");
                }
            }
            Check(crowd > MapRenderer.SlotCount && thinnedOut, $"the crowd formed and thinned out ({crowd})");

            // UX1 review: of two sprites level with each other, the click takes the one drawn last.
            for (int i = 0; i < 3; i++) bridge.SpawnAt(gx, gy, SpeciesCatalog.Dragon);
            Frame(0.1);
            var dragons = bridge.Snapshot.Chunks.SelectMany(c => c).Where(r => r.VisualKey == SpeciesCatalog.Dragon).OrderBy(r => r.Id.Value).ToList();
            var level = (from p in dragons from q in dragons
                         where p.Id.Value < q.Id.Value && renderer.DrawnFeet(p).Y == renderer.DrawnFeet(q).Y && renderer.DrawnBounds(p)!.Value.Intersects(renderer.DrawnBounds(q)!.Value)
                         select (Back: p, Front: q)).ToList();
            Check(level.Count > 0, "two dragons stand level and overlap");
            var both = renderer.DrawnBounds(level[0].Back)!.Value.Intersection(renderer.DrawnBounds(level[0].Front)!.Value);
            long clicked = observer.PickAt(new Vector2(both.GetCenter().X, both.Position.Y + 1));
            Check(clicked != level[0].Back.Id.Value, $"the click took the dragon behind (#{clicked})");

            // A corrupt save is refused and the running world is untouched.
            File.WriteAllBytes(Path.Combine(dir, "bad.fws"), [1, 2, 3, 4]);
            god.SavePathOverride = Path.Combine(dir, "bad.fws");
            string before = bridge.StateHash();
            god.QuickLoad();
            Check(bridge.StateHash() == before && feed.Lines.Any(l => l.StartsWith("โหลดไม่สำเร็จ")), "corrupt save refused");

            GD.Print($"GODTOOLS_ACCEPTANCE_PASS tick={bridge.Snapshot.Tick}");
            GetTree().Quit();
        }
        catch (Exception error)
        {
            GD.PushError(error.ToString());
            GetTree().Quit(1);
        }
        finally
        {
            if (Directory.Exists(dir)) Directory.Delete(dir, recursive: true);
        }
    }

    private static bool Occupied(SimulationBridge bridge, int x, int y) =>
        bridge.Snapshot.Chunks.SelectMany(c => c).Any(r => r.X == x && r.Y == y);
}
