using System.Linq;
using System.Text;
using FantasyWorld.Simulation;
using Game.Integration;
using Godot;

namespace Game.Presentation;

// Shows the selected entity: identity, life stage, vitals, current action, personality, fear, recent memories and
// bonds. For a dead entity it shows the durable record (death tick, cause, parents) — history is retained after
// death. Reads only; refreshes when the tick or the selection changes.
public partial class InspectorPanel : Label
{
    [Export] public NodePath BridgePath = "../../SimulationBridge";
    [Export] public NodePath ObserverPath = "../../Observer";

    private SimulationBridge bridge = null!;
    private ObserverController observer = null!;
    private long shownTick = -1, shownId = -1;

    public override void _Ready()
    {
        bridge = GetNode<SimulationBridge>(BridgePath);
        observer = GetNode<ObserverController>(ObserverPath);
        UiStyle.Panel(this, 14);
    }

    public override void _Process(double delta)
    {
        if (shownTick == bridge.Snapshot.Tick && shownId == observer.SelectedId) return;
        shownTick = bridge.Snapshot.Tick;
        shownId = observer.SelectedId;
        Text = Describe(observer.SelectedId).Replace("\r", ""); // Godot draws \r\n as two line breaks
    }

    public string Describe(long id)
    {
        if (id == 0) return "คลิกคนหรือสัตว์เพื่อดูเรื่องราวของเขา\nSpace หยุดเวลา · 1-4 ความเร็ว · F ติดตาม · P สวมร่าง · G พลังพระเจ้า";
        var d = bridge.Details(id);
        if (d is null) return $"#{id}: ไม่รู้จัก";
        var sb = new StringBuilder();
        bool person = Names.IsPerson(d.SpeciesKey);
        string species = Names.Species(bridge, d.SpeciesKey);
        string sex = d.Sex switch { Sex.Female => person ? "หญิง" : "ตัวเมีย", Sex.Male => person ? "ชาย" : "ตัวผู้", _ => "" };
        sb.AppendLine(person ? $"{Names.Of(bridge, id)} · {species}{sex} · {Names.Of(d.Stage)}" : $"{species}{sex} · {Names.Of(d.Stage)}");

        long lifespan = bridge.Species.TryGetValue(d.SpeciesKey, out var def) ? def.LifespanTicks / bridge.TicksPerDay : 0;
        sb.Append($"อายุ {d.Age / bridge.TicksPerDay} วัน" + (lifespan > 0 ? $" (อยู่ได้ราว {lifespan} วัน)" : ""));
        if (d.MotherId != 0) sb.Append(person ? $" · ลูกของ{Names.Of(bridge, d.MotherId)}กับ{Names.Of(bridge, d.FatherId)}" : "");
        sb.AppendLine();
        if (d.LifeState == LifeStates.Dead)
        {
            sb.AppendLine($"เสียชีวิตแล้ว ({Names.Of(d.DeathCause)}) เมื่อวันที่ {(d.DeathTick ?? 0) / bridge.TicksPerDay + 1} ของโลก");
            return sb.ToString();
        }
        if (observer.SelectedRow() is { } row) sb.AppendLine($"กำลัง{Names.Of((ActionKind)row.Action)}{(observer.Following ? "  [กำลังติดตาม]" : "")}");
        if (d.SettlementId != 0)
            sb.AppendLine($"อยู่เมือง {Names.Town(bridge, d.SettlementId)} · งาน: {Names.Of(d.Job)}" + (d.CarryAmount > 0 ? $" · ถือ{Names.Of(d.CarryKind)} {d.CarryAmount}" : ""));
        sb.AppendLine($"ความหิว: {Need(d.Hunger, "อิ่ม", "เริ่มหิว", "หิวมาก")} · น้ำ: {Need(d.Thirst, "ไม่กระหาย", "เริ่มกระหาย", "กระหายมาก")} · สุขภาพ {d.Health / 10_000}%"
            + (d.PregnantUntil != 0 ? " · กำลังตั้งท้อง" : "")
            + (d.Illness switch { Illness.Ill => " · เป็นไข้", Illness.Immune => " · มีภูมิคุ้มกันไข้", _ => "" }));
        if (bridge.Adventure(id) is { } a)
        {
            if (a.KnowsMagic) sb.AppendLine($"ใช้เวทได้: ลูกไฟ รักษา · มานา {a.Mana}/{a.MaxMana}");
            if (a.TamedTo != 0) sb.AppendLine($"เชื่องกับเมือง {Names.Town(bridge, a.TamedTo)}" + (a.TamerId != 0 ? $" · ผูกพันกับ{Names.Of(bridge, a.TamerId)}" : ""));
            else if (a.TamerId != 0) sb.AppendLine($"เริ่มไว้ใจ{Names.Of(bridge, a.TamerId)}");
        }
        if (bridge.Skills(id) is { } k)
        {
            var parts = new System.Collections.Generic.List<string>();
            void Add(string name, int level, long xp) { if (xp > 0) parts.Add($"{name} {level}"); }
            Add("ทำไร่", k.FarmingLevel, k.Farming); Add("หาของป่า", k.ForagingLevel, k.Foraging); Add("ตัดไม้", k.WoodcuttingLevel, k.Woodcutting);
            Add("ต่อสู้", k.CombatLevel, k.Combat); Add("ค้าขาย", k.TradingLevel, k.Trading); Add("ความรู้", k.ScholarshipLevel, k.Scholarship);
            if (parts.Count > 0) sb.AppendLine("ทักษะ: " + string.Join(" · ", parts));
        }
        if (bridge.Mind(id) is { } m)
        {
            string bravery = m.Bravery >= 700 ? "กล้าหาญ" : m.Bravery <= 300 ? "ขี้กลัว" : "กล้าพอตัว";
            string social = m.Sociability >= 700 ? "ชอบเข้าหาผู้อื่น" : m.Sociability <= 300 ? "รักสันโดษ" : "เข้ากับผู้อื่นได้";
            sb.AppendLine($"นิสัย: {bravery} {social}" + (m.Fear >= 500 ? " · ตอนนี้กำลังกลัวมาก" : m.Fear >= 150 ? " · ตอนนี้ยังหวาดระแวง" : ""));
            foreach (var mem in m.Memories.OrderByDescending(x => x.LastRelevantTick).DistinctBy(x => (x.Kind, x.Subject)).Take(3))
                sb.AppendLine("  จำได้ว่า" + Remembered(mem));
            foreach (var rel in m.Relationships.Where(x => x.Affinity != 0).OrderByDescending(x => System.Math.Abs(x.Affinity)).Take(3))
                sb.AppendLine($"  {(rel.Affinity > 0 ? "ผูกพันกับ" : "ไม่ชอบ")}{Names.Of(bridge, rel.Other)}");
        }
        return sb.ToString().TrimEnd();
    }

    private static string Need(long value, string fine, string some, string high) => value < 300_000 ? fine : value < 700_000 ? some : high;

    private string Remembered(MemoryRecord mem)
    {
        string who = mem.Subject != 0 ? Names.Of(bridge, mem.Subject) : "บางอย่าง";
        return mem.Kind switch
        {
            MemoryKind.FoundFood => "เจอแหล่งอาหาร", MemoryKind.SawThreat => $"เห็น{who}ที่น่ากลัว", MemoryKind.WasAttacked => $"ถูก{who}ทำร้าย",
            MemoryKind.Mated => $"ได้คู่กับ{who}", MemoryKind.BecameParent => "ได้เป็นพ่อแม่", _ => mem.Kind.ToString(),
        };
    }
}
