using System;
using System.Collections.Generic;
using System.Linq;
using FantasyWorld.Simulation;
using Game.Integration;
using Godot;

namespace Game.Presentation;

// UX2: time, God powers, save and load as buttons (bottom left), so nobody has to know the keys. Each button calls the
// same method as its key. The rows of powers show only in God mode; the whole bar hides while playing a creature.
public partial class Hotbar : VBoxContainer
{
    [Export] public NodePath BridgePath = "../../SimulationBridge";
    [Export] public NodePath ObserverPath = "../../Observer";
    [Export] public NodePath GodPath = "../../GodTools";

    private SimulationBridge bridge = null!;
    private GodTools god = null!;
    private VBoxContainer powers = null!;
    private readonly List<(Button Button, Func<bool> Lit)> toggles = [];
    private readonly List<Control> rows = [];

    public override void _Ready()
    {
        bridge = GetNode<SimulationBridge>(BridgePath);
        var observer = GetNode<ObserverController>(ObserverPath);
        god = GetNode<GodTools>(GodPath);
        MouseFilter = MouseFilterEnum.Stop; // a click between two buttons must not reach the map behind the bar (_HasPoint)
        rows.AddRange(GetChildren().OfType<Control>()); // the line that says what a click does

        powers = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        AddChild(powers);
        var spawn = Row(powers, "เสก");
        foreach (int species in GodTools.SpeciesCycle)
            Toggle(spawn, Names.Species(bridge, species), () => god.PickSpecies(species), () => god.Current == GodTools.Tool.Spawn && god.CurrentSpecies == species);
        var ground = Row(powers, "พื้นดิน");
        foreach (var terrain in GodTools.TerrainCycle)
            Toggle(ground, Names.Of(terrain), () => god.PickTerrain(terrain), () => god.Current == GodTools.Tool.Terrain && god.CurrentTerrain == terrain);
        var town = Row(powers, "สร้างเมือง");
        foreach (var faction in GodTools.FactionCycle)
            Toggle(town, Names.Of(faction), () => god.PickFaction(faction), () => god.Current == GodTools.Tool.Settlement && god.CurrentFaction == faction);

        var main = Row(this, null);
        Toggle(main, "หยุด", observer.TogglePause, () => bridge.Clock.Paused);
        foreach (int speed in new[] { 1, 2, 4, 8 })
            Toggle(main, $"x{speed}", () => observer.SetSpeed(speed), () => !bridge.Clock.Paused && bridge.Clock.Speed == speed);
        Toggle(main, "พลังพระเจ้า (G)", god.Toggle, () => god.Enabled);
        Plain(main, "บันทึก (F5)", god.QuickSave);
        Plain(main, "โหลด (F9)", god.QuickLoad);
        Refresh();
    }

    // The bar is as wide as its widest row. Beside a shorter row there is only map, and clicks there belong to it.
    public override bool _HasPoint(Vector2 point) =>
        rows.Any(r => r.IsVisibleInTree() && new Rect2(r.GlobalPosition - GlobalPosition, r.Size).Grow(2).HasPoint(point)); // 2: half the gap between rows

    private HBoxContainer Row(Container parent, string? title)
    {
        var row = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore, SizeFlagsHorizontal = SizeFlags.ShrinkBegin };
        rows.Add(row);
        row.AddThemeConstantOverride("separation", 4);
        parent.AddChild(row);
        if (title is not null)
        {
            var label = new Label { Text = title, CustomMinimumSize = new Vector2(84, 0) };
            UiStyle.Panel(label, 13);
            row.AddChild(label);
        }
        return row;
    }

    private static Button Plain(Container row, string text, Action act)
    {
        var button = UiStyle.Button(text);
        button.Pressed += act;
        row.AddChild(button);
        return button;
    }

    private void Toggle(Container row, string text, Action act, Func<bool> lit)
    {
        var button = Plain(row, text, act);
        button.ToggleMode = true;
        toggles.Add((button, lit));
    }

    /// <summary>The button with this caption (tests press it).</summary>
    public Button? Find(string text)
    {
        foreach (var (button, _) in toggles) if (button.Text == text) return button;
        return null;
    }

    public override void _Process(double delta) => Refresh();

    // The keys change the same state, so the lit buttons follow it rather than their own clicks.
    private void Refresh()
    {
        Visible = !god.Locked;
        powers.Visible = god.Enabled;
        foreach (var (button, lit) in toggles) button.SetPressedNoSignal(lit());
    }
}
