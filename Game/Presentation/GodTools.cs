using System;
using System.Linq;
using FantasyWorld.Simulation;
using Game.Integration;
using Godot;

namespace Game.Presentation;

// God tools (T018 playable build): G toggles God mode; Q = spawn tool, W = terrain brush, Tab cycles the species or
// terrain; a click applies the tool on the tile under the mouse (selecting creatures needs God mode off). F5 quick-saves, F9 quick-loads (any mode).
// Every action is an ordinary validated God command (or a save/load between frames), never a direct world edit.
public partial class GodTools : Node2D
{
    public enum Tool { Spawn, Terrain, Settlement }

    [Export] public NodePath BridgePath = "../SimulationBridge";
    [Export] public NodePath FeedPath = "../UI/Feed";
    [Export] public NodePath LabelPath = "../UI/Hotbar/GodLabel";

    internal static readonly int[] SpeciesCycle = [SpeciesCatalog.Deer, SpeciesCatalog.Sheep, SpeciesCatalog.Rabbit, SpeciesCatalog.Wolf, SpeciesCatalog.Human, SpeciesCatalog.Demon, SpeciesCatalog.Dragon];
    internal static readonly Faction[] FactionCycle = [Faction.Human, Faction.Demon];
    internal static readonly Terrain[] TerrainCycle = [Terrain.Grass, Terrain.Forest, Terrain.Water, Terrain.Mountain, Terrain.Snow];

    private SimulationBridge bridge = null!;
    private EventFeed? feed;
    private Label? label;

    public bool Enabled { get; private set; }
    /// <summary>T020: God tools are unavailable while the player is inside a creature.</summary>
    public bool Locked { get; private set; }
    public void Lock(bool locked)
    {
        Locked = locked;
        if (locked) Enabled = false;
        UpdateLabel();
    }
    public Tool Current { get; private set; } = Tool.Spawn;
    public int SpeciesIndex { get; private set; }
    public int TerrainIndex { get; private set; } = 2; // water: an obvious first brush
    public int FactionIndex { get; private set; }
    public string? SavePathOverride { get; set; }      // tests use a temp file; the game uses user://saves

    public override void _Ready()
    {
        bridge = GetNode<SimulationBridge>(BridgePath);
        feed = GetNodeOrNull<EventFeed>(FeedPath);
        label = GetNodeOrNull<Label>(LabelPath);
        if (label is not null) UiStyle.Panel(label, 14);
        UpdateLabel();
    }

    public void Toggle() { if (Locked) return; Enabled = !Enabled; UpdateLabel(); }

    public void Select(Tool tool) { Current = tool; UpdateLabel(); }

    public void CycleOption()
    {
        if (Current == Tool.Spawn) SpeciesIndex = (SpeciesIndex + 1) % SpeciesCycle.Length;
        else if (Current == Tool.Terrain) TerrainIndex = (TerrainIndex + 1) % TerrainCycle.Length;
        else FactionIndex = (FactionIndex + 1) % FactionCycle.Length;
        UpdateLabel();
    }

    public void PickSpecies(int species) { SpeciesIndex = Math.Max(0, Array.IndexOf(SpeciesCycle, species)); Select(Tool.Spawn); }
    public void PickTerrain(Terrain terrain) { TerrainIndex = Math.Max(0, Array.IndexOf(TerrainCycle, terrain)); Select(Tool.Terrain); }
    public void PickFaction(Faction faction) { FactionIndex = Math.Max(0, Array.IndexOf(FactionCycle, faction)); Select(Tool.Settlement); }

    private static readonly string[] HumanTowns = ["Brookmere", "Oakhollow", "Fairhaven", "Stonebridge", "Rowanfield", "Millbrook"];
    private static readonly string[] DemonTowns = ["Emberfall", "Duskmoor", "Blackspire", "Ashenreach", "Smoulder", "Nightvale"];

