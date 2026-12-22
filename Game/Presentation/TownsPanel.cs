using System.Linq;
using Game.Integration;
using Godot;

namespace Game.Presentation;

// T015 settlement summary (top-right): population, storage and how many members work each job. Read-only.
public partial class TownsPanel : Label
{
    [Export] public NodePath BridgePath = "../../SimulationBridge";

    private SimulationBridge bridge = null!;
    private (long Tick, int World) shown = (-1, -1);

    public override void _Ready()
    {
        bridge = GetNode<SimulationBridge>(BridgePath);
        UiStyle.Panel(this, 14);
    }

    public override void _Process(double delta)
    {
        if (shown == (bridge.Snapshot.Tick, bridge.WorldGeneration)) return;
        shown = (bridge.Snapshot.Tick, bridge.WorldGeneration);
        Visible = bridge.Settlements().Count > 0;
        Text = string.Join("\n", bridge.Settlements().Select(t =>
            t.Abandoned ? $"{t.Name} (เมืองร้าง)"
            : $"{t.Name} ({Names.Of(t.Faction)})  คน {t.Population} · บ้าน {t.Houses}" + (t.Homeless > 0 ? $" · ไร้บ้าน {t.Homeless}" : "")
              + $" · อาหาร {t.Food} · ไม้ {t.Wood} · เหรียญ {t.Coins} · ยาม {t.Guards}" + (t.TradersOut > 0 ? $" · พ่อค้าเดินทาง {t.TradersOut}" : "")));
    }
}
