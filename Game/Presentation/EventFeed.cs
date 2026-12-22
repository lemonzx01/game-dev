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

    private int seenGeneration;
    private (long Tick, long Actor, long Target) lastRanged;
    private readonly Dictionary<(int Kind, int Reason, long Actor, long Target), long> recentCombat = new();
    private readonly List<(int Kind, int Reason, long Actor, long Target)> expiredCombat = new();
    private const long CombatRepeatTicks = 120;

    // A load replaces the world: lines about a future that no longer happens would stand above the new ones.
    private void ForgetOldWorld()
    {
        if (seenGeneration == bridge.WorldGeneration) return;
        seenGeneration = bridge.WorldGeneration;
        lines.Clear();
        lastRanged = default;
        recentCombat.Clear();
        Text = "";
        Visible = false;
    }

    public override void _Process(double delta)
    {
        ForgetOldWorld();
        bool changed = false;
        if (bridge.LastGap is { } gap) changed |= Add("(เหตุการณ์บางส่วนหายไปเพราะโลกเดินเร็วเกินไป)");
        foreach (var e in bridge.EventsThisFrame)
        {
            if (Suppress(e)) continue;
            if (Format(e) is { } line) changed |= Add(line);
        }
        foreach (var (command, outcome) in bridge.PlayerOutcomesThisFrame)
            if (command is not (PossessCommand or ReleaseCommand or MoveCommand or InteractCommand)) // T020: their own events say it
                changed |= Add(FormatPlayer(command, outcome));
        if (changed) Text = string.Join("\n", lines);
    }

    // One Shot (or Firebolt) immediately raises Attacked for the same hit; and repeated blows between the same pair in one
    // fight would push other news off the feed because the clock advances every couple of ticks.
    private bool Suppress(in WorldEvent e)
    {
        bool ranged = e.Kind == EventKinds.Shot || (e.Kind == EventKinds.SpellCast && e.Reason == (int)Spell.Firebolt);
        if (ranged) lastRanged = (e.Tick, e.Actor, e.Target);
        else if (e.Kind == EventKinds.Attacked && lastRanged == (e.Tick, e.Actor, e.Target))
        {
            lastRanged = default;
            return true;
        }
        if (!ranged && e.Kind != EventKinds.Attacked) return false;
        var key = (e.Kind, e.Reason, e.Actor, e.Target);
        bool repeat = recentCombat.TryGetValue(key, out long prev) && e.Tick >= prev && e.Tick - prev < CombatRepeatTicks;
        recentCombat[key] = e.Tick;
        if (recentCombat.Count > 64) PruneCombat(e.Tick);
        return repeat;
    }

    private void PruneCombat(long now)
    {
        expiredCombat.Clear();
        foreach (var (key, at) in recentCombat)
            if (now - at >= CombatRepeatTicks) expiredCombat.Add(key);
        foreach (var key in expiredCombat) recentCombat.Remove(key);
        if (recentCombat.Count > 128) recentCombat.Clear();
    }

    /// <summary>Host messages (save/load results, refused tool use).</summary>
    public void Note(string message)
    {
        ForgetOldWorld(); // first, so "loaded" is not cleared with the old lines
        Add(message);
        Text = string.Join("\n", lines);
    }

    public string FormatPlayer(GameCommand command, in WorldEvent outcome)
    {
        string what = command switch
        {
            SpawnEntityCommand s => $"เสก{Names.Species(bridge, s.SpeciesKey)}",
            SetTerrainCommand t => $"เปลี่ยนพื้นเป็น{Names.Of(t.Terrain)}",
            FoundSettlementCommand f => $"ก่อตั้งเมือง{Names.Of(f.Faction)} {f.Name} ",
            _ => command.Kind.ToString(),
        };
        return $"{ClockOf(outcome.Tick)}  " + (outcome.Kind == EventKinds.CommandApplied ? $"คุณ{what}" : $"{what}ไม่ได้: {Names.Of((CommandReason)outcome.Reason)}");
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
        EventKinds.EntityDied => Died(e),
        EventKinds.Attacked => $"{Who(e.Actor)}โจมตี{Who(e.Target)}",
        EventKinds.Shot => $"{Who(e.Actor)}{Names.Of(PlayerVerb.Shoot, (Weapon)e.Reason)}ใส่{Who(e.Target)}",
        EventKinds.SettlementFounded => $"ก่อตั้งเมือง {Town(e.Target)}",
        EventKinds.HouseBuilt => $"{Who(e.Actor)}สร้างบ้านหลังใหม่เสร็จที่ {Town(e.Target)}",
        EventKinds.TradeSold => $"{Names.Of(Job.Trader, bridge.Details(e.Actor)?.Sex ?? Sex.Unspecified)}{Who(e.Actor)}ขาย{Names.Of((ResourceKind)e.Reason)} {e.Amount} หน่วยให้ {Town(e.Target)}",
        EventKinds.TradePaid => $"{Town(e.Actor)} จ่าย {e.Amount} เหรียญให้ {Town(e.Target)}",
        EventKinds.GuardAlert => $"ยาม{Who(e.Actor)}เข้าป้องกันเมืองจาก{Who(e.Target)}",
        EventKinds.SpellCast => e.Reason == (int)Spell.Firebolt ? $"{Who(e.Actor)}ยิงลูกไฟใส่{Who(e.Target)}" : $"{Who(e.Actor)}รักษา{(e.Actor == e.Target ? "ตัวเอง" : Who(e.Target))}",
        EventKinds.AnimalTamed => $"{Who(e.Actor)}ทำให้{Who(e.Target)}เชื่องกับชาว {Town(e.Reason)}",
        EventKinds.TameFed when e.Reason == 0 => $"{Who(e.Target)}ไม่ยอมกินอาหารจาก{Who(e.Actor)}",
        EventKinds.CarryLost => $"{Names.Of((ResourceKind)e.Reason)} {e.Amount} หน่วยที่{Who(e.Actor)}ขนอยู่สูญหายไป",
        EventKinds.FellIll => $"{Who(e.Target)}เป็นไข้",
        EventKinds.Recovered => $"{Who(e.Target)}หายไข้แล้ว",
        EventKinds.Migrated => $"{Who(e.Actor)}ย้ายจาก {Town(e.Reason)} ไป {Town(e.Target)}",
        EventKinds.SettlementAbandoned => $"เมือง {Town(e.Target)} ร้างแล้ว",
        EventKinds.WeatherChanged => $"อากาศวันนี้: {Names.Of((Weather)e.Reason)} {e.Amount}°C",
        EventKinds.EventsDropped => $"ข้ามเหตุการณ์ย่อย {e.Amount} รายการ",
        _ => null, // applied commands, eating, drinking, wandering stay out of the feed (inspector shows them)
    };

    private string Died(in WorldEvent e)
    {
        bool person = bridge.Details(e.Target) is { } d && Names.IsPerson(d.SpeciesKey);
        string died = person ? "เสียชีวิต" : "ตาย";
        return (DeathCause)e.Reason switch
        {
            DeathCause.Predation when e.Actor != 0 => $"{Who(e.Target)}ถูก{Who(e.Actor)}ล่าจน{died}",
            DeathCause.Combat when e.Actor != 0 => $"{Who(e.Target)}{died}จากการต่อสู้กับ{Who(e.Actor)}",
            var cause => $"{Who(e.Target)}{died} ({Names.Of(cause)})",
        };
    }

    private string Born(in WorldEvent e) =>
        bridge.Details(e.Target) is { } d && Names.IsPerson(d.SpeciesKey) ? $"{Who(e.Target)}เกิดแล้ว เป็นลูกของ{Who(e.Actor)}" : $"ลูก{Who(e.Target)}เกิดใหม่";
}
