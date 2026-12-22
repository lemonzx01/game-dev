using System;
using System.Collections.Generic;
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

    private async void Run()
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

            // In God mode a click places things, so the panels and the gaps between buttons must keep theirs.
            foreach (string path in new[] { "UI/Hotbar", "UI/Alerts", "UI/Hotbar/GodLabel", "UI/Inspector", "UI/Feed", "UI/Towns", "UI/DebugLabel" })
                Check(root.GetNode<Control>(path).MouseFilter == Control.MouseFilterEnum.Stop, $"clicks fall through {path}");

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

            // Real input: a click on the map places one, the same click on a panel does not, and the wheel zooms over both.
            // Headless the window is 64 px wide, so it is scaled to the game's own size; and the mouse stays where it is
            // whatever the event says, so the view is moved until it points at a free cell.
            var window = GetWindow();
            (window.ContentScaleMode, window.ContentScaleSize) = (Window.ContentScaleModeEnum.CanvasItems, new Vector2I(1152, 648));
            var camera = root.GetNode<Camera2D>("Camera2D");
            var (home, homeZoom) = (camera.Position, camera.Zoom);
            var screen = GetViewport().GetVisibleRect().Size;
            camera.ForceUpdateScroll();
            camera.Position += Iso.Feet(gx, gy) - god.GetGlobalMousePosition();
            camera.ForceUpdateScroll();
            Check(Iso.CellAt(god.GetGlobalMousePosition()) == new Vector2I(gx, gy), $"the mouse points at {Iso.CellAt(god.GetGlobalMousePosition())}");
            void Mouse(Vector2 at, MouseButton button)
            {
                GetViewport().PushInput(new InputEventMouseButton { Position = at, GlobalPosition = at, ButtonIndex = button, Pressed = true }, true);
                GetViewport().PushInput(new InputEventMouseButton { Position = at, GlobalPosition = at, ButtonIndex = button, Pressed = false }, true);
            }
            int Alive() => bridge.Snapshot.Chunks.Sum(c => c.Count(r => r.LifeState == LifeStates.Alive));
            var panel = root.GetNode<Label>("UI/DebugLabel").GetGlobalRect();
            int living = Alive();
            Mouse(panel.GetCenter(), MouseButton.Left);
            Frame(0.1);
            Check(Alive() == living, $"a click on the top line ({panel}) placed something");
            Mouse(screen * new Vector2(0.5f, 0.5f), MouseButton.Left);
            Frame(0.1);
            Check(Alive() == living + 1, $"a click on the map places one ({living} -> {Alive()})");
            // The bar: the gaps between its buttons and rows keep a click; the map beside a short row does not lose one.
            bridge.Clock.Paused = true;
            for (int i = 0; i < 3; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); // containers place their rows
            bridge.Clock.Paused = false;
            var water = bar.Find("น้ำ")!.GetGlobalRect();
            var line = bar.Find("น้ำ")!.GetParent<Control>().GetGlobalRect();
            var beside = new Vector2(line.End.X + 20, line.GetCenter().Y);
            Check(bar.GetGlobalRect().HasPoint(beside), $"the row of grounds is shorter than the bar ({line} in {bar.GetGlobalRect()})");
            foreach (var (at, newcomers, what) in new[] { (new Vector2(water.Position.X - 2, water.GetCenter().Y), 0, "between two buttons"),
                (new Vector2(line.Position.X + 40, line.End.Y + 1), 0, "between two rows"), (new Vector2(line.Position.X + 40, line.End.Y + 3), 0, "between two rows"), (beside, 1, "beside a short row") })
            {
                living = Alive();
                Mouse(at, MouseButton.Left);
                Frame(0.1);
                Check(Alive() == living + newcomers, $"a click {what} at {at} placed {Alive() - living}");
            }
            Mouse(panel.GetCenter(), MouseButton.WheelUp);
            Check(camera.Zoom.X > homeZoom.X, "the wheel zooms over a panel");
            (camera.Position, camera.Zoom) = (home, homeZoom);
            camera.ForceUpdateScroll();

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

            // Loading before anything was saved says so, in one short line.
            Directory.CreateDirectory(dir);
            god.SavePathOverride = Path.Combine(dir, "nothing.fws");
            god.QuickLoad();
            Check(feed.Lines.Last() == "ยังไม่มีเกมที่บันทึกไว้", "no save yet");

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

            // UX2 review: a sheep with a lower id walks onto a cell where all seven places are taken. It shares one; those who
            // were there stay put, now and on the following ticks.
            bool Free(int x, int y) => map.Cells[y * map.Width + x] == Terrain.Grass && !bridge.Snapshot.Chunks.SelectMany(c => c).Any(q => Math.Max(Math.Abs(q.X - x), Math.Abs(q.Y - y)) < 9);
            int full = Enumerable.Range(0, map.Cells.Length - 1).First(c => c % map.Width < map.Width - 1 && Free(c % map.Width, c / map.Width) && Free(c % map.Width + 1, c / map.Width));
            int fx = full % map.Width, fy = full / map.Width;
            EntityRow[] On(int x, int y) => bridge.Snapshot.Chunks.SelectMany(c => c).Where(q => q.X == x && q.Y == y).ToArray();
            bridge.SpawnAt(fx + 1, fy, SpeciesCatalog.Sheep);
            Frame(0.1);
            long walker = On(fx + 1, fy).Single().Id.Value;
            bridge.PossessEntity(walker);
            Frame(0.1);
            for (int i = 0; i < MapRenderer.SlotCount; i++) bridge.SpawnAt(fx, fy, SpeciesCatalog.Sheep);
            Frame(0.1);
            var places = On(fx, fy).ToDictionary(q => q.Id.Value, q => renderer.SlotOf(q.Id.Value));
            Check(places.Count == MapRenderer.SlotCount && places.Values.Distinct().Count() == MapRenderer.SlotCount && places.Keys.Min() > walker, $"seven sheep, seven places ({places.Count})");
            bridge.MoveBody(-1, 0);
            bool shared = false;
            for (int i = 0; i < 4; i++)
            {
                Frame(0.1);
                var there = On(fx, fy);
                shared |= there.Length > MapRenderer.SlotCount;
                foreach (var q in there)
                    Check(!places.TryGetValue(q.Id.Value, out int place) || renderer.SlotOf(q.Id.Value) == place, $"#{q.Id.Value} was moved aside by #{walker}");
                foreach (long gone in places.Keys.Except(there.Select(q => q.Id.Value)).ToArray()) places.Remove(gone);
            }
            Check(shared, "the eighth sheep came onto the full cell");
            bridge.ReleaseBody();
            Frame(0.1);

            // UX1 review: creatures crowd one cell, three to a place, and drift apart: whenever a cell has room, each has its own.
            for (int i = 0; i < 3 * MapRenderer.SlotCount; i++) bridge.SpawnAt(gx, gy, SpeciesCatalog.Sheep);
            int crowd = 0;
            bool thinnedOut = false;
            Dictionary<long, (int X, int Y, int Slot)> alone = []; // who had a place to themselves a tick ago
            for (int i = 0; i < 600; i++)
            {
                Frame(0.1);
                foreach (var cell in bridge.Snapshot.Chunks.SelectMany(c => c).GroupBy(r => (r.X, r.Y)))
                {
                    crowd = Math.Max(crowd, cell.Count());
                    thinnedOut |= crowd > MapRenderer.SlotCount && cell.Count() is > 1 and <= 7;
                    Check(cell.Select(r => renderer.SlotOf(r.Id.Value)).Distinct().Count() == Math.Min(cell.Count(), MapRenderer.SlotCount), $"places shared on {cell.Key} with {cell.Count()} there");
                }
                var now = bridge.Snapshot.Chunks.SelectMany(c => c).ToDictionary(r => r.Id.Value, r => (r.X, r.Y, Slot: renderer.SlotOf(r.Id.Value)));
                foreach (var (id, was) in alone)
                    Check(!now.TryGetValue(id, out var at) || (at.X, at.Y) != (was.X, was.Y) || at.Slot == was.Slot, $"#{id} stayed on its cell and was moved aside");
                alone = now.GroupBy(p => p.Value).Where(g => g.Count() == 1).ToDictionary(g => g.First().Key, g => g.Key);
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

            // Two towns founded while the game is paused do not get the same name.
            bridge.Clock.Paused = true;
            god.Select(GodTools.Tool.Settlement);
            int settled = bridge.Settlements().Count;
            var open = Enumerable.Range(0, map.Cells.Length).Where(c => map.Cells[c] == Terrain.Grass && !Occupied(bridge, c % map.Width, c / map.Width)).ToArray();
            god.ApplyAt(open[0] % map.Width, open[0] / map.Width);
            god.ApplyAt(open[^1] % map.Width, open[^1] / map.Width);
            Check(bridge.PendingTownNames.Count() == 2 && bridge.PendingTownNames.Distinct().Count() == 2, $"names of waiting towns: {string.Join(", ", bridge.PendingTownNames)}");
            // Nor after a save and a load before their tick has come.
            string[] waiting = bridge.PendingTownNames.Order().ToArray();
            bridge.SaveTo(Path.Combine(dir, "waiting.fws"));
            bridge.LoadFrom(Path.Combine(dir, "waiting.fws"));
            Check(bridge.PendingTownNames.Order().SequenceEqual(waiting), $"names of waiting towns after a load: {string.Join(", ", bridge.PendingTownNames)}");
            bridge.Clock.Paused = false;
            Frame(0.1);
            Check(bridge.Settlements().Count == settled + 2 && !bridge.PendingTownNames.Any(), "both towns founded");

            // A corrupt save is refused and the running world is untouched.
            File.WriteAllBytes(Path.Combine(dir, "bad.fws"), [1, 2, 3, 4]);
            god.SavePathOverride = Path.Combine(dir, "bad.fws");
            string before = bridge.StateHash();
            god.QuickLoad();
            Check(bridge.StateHash() == before && feed.Lines.Any(l => l.StartsWith("โหลดไม่สำเร็จ")), "corrupt save refused");

            // A good save that something else has open is not called broken.
            god.SavePathOverride = Path.Combine(dir, "waiting.fws");
            using (File.Open(god.SavePathOverride, FileMode.Open, System.IO.FileAccess.Read, FileShare.None)) god.QuickLoad();
            Check(feed.Lines.Last().Contains("เปิดไฟล์ไม่ได้") && bridge.StateHash() == before, $"a locked save: {feed.Lines.Last()}");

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
