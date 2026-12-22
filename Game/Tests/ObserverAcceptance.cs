using System;
using System.Linq;
using FantasyWorld.Simulation;
using Game.Integration;
using Game.Presentation;
using Godot;

namespace Game.Tests;

// T008 acceptance: inspect and follow any living entity; tracking doesn't affect the simulation; dead history is
// retained; pause / single-step / speed work; the feed reports real deaths. Run headless:
//   godot --headless --path Game res://Tests/ObserverAcceptance.tscn
public partial class ObserverAcceptance : Node
{
    public override void _Ready() => CallDeferred(MethodName.Run);

    private static void Check(bool ok, string message)
    {
        if (!ok) throw new Exception(message);
    }

    private void Run()
    {
        try
        {
            var scene = GD.Load<PackedScene>("res://Presentation/Main.tscn");
            Node Make() { var n = scene.Instantiate(); AddChild(n); return n; }
            var observed = Make();
            var reference = Make();
            var a = observed.GetNode<SimulationBridge>("SimulationBridge");
            var b = reference.GetNode<SimulationBridge>("SimulationBridge");
            var observer = observed.GetNode<ObserverController>("Observer");
            var camera = observed.GetNode<CameraController>("Camera2D");
            var inspector = observed.GetNode<InspectorPanel>("UI/Inspector");
            var feed = observed.GetNode<EventFeed>("UI/Feed");
            var renderer = observed.GetNode<MapRenderer>("MapRenderer");

            void Frame(double dt)
            {
                a._Process(dt); b._Process(dt);
                renderer._Process(dt); observer._Process(dt); feed._Process(dt); inspector._Process(dt); // the scene's order
            }

            Frame(1.0); // tick 10: starter herd placed and moving
            int live = a.Snapshot.Chunks.Sum(c => c.Length);
            Check(live >= 100, $"starter population present ({live})");

            // UX1: creatures sharing a cell stand apart (up to one per slot).
            var shared = a.Snapshot.Chunks.SelectMany(c => c).GroupBy(r => (r.X, r.Y)).Where(g => g.Count() > 1).ToList();
            Check(shared.Count > 0, "some creatures share a cell");
            Check(shared.All(g => g.Select(r => renderer.SlotOf(r.Id.Value)).Distinct().Count() == Math.Min(g.Count(), MapRenderer.SlotCount)), "creatures on one cell stand apart");

            // Inspect and follow a living entity.
            var target = a.Snapshot.Chunks.SelectMany(c => c).First(r => r.LifeState == LifeStates.Alive);
            // ISO: a click hits the sprite where it is drawn, including its head, not just a point near its cell.
            var drawn = renderer.DrawnBounds(target);
            Check(drawn is { } box && box.Size.Y >= 5, "the target is drawn as a sprite");
            foreach (var point in new[] { drawn!.Value.GetCenter(), drawn.Value.Position + new Vector2(drawn.Value.Size.X / 2, 1) })
            {
                long picked = observer.PickAt(point);
                Check(picked == target.Id.Value || a.Snapshot.Chunks.SelectMany(c => c).Any(r => r.Id.Value == picked && renderer.DrawnBounds(r) is { } other
                    && other.HasPoint(point) && renderer.DrawnFeet(r).Y >= renderer.DrawnFeet(target).Y), $"click at {point} picks the animal drawn there (or one drawn in front of it)");
            }
            observer.Select(target.Id.Value);
            observer.SetFollow(true);
            camera.Zoom = new Vector2(2, 2);
            for (int i = 0; i < 5; i++)
            {
                Frame(0.5);
                if (observer.SelectedRow() is { } row)
                    Check(camera.Position == renderer.DrawnFeet(row), "camera follows the selection where it is drawn");
            }
            string text = inspector.Describe(target.Id.Value);
            Check(text.Contains(Names.Species(a, target.VisualKey)) && text.Contains("ความหิว") && text.Contains("นิสัย"), "inspector shows identity, vitals and mind");
            Check(a.StateHash() == b.StateHash(), "selecting, following and zooming did not change the simulation");

            // Pause, single step and speed on the observed instance only, then resync the reference.
            observer.TogglePause();
            long t0 = a.Snapshot.Tick;
            a._Process(1.0); // observed instance only; the reference keeps its own pace and is resynced below
            Check(a.Snapshot.Tick == t0, "paused: no ticks");
            observer.StepOnce();
            a._Process(0.0);
            Check(a.Snapshot.Tick == t0 + 1, "single step advances exactly one tick");
            // UX1 review: a step taken while paused is walked on screen too, and pressing F while paused shows at once.
            renderer._Process(1.0);
            Check(a.Snapshot.Chunks.SelectMany(c => c).All(r => renderer.DrawnFeet(r).DistanceTo(Iso.Feet(r.X, r.Y)) < 30), "everyone is drawn on their own cell after a paused step");
            foreach (bool follow in new[] { false, true })
            {
                observer.SetFollow(follow);
                inspector._Process(0);
                Check(inspector.Text.Contains("[กำลังติดตาม]") == follow, "following shows while paused");
            }
            // One notch out and one in comes back to where it was, with the names still showing.
            camera.Zoom = new Vector2(2, 2);
            foreach (var wheel in new[] { MouseButton.WheelDown, MouseButton.WheelUp })
                camera._UnhandledInput(new InputEventMouseButton { ButtonIndex = wheel, Pressed = true });
            Check(Mathf.IsEqualApprox(camera.Zoom.X, 2f), $"the wheel undoes itself ({camera.Zoom.X})");
            // What the panel says about one creature does not depend on which one is selected.
            var other2 = a.Snapshot.Chunks.SelectMany(c => c).First(r => r.LifeState == LifeStates.Alive && r.Id.Value != observer.SelectedId && r.Action != observer.SelectedRow()!.Value.Action);
            string unselected = inspector.Describe(other2.Id.Value);
            long chosen = observer.SelectedId;
            observer.Select(other2.Id.Value);
            observer.SetFollow(false);
            Check(inspector.Describe(other2.Id.Value) == unselected, "the panel describes the creature asked for");
            observer.Select(chosen);
            // Panning lets go of the creature that is followed.
            observer.SetFollow(true);
            Input.ActionPress("ui_left");
            observer._Process(0);
            Input.ActionRelease("ui_left");
            Check(!observer.Following, "an arrow key stops following");
            observer.SetSpeed(4);
            Check(!a.Clock.Paused, "choosing a speed resumes");
            a._Process(0.1);
            Check(a.Snapshot.Tick == t0 + 1 + 4, "speed x4");
            observer.SetSpeed(1);
            // At x8 a step can fit in a single frame: whoever changes cells is drawn walking all the same.
            observer.SetSpeed(8);
            renderer._Process(1); // it has not drawn the ticks just run: a step out and back in them leaves nothing to walk
            int walkers = 0;
            for (int i = 0; i < 60; i++)
            {
                var before = a.Snapshot.Chunks.SelectMany(c => c).ToDictionary(r => r.Id.Value, r => (r.X, r.Y));
                a._Process(1 / 60.0);
                renderer._Process(1 / 60.0);
                foreach (var r in a.Snapshot.Chunks.SelectMany(c => c).Where(r => r.LifeState == LifeStates.Alive && before.TryGetValue(r.Id.Value, out var was) && was != (r.X, r.Y)))
                {
                    walkers++;
                    Check(renderer.SpriteOf(r)!.Value.Name.Contains("_walk_"), $"#{r.Id.Value} slides as {renderer.SpriteOf(r)!.Value.Name} (frame {i}, tick {a.Snapshot.Tick})");
                }
            }
            Check(walkers > 20, $"creatures walked ({walkers})");
            observer.SetSpeed(1);
            while (b.Snapshot.Tick < a.Snapshot.Tick) b._Process(0.1);
            Check(b.Snapshot.Tick == a.Snapshot.Tick && a.StateHash() == b.StateHash(), "host pacing never changes outcomes");

            // Run until a death; dead history stays inspectable.
            long deadId = 0;
            for (int i = 0; i < 1500 && deadId == 0; i++)
            {
                Frame(1.0);
                foreach (var e in a.EventsThisFrame)
                    if (e.Kind == EventKinds.EntityDied) { deadId = e.Target; break; }
            }
            Check(deadId != 0, "an animal died within the run");
            Check(feed.Lines.Any(l => l.Contains("ตาย") || l.Contains("เสียชีวิต")), "feed reports the death");
            observer.Select(deadId);
            Frame(1.0);
            string dead = inspector.Describe(deadId);
            Check(dead.Contains(Names.IsPerson(a.Details(deadId)!.SpeciesKey) ? "เสียชีวิตแล้ว" : "ตายแล้ว") && a.Details(deadId)!.DeathTick is not null, "dead entity's history retained in the inspector");
            // UX1 review: nobody's panel has a dangling separator, an empty line or the same line twice, dead or alive, and an
            // animal that refused its first meal is not said to trust anyone.
            for (long id = 1; a.Details(id) is not null; id++)
            {
                string panel = inspector.Describe(id).Replace("\r", "");
                var panelLines = panel.Split('\n');
                Check(panelLines.All(l => l.Trim().Length > 0 && !l.TrimEnd().EndsWith('·')) && panelLines.Distinct().Count() == panelLines.Length, $"clean panel for #{id}:\n{panel}");
                Check(a.Adventure(id) is not { Trust: 0, TamedTo: 0 } || !panel.Contains("เริ่มไว้ใจ"), $"no trust yet for #{id}");
                Check(a.Adventure(id) is not { TamedTo: > 0, TamerId: > 0 } pet || panel.Split("ผูกพันกับ" + Names.Of(a, pet.TamerId)).Length <= 2, $"the tamer is named once for #{id}:\n{panel}");
            }
            Check(a.StateHash() == b.StateHash(), "observer actions over the whole run left the simulation identical");

            GD.Print($"T008_ACCEPTANCE_PASS tick={a.Snapshot.Tick} live={a.Snapshot.Chunks.Sum(c => c.Length)} dead=#{deadId}");
            GetTree().Quit();
        }
        catch (Exception error)
        {
            GD.PushError(error.ToString());
            GetTree().Quit(1);
        }
    }
}
