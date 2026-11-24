using FantasyWorld.Simulation;
using Game.Integration;
using Godot;

namespace Game.Presentation;

// Draws the bridge's most recent real WorldSnapshot. Rows are drawn as flat
// placeholder squares until species visuals exist (T007 allows placeholders);
// it never invents entities, positions or outcomes not present in the snapshot.
public partial class MapRenderer : Node2D
{
    [Export] public NodePath BridgePath = "../SimulationBridge";
    [Export] public float CellSize = 16f;
    [Export] public Color PlaceholderColor = new(0.9f, 0.85f, 0.2f);

    private SimulationBridge bridge = null!;

    public override void _Ready()
    {
        bridge = GetNode<SimulationBridge>(BridgePath);
    }

    public override void _Process(double delta)
    {
        QueueRedraw();
    }

    public override void _Draw()
    {
        WorldSnapshot snapshot = bridge.Snapshot;
        if (snapshot is null)
            return;
        var size = new Vector2(CellSize, CellSize) * 0.8f;
        foreach (var chunk in snapshot.Chunks)
        {
            foreach (EntityRow row in chunk)
            {
                var position = new Vector2(row.X, row.Y) * CellSize;
                DrawRect(new Rect2(position, size), PlaceholderColor);
            }
        }
    }
}
