using FantasyWorld.Simulation;
using Game.Integration;
using Godot;

namespace Game.Presentation;

// Observer controls (T008): pause/resume (Space), single step while paused (Period), speed 1/2/4/8 (keys 1-4),
// click to select the nearest entity, F to follow the selection, Escape to clear. Everything here is host-side:
// it only changes the HostClock, the camera and which ID the panels show. It never submits commands.
public partial class ObserverController : Node2D
{
    [Export] public NodePath BridgePath = "../SimulationBridge";
    [Export] public NodePath CameraPath = "../Camera2D";
    [Export] public NodePath RendererPath = "../MapRenderer";
    [Export] public float SelectRadius = 20f; // world px around a creature's middle (a person is 18 px tall)

    private SimulationBridge bridge = null!;
    private Camera2D camera = null!;
    private MapRenderer? renderer;

    public long SelectedId { get; private set; }
    public bool Following { get; private set; }

    public override void _Ready()
    {
        bridge = GetNode<SimulationBridge>(BridgePath);
        camera = GetNode<Camera2D>(CameraPath);
        renderer = GetNodeOrNull<MapRenderer>(RendererPath);
    }

    public void TogglePause() => bridge.Clock.Paused = !bridge.Clock.Paused;

    public void StepOnce()
    {
        if (bridge.Clock.Paused) bridge.Clock.RequestSingleStep();
    }

    /// <summary>Runs at a speed; choosing one while paused resumes.</summary>
    public void SetSpeed(int speed)
    {
        bridge.Clock.Paused = false;
        bridge.Clock.Speed = speed;
    }

    public void Select(long id)
    {
        SelectedId = id;
        if (id == 0) Following = false;
    }

    public void SetFollow(bool follow) => Following = follow && SelectedId != 0;

    // Where it is drawn, not its cell: following the cell made the view jump and the walker seem to slide.
    private Vector2 FeetOf(EntityRow row) => renderer?.DrawnFeet(row) ?? Iso.Feet(row.X, row.Y);

    /// <summary>UX2: takes the view to a creature and follows it, or to a cell when it is dead, gone or none.</summary>
    public void GoTo(long id, int x, int y)
    {
        Select(id);
        SetFollow(SelectedRow() is { LifeState: LifeStates.Alive });
        var at = Following && SelectedRow() is { } row ? FeetOf(row) : Iso.Feet(x, y);
        camera.Position = at;
        if (camera.Zoom.X < Iso.TownZoom) camera.Zoom = Vector2.One * Iso.TownZoom; // close enough to see who it is
    }

    /// <summary>The creature under a world position: the one drawn last (in front) of those whose sprite contains it, else
    /// the nearest within the select radius (presentation-side pick).</summary>
    public long PickAt(Vector2 worldPosition)
    {
        long hit = 0, near = 0;
        float hitFeet = float.NegativeInfinity, bestDistance = SelectRadius;
        foreach (var chunk in bridge.Snapshot.Chunks)
            foreach (EntityRow row in chunk)
            {
                var bounds = renderer?.DrawnBounds(row);
                float feet = renderer?.DepthOf(row) ?? FeetOf(row).Y;
                if (bounds is { } b && b.HasPoint(worldPosition) && (feet > hitFeet || (feet == hitFeet && row.Id.Value > hit)))
                {
                    hit = row.Id.Value; // the renderer's order: lower feet in front, then the higher id
                    hitFeet = feet;
                }
                var center = bounds?.GetCenter() ?? PickPoint(row.X, row.Y);
                float d = center.DistanceTo(worldPosition);
                if (d < bestDistance || (d == bestDistance && row.Id.Value < near)) { near = row.Id.Value; bestDistance = d; }
            }
        return hit != 0 ? hit : near;
    }

    /// <summary>Where a creature standing on cell (x, y) is aimed at when the renderer has no sprite for it.</summary>
    public static Vector2 PickPoint(int x, int y) => Iso.Feet(x, y) + new Vector2(0, -6);

    /// <summary>Selected entity's row in the current snapshot, if it is still shown (dead rows show on their death tick only).</summary>
    public EntityRow? SelectedRow() => RowOf(SelectedId);

    /// <summary>A creature's row in the current snapshot, if it is there.</summary>
    public EntityRow? RowOf(long id)
    {
        if (id == 0) return null;
        foreach (var chunk in bridge.Snapshot.Chunks)
            foreach (EntityRow row in chunk)
                if (row.Id.Value == id) return row;
        return null;
    }

    private int seenGeneration;

    public override void _Process(double delta)
    {
        if (seenGeneration != bridge.WorldGeneration) { seenGeneration = bridge.WorldGeneration; Select(0); } // world replaced by a load
        // Panning lets go of whoever is followed, except one's own body (PossessionController keeps the view on it).
        if (Following && bridge.PossessedId == 0 && Input.GetVector("ui_left", "ui_right", "ui_up", "ui_down") != Vector2.Zero) Following = false;
        if (Following && SelectedRow() is { } row)
            camera.Position = FeetOf(row);
        else if (Following)
            Following = false; // the followed animal died or left the view model: stop, keep the selection for history
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        switch (@event)
        {
            case InputEventKey { Pressed: true, Echo: false } key:
                switch (key.Keycode)
                {
                    case Key.Space: TogglePause(); break;
                    case Key.Period: StepOnce(); break;
                    case Key.Key1: SetSpeed(1); break;
                    case Key.Key2: SetSpeed(2); break;
                    case Key.Key3: SetSpeed(4); break;
                    case Key.Key4: SetSpeed(8); break;
                    case Key.F: SetFollow(!Following); break;
                    case Key.Escape: Select(0); break;
                    default: return;
                }
                GetViewport().SetInputAsHandled();
                break;
            case InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left }:
                Select(PickAt(GetGlobalMousePosition()));
                GetViewport().SetInputAsHandled();
                break;
        }
    }
}
