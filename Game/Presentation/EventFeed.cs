using System.Collections.Generic;
using FantasyWorld.Simulation;
using Game.Integration;
using Godot;

namespace Game.Presentation;

// Event feed (T008): turns the events the bridge drained this frame into readable lines (births, deaths, attacks,
// God command outcomes, lost ranges). Keeps the last MaxLines. Pure presentation of real events.
public partial class EventFeed : Label
{
    [Export] public NodePath BridgePath = "../../SimulationBridge";
    [Export] public int MaxLines = 12;

    private SimulationBridge bridge = null!;
    private readonly LinkedList<string> lines = new();

    public IReadOnlyCollection<string> Lines => lines;

    public override void _Ready()
    {
        bridge = GetNode<SimulationBridge>(BridgePath);
        UiStyle.Panel(this, 13);
        Visible = false; // no empty box before the first line
    }

    public override void _Process(double delta)
    {
        bool changed = false;
        if (bridge.LastGap is { } gap) changed |= Add($"(events {gap.From}-{gap.Through} lost; view rebuilt from snapshot)");
        foreach (var e in bridge.EventsThisFrame)
            if (Format(e) is { } line) changed |= Add(line);
        foreach (var (command, outcome) in bridge.PlayerOutcomesThisFrame)
            if (command is not (PossessCommand or ReleaseCommand or MoveCommand or InteractCommand)) // T020: their own events say it
                changed |= Add(FormatPlayer(command, outcome));
        if (changed) Text = string.Join("\n", lines);
    }

    /// <summary>Host messages (save/load results, refused tool use).</summary>
    public void Note(string message)
    {
        Add(message);
        Text = string.Join("\n", lines);
    }

    public string FormatPlayer(GameCommand command, in WorldEvent outcome)
    {
        bool ok = outcome.Kind == EventKinds.CommandApplied;
        string what = command switch
        {
            SpawnEntityCommand s => ok ? $"spawned {bridge.SpeciesName(s.SpeciesKey)} #{outcome.Target} at {s.X},{s.Y}" : $"spawn {bridge.SpeciesName(s.SpeciesKey)} at {s.X},{s.Y}",
            SetTerrainCommand t => $"terrain {t.X},{t.Y} -> {t.Terrain}",
            FoundSettlementCommand f => $"founded {f.Faction} town {f.Name} at {f.X},{f.Y}",
            _ => command.Kind.ToString(),
        };
        return ok ? $"t{outcome.Tick}: God {what}" : $"t{outcome.Tick}: God {what} rejected ({(CommandReason)outcome.Reason})";
    }

    private bool Add(string line)
    {
        if (lines.Last?.Value == line) return false; // the same blow again within the minute
        lines.AddLast(line);
        Visible = true;
        while (lines.Count > MaxLines) lines.RemoveFirst();
        return true;
    }

    public string? Format(in WorldEvent e) => Say(e) is { } text ? $"{ClockOf(e.Tick)}  {text}" : null;

    private string ClockOf(long tick)
    {
        long minutes = tick % bridge.TicksPerDay * 24 * 60 / bridge.TicksPerDay;
        return $"{minutes / 60:00}:{minutes % 60:00}";
    }

    private string Who(long id) => Names.Of(bridge, id);
    private string Town(long id) => Names.Town(bridge, id);

    private string? Say(in WorldEvent e) => e.Kind switch
    {
        EventKinds.Possessed => $"คุณสวมร่าง{Who(e.Target)}",
        EventKinds.Released => $"คุณออกจากร่าง{Who(e.Target)}" + (e.Reason == (int)ReleaseReason.Died ? " (ตายแล้ว)" : ""),
        EventKinds.EntityBorn => Born(e),
        EventKinds.EntityDied => $"{Who(e.Target)}ตาย ({Names.Of((DeathCause)e.Reason)})" + (e.Actor != 0 ? $" โดย{Who(e.Actor)}" : ""),
        EventKinds.Attacked => $"{Who(e.Actor)}โจมตี{Who(e.Target)}",
        EventKinds.SettlementFounded => $"ก่อตั้งเมือง {Town(e.Target)}",
        EventKinds.HouseBuilt => $"{Who(e.Actor)}สร้างบ้านหลังใหม่เสร็จที่ {Town(e.Target)}",
        EventKinds.TradeSold => $"พ่อค้า{Who(e.Actor)}ขาย{Names.Of((ResourceKind)e.Reason)} {e.Amount} ให้ {Town(e.Target)}",
        EventKinds.TradePaid => $"{Town(e.Actor)} จ่าย {e.Amount} เหรียญให้{Who(e.Target)}",
        EventKinds.GuardAlert => $"ยาม{Who(e.Actor)}เข้าป้องกันเมืองจาก{Who(e.Target)}",
        EventKinds.SpellCast => e.Reason == (int)Spell.Firebolt ? $"{Who(e.Actor)}ยิงลูกไฟใส่{Who(e.Target)}" : $"{Who(e.Actor)}รักษา{Who(e.Target)}",
        EventKinds.AnimalTamed => $"{Who(e.Actor)}ทำให้{Who(e.Target)}เชื่องกับ {Town(e.Reason)}",
        EventKinds.TameFed when e.Reason == 0 => $"{Who(e.Target)}ไม่ยอมกินอาหารจาก{Who(e.Actor)}",
        EventKinds.CarryLost => $"{Who(e.Actor)}ตายขณะขน{Names.Of((ResourceKind)e.Reason)} {e.Amount}",
        EventKinds.FellIll => $"{Who(e.Target)}เป็นไข้",
        EventKinds.Recovered => $"{Who(e.Target)}หายไข้แล้ว",
        EventKinds.Migrated => $"{Who(e.Actor)}ย้ายจาก {Town(e.Reason)} ไป {Town(e.Target)}",
        EventKinds.SettlementAbandoned => $"เมือง {Town(e.Target)} ร้างแล้ว",
        EventKinds.WeatherChanged => $"อากาศวันนี้: {Names.Of((Weather)e.Reason)} {e.Amount}°C",
        EventKinds.EventsDropped => $"ข้ามเหตุการณ์ย่อย {e.Amount} รายการ",
        _ => null, // applied commands, eating, drinking, wandering stay out of the feed (inspector shows them)
    };

    private string Born(in WorldEvent e) =>
        bridge.Details(e.Target) is { } d && Names.IsPerson(d.SpeciesKey) ? $"{Who(e.Target)}เกิดแล้ว เป็นลูกของ{Who(e.Actor)}" : $"ลูก{Who(e.Target)}เกิดใหม่";
}
