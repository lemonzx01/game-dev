using System;
using System.Collections.Generic;
using Game.Integration;
using Game.Presentation;
using Godot;

namespace Game.Tests;

public partial class PresentationAcceptance : Node
{
    public override void _Ready() => CallDeferred(MethodName.Run);

    private void Run()
    {
        try
        {
            var scene = GD.Load<PackedScene>("res://Presentation/Main.tscn");
            var world = scene.Instantiate();
            world.GetNode<SimulationBridge>("SimulationBridge").StarterAnimals = 0; // T007 checks one entity
            AddChild(world);
            var bridge = world.GetNode<SimulationBridge>("SimulationBridge");
            bridge._Process(0.1);
            var firstHash = bridge.StateHash();
            if (bridge.Snapshot.Tick != 1 || bridge.PreviousSnapshot.Tick != 0 ||
                bridge.Snapshot.Chunks[0].Length != 1 || bridge.EventCursor != 1 ||
                bridge.EventsThisFrame[0].Kind != FantasyWorld.Simulation.EventKinds.CommandApplied)
                throw new Exception("Spawn, snapshot or event cursor mismatch");
            // ISO: one projection for everything. The ground tiles sit exactly where Iso puts cell centres (corners
            // included), and screen -> cell -> screen round-trips, so creatures, clicks and God tools line up with the map.
            var renderer = world.GetNode<MapRenderer>("MapRenderer");
            var size = new Vector2I(bridge.Map.Width, bridge.Map.Height);
            foreach (var (x, y) in new[] { (0, 0), (size.X - 1, 0), (0, size.Y - 1), (size.X - 1, size.Y - 1), (size.X / 2, 7) })
            {
                if (renderer.GroundCentre(x, y) != Iso.Feet(x, y))
                    throw new Exception($"Ground tile ({x},{y}) at {renderer.GroundCentre(x, y)}, Iso says {Iso.Feet(x, y)}");
                if (Iso.CellAt(Iso.Feet(x, y)) != new Vector2I(x, y) || !Iso.ToCell(Iso.ToWorld(x + 0.25f, y + 0.75f)).IsEqualApprox(new Vector2(x + 0.25f, y + 0.75f)))
                    throw new Exception($"Projection does not round-trip at ({x},{y})");
            }
            // The smooth ground shader paints the simulation's own terrain at every cell centre (only borders wander).
            for (int y = 0; y < size.Y; y++)
                for (int x = 0; x < size.X; x++)
                    if (renderer.GroundClassAt(x, y) != bridge.Map.At(x, y))
                        throw new Exception($"Ground shader paints {renderer.GroundClassAt(x, y)} at ({x},{y}), map has {bridge.Map.At(x, y)}");
            var camera = world.GetNode<CameraController>("Camera2D");
            // Forest scenery exists, and zoomed far out it is drawn from the baked layer instead of per frame.
            int forests = 0;
            for (int i = 0; i < bridge.Map.Cells.Length; i++) if (bridge.Map.Cells[i] == FantasyWorld.Simulation.Terrain.Forest) forests++;
            var zoomWas = camera.Zoom;
            camera.Zoom = Vector2.One * 0.3f; renderer._Process(0);
            bool far = renderer.SceneryBaked;
            camera.Zoom = Vector2.One * 2f; renderer._Process(0);
            if (forests == 0 || !far || renderer.SceneryBaked || camera.MinZoom > 0.2f)
                throw new Exception($"Scenery: {forests} forest cells, far {far}, min zoom {camera.MinZoom}");
            // Every forest cell outside a town clearing, a path and a field carries at least two scenery trees.
            var trees = new System.Collections.Generic.Dictionary<int, int>();
            foreach (var (cell, name) in renderer.DecorItems)
                if (name is not "boulders" and not "reeds") trees[cell] = trees.GetValueOrDefault(cell) + 1;
            var settled = bridge.Settlements();
            for (int i = 0; i < bridge.Map.Cells.Length; i++)
            {
                int x = i % size.X, y = i / size.X;
                bool clearing = false;
                foreach (var t in settled) clearing |= Math.Max(Math.Abs(t.X - x), Math.Abs(t.Y - y)) <= 3;
                if (bridge.Map.Cells[i] == FantasyWorld.Simulation.Terrain.Forest && !clearing && !renderer.Marks.PathCells.Contains(i)
                    && !renderer.Marks.FieldCells.Contains(i) && trees.GetValueOrDefault(i) < 2)
                    throw new Exception($"Forest cell ({x},{y}) has {trees.GetValueOrDefault(i)} scenery trees");
            }
            camera.Zoom = zoomWas;
            camera.Position += new Vector2(40, 70);
            using var wheel = new InputEventMouseButton { Pressed = true, ButtonIndex = MouseButton.WheelUp };
            float zoomBefore = camera.Zoom.X; // T008 starts zoomed out to fit the map
            camera._UnhandledInput(wheel);
            if (camera.Zoom.X <= zoomBefore || firstHash != bridge.StateHash())
                throw new Exception("Camera input independence failed");
            bridge._Process(0);
            if (!bridge.EventsThisFrame.IsEmpty || bridge.EventCursor != 1)
                throw new Exception("Repeated events");
            var control = scene.Instantiate();
            control.GetNode<SimulationBridge>("SimulationBridge").StarterAnimals = 0;
            AddChild(control);
            var reference = control.GetNode<SimulationBridge>("SimulationBridge");
            reference._Process(0.4);
            bridge._Process(0.3);
            if (bridge.Snapshot.Tick != 4 || bridge.StateHash() != reference.StateHash())
                throw new Exception("Divergence after independent camera movement");
            GD.Print("T007_ACCEPTANCE_PASS");
            GetTree().Quit();
        }
        catch (Exception error)
        {
            GD.PushError(error.ToString());
            GetTree().Quit(1);
        }
    }
}
