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
    private (long Tick, long Id, bool Following, int World) shown = (-1, -1, false, -1);

    public override void _Ready()
    {
        bridge = GetNode<SimulationBridge>(BridgePath);
        observer = GetNode<ObserverController>(ObserverPath);
        UiStyle.Panel(this, 14);
    }

    public override void _Process(double delta)
    {
        var now = (bridge.Snapshot.Tick, observer.SelectedId, observer.Following, bridge.WorldGeneration);
        if (shown == now) return;
        shown = now;
        Text = Describe(observer.SelectedId).Replace("\r", ""); // Godot draws \r\n as two line breaks
    }

    public string Describe(long id)
    {
        if (id == 0) return "คลิกคนหรือสัตว์เพื่อดูเรื่องราวของเขา\nลูกศรเลื่อนแผนที่ · ล้อเมาส์ซูม · F ติดตาม · P สวมร่าง";
        var d = bridge.Details(id);
        if (d is null) return $"#{id}: ไม่รู้จัก";
        var sb = new StringBuilder();
        bool person = Names.IsPerson(d.SpeciesKey);
        string species = Names.Species(bridge, d.SpeciesKey);
        string sex = d.Sex switch { Sex.Female => person ? "หญิง" : "ตัวเมีย", Sex.Male => person ? "ชาย" : "ตัวผู้", _ => "" };
        string stage = Names.Of(d.Stage); // empty for the dead
        sb.AppendLine((person ? $"{Names.Of(bridge, id)} · " : "") + species + sex + (stage.Length > 0 ? $" · {stage}" : ""));

        long lifespan = bridge.Species.TryGetValue(d.SpeciesKey, out var def) ? def.LifespanTicks / bridge.TicksPerDay : 0;
        sb.Append($"อายุ {d.Age / bridge.TicksPerDay} วัน" + (lifespan > 0 ? $" (อยู่ได้ราว {lifespan} วัน)" : ""));
        if (d.MotherId != 0) sb.Append(person ? $" · ลูกของ{Names.Of(bridge, d.MotherId)}กับ{Names.Of(bridge, d.FatherId)}" : "");
        sb.AppendLine();
        if (d.LifeState == LifeStates.Dead)
        {
            long ago = bridge.Snapshot.Tick / bridge.TicksPerDay - (d.DeathTick ?? 0) / bridge.TicksPerDay;
            sb.Append($"{(person ? "เสียชีวิต" : "ตาย")}แล้ว ({Names.Of(d.DeathCause)}) {(ago <= 0 ? "วันนี้" : $"เมื่อ {ago} วันก่อน")}");
            return sb.ToString();
        }
        if (observer.RowOf(id) is { } row) sb.AppendLine($"กำลัง{Names.Of((ActionKind)row.Action)}{(observer.Following && id == observer.SelectedId ? "  [กำลังติดตาม]" : "")}");
        if (d.SettlementId != 0)
            sb.AppendLine($"อยู่เมือง {Names.Town(bridge, d.SettlementId)} · งาน: {Names.Of(d.Job, d.Sex)}" + (d.CarryAmount > 0 ? $" · ถือ{Names.Of(d.CarryKind)} {d.CarryAmount} หน่วย" : ""));
        sb.AppendLine($"ความหิว: {Need(d.Hunger, "อิ่ม", "เริ่มหิว", "หิวมาก")} · น้ำ: {Need(d.Thirst, "ไม่กระหาย", "เริ่มกระหาย", "กระหายมาก")} · สุขภาพ {d.Health / 10_000}%"
            + (d.PregnantUntil != 0 ? " · กำลังตั้งท้อง" : "")
            + (d.Illness switch { Illness.Ill => " · เป็นไข้", Illness.Immune => " · มีภูมิคุ้มกันไข้", _ => "" }));
        long tamer = 0; // already named as such: not again among the bonds
        if (bridge.Adventure(id) is { } a)
        {
            if (a.TamedTo != 0) tamer = a.TamerId;
            if (a.KnowsMagic) sb.AppendLine($"ใช้เวทได้: ลูกไฟ รักษา · มานา {a.Mana}/{a.MaxMana}");
            if (a.TamedTo != 0) sb.AppendLine($"เชื่องกับชาวเมือง {Names.Town(bridge, a.TamedTo)}" + (a.TamerId != 0 ? $" · ผูกพันกับ{Names.Of(bridge, a.TamerId)}" : ""));
            else if (a.TamerId != 0 && a.Trust > 0) sb.AppendLine($"เริ่มไว้ใจ{Names.Of(bridge, a.TamerId)}");
        }
        if (bridge.Skills(id) is { } k)
        {
            var parts = new System.Collections.Generic.List<string>();
            void Add(string name, int level) { if (level > 0) parts.Add($"{name} {level}"); }
            Add("ทำไร่", k.FarmingLevel); Add("หาของป่า", k.ForagingLevel); Add("ตัดไม้", k.WoodcuttingLevel);
            Add("ต่อสู้", k.CombatLevel); Add("ค้าขาย", k.TradingLevel); Add("ความรู้", k.ScholarshipLevel);
            if (parts.Count > 0) sb.AppendLine("ทักษะ: " + string.Join(" · ", parts));
        }
        if (bridge.Mind(id) is { } m)
        {
            string bravery = m.Bravery >= 700 ? "กล้าหาญ" : m.Bravery <= 300 ? "ขี้กลัว" : "กล้าพอตัว";
            string social = m.Sociability >= 700 ? "ชอบเข้าหาผู้อื่น" : m.Sociability <= 300 ? "รักสันโดษ" : "เข้ากับผู้อื่นได้";
            sb.AppendLine($"นิสัย: {bravery} {social}" + (m.Fear >= 500 ? " · ตอนนี้กำลังกลัวมาก" : m.Fear >= 150 ? " · ตอนนี้ยังหวาดระแวง" : ""));
            foreach (string memory in m.Memories.OrderByDescending(x => x.LastRelevantTick).Select(Remembered).Distinct().Take(3))
                sb.AppendLine("  จำได้ว่า" + memory);
            foreach (string bond in m.Relationships.Where(x => x.Affinity != 0 && (tamer == 0 || x.Other != tamer)).OrderByDescending(x => System.Math.Abs(x.Affinity))
                         .Select(x => (x.Affinity > 0 ? "ผูกพันกับ" : "ไม่ชอบ") + Names.Of(bridge, x.Other)).Distinct().Take(3)) // three sheep are one line
                sb.AppendLine("  " + bond);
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
            MemoryKind.Mated => $"ได้คู่กับ{who}", MemoryKind.BecameParent => "มีลูกแล้ว", _ => mem.Kind.ToString(),
        };
    }
}
