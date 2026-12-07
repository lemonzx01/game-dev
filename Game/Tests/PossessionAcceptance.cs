using System;
using System.Linq;
using FantasyWorld.Simulation;
using Game.Integration;
using Game.Presentation;
using Godot;

namespace Game.Tests;

// T020 acceptance: spawn the dragon with the God tools, take it over with P, walk, attack, rest, leave with X.
//   godot --headless --path Game res://Tests/PossessionAcceptance.tscn
public partial class PossessionAcceptance : Node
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
            var root = GD.Load<PackedScene>("res://Presentation/Main.tscn").Instantiate();
            root.GetNode<SimulationBridge>("SimulationBridge").StarterAnimals = 0;
            AddChild(root);
            var bridge = root.GetNode<SimulationBridge>("SimulationBridge");
            var god = root.GetNode<GodTools>("GodTools");
            var feed = root.GetNode<EventFeed>("UI/Feed");
            var observer = root.GetNode<ObserverController>("Observer");
            var player = root.GetNode<PossessionController>("Possession");
            var label = root.GetNode<Label>("UI/PlayerLabel");
            void Frame(double dt) { bridge._Process(dt); feed._Process(dt); observer._Process(dt); player._Process(dt); }
            void Press(Key k) => player._UnhandledInput(new InputEventKey { Keycode = k, PhysicalKeycode = k, Pressed = true });
            EntityRow Row(long id) => bridge.Snapshot.Chunks.SelectMany(c => c).Single(r => r.Id.Value == id);
            Frame(0.1);

            var map = bridge.Map;
            bool Open(int c) => map.Cells[c] == Terrain.Grass && map.Cells[c + 1] == Terrain.Grass && map.Cells[c + 2] == Terrain.Grass;
            int cell = Enumerable.Range(map.Width * 2, map.Cells.Length - map.Width * 4).First(Open);
            int x = cell % map.Width, y = cell / map.Width;
            god.Toggle();
            god.Select(GodTools.Tool.Spawn);
            while (god.CurrentSpecies != SpeciesCatalog.Dragon) god.CycleOption();
            god.ApplyAt(x, y);
            Frame(0.1);
            long dragon = bridge.Snapshot.Chunks.SelectMany(c => c).Single(r => r.VisualKey == SpeciesCatalog.Dragon).Id.Value;

            Press(Key.P);
            Check(feed.Lines.Any(l => l.Contains("Click a creature first")), "P without a selection explains itself");
            observer.Select(dragon);
            Press(Key.P);
            Frame(0.1);
            Frame(0.1);
            Check(bridge.PossessedId == dragon && label.Visible && label.Text.Contains("PLAYING Dragon"), "playing the dragon");
            Check(god.Locked && !god.Enabled && observer.Following && observer.SelectedId == dragon, "God tools off, camera follows");
            god.Toggle();
            Check(!god.Enabled, "G does nothing while playing");

            int startX = Row(dragon).X;
            player.Walk(1, 0);
            player.Walk(1, 0); // only one may wait
            Frame(0.1);
            Check(Row(dragon).X == startX + 1, "one step");

            // A sheep right beside the dragon, placed by a God command from the bridge.
            var here = Row(dragon);
            bridge.SpawnAt(here.X + 1, here.Y, SpeciesCatalog.Sheep);
            Frame(0.1);
            Press(Key.R);
            Frame(0.1);
            Check(feed.Lines.Any(l => l.Contains($"#{dragon} attacked")), "the dragon attacks what is beside it");
            Press(Key.Z);
            Frame(0.1);
            Press(Key.T);
            Check(feed.Lines.Any(l => l.Contains("Firebolt: nothing in reach")), "a dragon has no spells");

            Press(Key.X);
            Frame(0.1);
            Check(bridge.PossessedId == 0 && !label.Visible && !god.Locked, "left");
            for (int i = 0; i < 20; i++) Frame(1.0);
            Check(bridge.Details(dragon)!.LifeState == LifeStates.Alive, "the same dragon lives on");

            Check(!feed.Lines.Any(l => l.Contains("God Move") || l.Contains("God Interact")), "walking does not flood the feed");

            GD.Print($"POSSESSION_ACCEPTANCE_PASS tick={bridge.Snapshot.Tick}");
            GetTree().Quit();
        }
        catch (Exception error)
        {
            GD.PushError(error.ToString());
            GetTree().Quit(1);
        }
    }
}
