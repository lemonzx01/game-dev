using FantasyWorld.Simulation;
using Game.Integration;

namespace Game.Presentation;

// UX1: what the player reads instead of ids and enum names. A person's name is a pure function of the world seed, their
// id, people and sex, so it is the same after a save and a load and nothing about it enters the simulation.
public static class Names
{
    private static readonly string[] HumanStart = ["มา", "เอ", "ลี", "โร", "อา", "เซ", "วี", "นา", "ดา", "เท", "ไอ", "เม"];
    private static readonly string[] DemonStart = ["ซา", "คา", "วอ", "เก", "ไซ", "มอ", "นิก", "ดรา", "อัซ", "เบล", "ราซ", "โม"];
    private static readonly string[] FemaleEnd = ["ริน", "ลิน", "ญ่า", "เลีย", "ร่า", "นีส", "วี่", "ลา"];
    private static readonly string[] MaleEnd = ["เรน", "ดิน", "กอร์", "ธัส", "วิน", "รัน", "โด", "มอน"];

    /// <summary>A person's name. Ids within 96 of each other never share one inside the same people and sex.</summary>
    public static string Person(ulong seed, long id, int species, Sex sex)
    {
        var start = species == SpeciesCatalog.Demon ? DemonStart : HumanStart;
        var end = sex == Sex.Male ? MaleEnd : FemaleEnd;
        ulong total = (ulong)(start.Length * end.Length);
        ulong k = ((ulong)id * 37 % total + seed % total) % total; // 37 shares no factor with 96: a permutation
        return start[k % (ulong)start.Length] + end[k / (ulong)start.Length];
    }

    public static bool IsPerson(int species) => species is SpeciesCatalog.Human or SpeciesCatalog.Demon;

    /// <summary>A person's name or an animal's kind, for running text.</summary>
    public static string Of(SimulationBridge bridge, long id) =>
        bridge.Details(id) is not { } d ? "ใครบางคน" : IsPerson(d.SpeciesKey) ? Person(bridge.WorldSeed, id, d.SpeciesKey, d.Sex) : Species(bridge, d.SpeciesKey);

    public static string Town(SimulationBridge bridge, long id)
    {
        var towns = bridge.Settlements();
        return id >= 1 && id <= towns.Count ? towns[(int)id - 1].Name : $"#{id}";
    }

    public static string Species(SimulationBridge bridge, int key) => key switch
    {
        SpeciesCatalog.Deer => "กวาง", SpeciesCatalog.Sheep => "แกะ", SpeciesCatalog.Rabbit => "กระต่าย", SpeciesCatalog.Wolf => "หมาป่า",
        SpeciesCatalog.Human => "มนุษย์", SpeciesCatalog.Demon => "ปีศาจ", SpeciesCatalog.Dragon => "มังกร",
        _ => bridge.SpeciesName(key),
    };

    public static string Of(DeathCause cause) => cause switch
    {
        DeathCause.Starvation => "อดอาหาร", DeathCause.Dehydration => "ขาดน้ำ", DeathCause.Predation => "ถูกล่า", DeathCause.OldAge => "แก่ตาย",
        DeathCause.Combat => "การต่อสู้", DeathCause.Exposure => "ความหนาว", DeathCause.Disease => "ไข้", _ => "ไม่ทราบสาเหตุ",
    };

    public static string Of(ResourceKind kind) => kind switch
    {
        ResourceKind.Food => "อาหาร", ResourceKind.Water => "น้ำ", ResourceKind.Wood => "ไม้", ResourceKind.Meat => "เนื้อ", _ => kind.ToString(),
    };

    public static string Of(Weather weather) => weather switch
    {
        Weather.Clear => "ฟ้าใส", Weather.Rain => "ฝนตก", Weather.Snow => "หิมะตก", Weather.Drought => "แล้ง", _ => weather.ToString(),
    };

    public static string Of(Job job) => job switch
    {
        Job.Farmer => "ชาวไร่", Job.Gatherer => "คนหาของป่า", Job.Woodcutter => "คนตัดไม้", Job.Guard => "ยาม", Job.Trader => "พ่อค้า", _ => "ยังไม่มีงานประจำ",
    };

    public static string Of(LifeStage stage) => stage switch
    {
        LifeStage.Juvenile => "วัยเด็ก", LifeStage.Adult => "โตเต็มวัย", LifeStage.Elder => "วัยชรา", _ => "",
    };

    public static string Of(ActionKind action) => action switch
    {
        ActionKind.Idle => "ยืนพัก", ActionKind.Wander => "เดินเล่น", ActionKind.Eat => "กินอาหาร", ActionKind.Drink => "ดื่มน้ำ", ActionKind.Rest => "พักเหนื่อย",
        ActionKind.Flee => "หนีอันตราย", ActionKind.Hunt => "ล่าเหยื่อ", ActionKind.Mate => "หาคู่", ActionKind.Work => "ทำงาน", ActionKind.Defend => "ต่อสู้ป้องกัน",
        ActionKind.Read => "อ่านหนังสือ", ActionKind.Tame => "ผูกมิตรกับสัตว์", ActionKind.Sleep => "นอนหลับ", ActionKind.Gather => "รวมกลุ่ม", _ => action.ToString(),
    };
}