    // The first name no town of this world has or is about to have (a loaded world may already use some;
    // while paused, towns wait for the next tick).
    private string NextTownName()
    {
        var taken = bridge.Settlements().Select(t => t.Name).Concat(bridge.PendingTownNames).ToHashSet();
        var names = CurrentFaction == Faction.Demon ? DemonTowns : HumanTowns;
        for (int round = 1; ; round++)
            foreach (string name in names)
                if (!taken.Contains(round == 1 ? name : $"{name} {round}")) return round == 1 ? name : $"{name} {round}";
    }

    public int CurrentSpecies => SpeciesCycle[SpeciesIndex];
    public Terrain CurrentTerrain => TerrainCycle[TerrainIndex];
    public Faction CurrentFaction => FactionCycle[FactionIndex];

    /// <summary>Applies the current tool to a tile. Returns the receipt (Queued or Rejected at submission).</summary>
    public CommandReceipt? ApplyAt(int x, int y)
    {
        if (!Enabled) return null;
        var receipt = Current switch
        {
            Tool.Spawn => bridge.SpawnAt(x, y, CurrentSpecies),
            Tool.Terrain => bridge.PaintTerrain(x, y, CurrentTerrain),
            _ => bridge.FoundAt(x, y, CurrentFaction, NextTownName()),
        };
        if (receipt.Status != "Queued") feed?.Note($"ทำไม่ได้: {Names.Refusal(receipt.Reason)}");
        return receipt;
    }

    public void QuickSave()
    {
        string path = SavePathOverride ?? SimulationBridge.QuickSavePath;
        try
        {
            bridge.SaveTo(path);
            feed?.Note("บันทึกเกมแล้ว");
        }
        catch (Exception e) when (e is System.IO.IOException or UnauthorizedAccessException or InvalidOperationException)
        {
            GD.PushWarning(e.Message);
            feed?.Note("บันทึกไม่สำเร็จ: เขียนไฟล์ไม่ได้");
        }
    }

    public void QuickLoad()
    {
        string path = SavePathOverride ?? SimulationBridge.QuickSavePath;
        if (!System.IO.File.Exists(path)) { feed?.Note("ยังไม่มีเกมที่บันทึกไว้"); return; }
        try
        {
            bridge.LoadFrom(path);
            feed?.Note("โหลดเกมแล้ว");
        }
        catch (Exception e) when (e is SaveFormatException or System.IO.IOException or UnauthorizedAccessException)
        {
            GD.PushWarning(e.Message);
            feed?.Note("โหลดไม่สำเร็จ (โลกเดิมยังอยู่): " + (e is SaveFormatException ? "ไฟล์เสียหรือมาจากเกมคนละรุ่น" : "เปิดไฟล์ไม่ได้ ลองใหม่อีกครั้ง"));
        }
    }

    private void UpdateLabel()
    {
        if (label is null) return;
        label.Visible = Enabled;
        label.Text = "คลิกบนแผนที่เพื่อ" + Current switch
        {
            Tool.Spawn => $"เสก{(bridge is null ? "" : Names.Species(bridge, CurrentSpecies))}",
            Tool.Terrain => $"เปลี่ยนพื้นเป็น{Names.Of(CurrentTerrain)}",
            _ => $"สร้างเมือง{Names.Of(CurrentFaction)}",
        } + "  ·  กด G เพื่อเลิก";
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        switch (@event)
        {
            case InputEventKey { Pressed: true, Echo: false } key:
                switch (key.Keycode)
                {
                    case Key.G: Toggle(); break;
                    case Key.F5: QuickSave(); break;
                    case Key.F9: QuickLoad(); break;
                    case Key.Q when Enabled: Select(Tool.Spawn); break;
                    case Key.W when Enabled: Select(Tool.Terrain); break;
                    case Key.E when Enabled: Select(Tool.Settlement); break;
                    case Key.Tab when Enabled: CycleOption(); break;
                    default: return;
                }
                GetViewport().SetInputAsHandled();
                break;
            case InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left or MouseButton.Right } when Enabled:
                var (x, y) = Iso.CellAt(GetGlobalMousePosition());
                if (x >= 0 && y >= 0 && x < bridge.Map.Width && y < bridge.Map.Height) ApplyAt(x, y);
                GetViewport().SetInputAsHandled();
                break;
        }
    }
}
