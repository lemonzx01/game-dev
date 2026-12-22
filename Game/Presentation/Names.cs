using System.Collections.Generic;
using FantasyWorld.Simulation;
using Game.Integration;

namespace Game.Presentation;

// UX1: what the player reads instead of ids and enum names. A person's name is a pure function of the world seed, their
// people, sex and order of birth, so it is the same after a save and a load and nothing about it enters the simulation.
public static class Names
{
    // Whole names for humans: joined syllables gave words that mean something else in Thai, or read as another sound.
    private static readonly string[] HumanWomen = (
        "เอลิน เอริน เอลล่า เอมม่า เอมิลี่ อลิซ อาเรีย อาเดล อันย่า แอนนา แอกเนส ไอริส ไอด้า ไอวี่ ไอลีน โอลีฟ โอลิเวีย อิซาเบล เบลล่า เบียงก้า " +
        "เบธานี แบลร์ คลาร่า แครอล วิกตอเรีย คอร่า โคลอี้ ดาน่า เดซี่ เดลล่า ไดแอน เอดิธ เอสเธอร์ เอวา ฟลอร่า เฟย์ ฟรีด้า เกรซ เกวน กลอเรีย " +
        "ฮันนาห์ เฮเลน เฮเซล ไฮดี้ เจน จูดิธ ลอร่า ลีน่า ลิลลี่ ลินดา ลูซี่ ลูน่า นาตาลี มาเบล มาร์ธา มาริน มารี มาทิลด้า เมลิน มีร่า " +
        "มิรันด้า โมนา มอลลี่ นาดีน นีน่า นอร่า โนเอล เพิร์ล เพเนโลพี ฟีบี้ พอลล่า แคทเธอรีน ราเชล เรจิน่า โรส โรซ่า รูบี้ รูธ ซาบริน่า ซาร่า " +
        "เซเลน่า โซฟี สเตลล่า ซูซาน ซิลเวีย ทาร่า เทสซ่า ทีน่า วาเลอรี่ เวร่า วิโอล่า วิเวียน เวนดี้ วินนี่ มาร์กาเร็ต โซอี้").Split(' ');
    private static readonly string[] HumanMen = (
        "อาเธอร์ อดัม อลัน อัลเบิร์ต อัลเฟรด แอนดรูว์ อาร์โนลด์ ออสการ์ ออสติน ออสวิน เบนจามิน เบซิล เบอร์นาร์ด บรูโน่ ไบรอัน คาร์ล ซีซาร์ คลาร์ก คอลิน คอนราด " +
        "เซดริก แดเนียล ดาริล เดวิด ดันแคน ไดแลน เอ็ดการ์ เอ็ดวิน โดมินิก ฮาร์วีย์ เอริก เอวาน เฟลิกซ์ ฟินน์ แฟรงก์ เฟรเดอริก กาเร็ธ แกวิน จอร์จ กิลเบิร์ต " +
        "เกรแฮม แฮร์รี่ แฮโรลด์ เฮนรี่ ฮิวโก้ ฮูเบิร์ต เออร์เนสต์ แจ็ค เจค็อบ เจมส์ แจสเปอร์ โจนาส โจเซฟ คีธ เคนเนธ ลีออน ลีโอ ลูคัส ลูอิส ลุค " +
        "มาร์ก มาร์ติน แมทธิว แม็กซ์ ไมเคิล มอร์แกน นาธาน นีล นิโคลัส โนอาห์ นอร์แมน โอลิเวอร์ โอเว่น แพทริก พอล เพอร์ซี่ ปีเตอร์ ฟิลิป เควนติน ราล์ฟ " +
        "เรย์มอนด์ โรบิน โรเบิร์ต โรเจอร์ โรแลนด์ โรวัน รูเพิร์ต แซมสัน ไซมอน สตีเฟ่น ธีโอ โทมัส โทบี้ วิกเตอร์ วินเซนต์ วอลเตอร์ วอร์เรน").Split(' ');
    // Demons' are invented, so they are joined from a start and an ending that stay clear in every pair.
    private static readonly string[] DemonStart = ["ซา", "คา", "วา", "รา", "ไซ", "เซ", "มอร์", "ทอร์", "เบล", "อัซ", "ดรา", "ซิล"];
    private static readonly string[] DemonWomen = Join(DemonStart, ["ริสซ่า", "ธีร่า", "เวน่า", "มีร่า", "ลิธ", "รีน", "บีน่า", "เนธ"]);
    private static readonly string[] DemonMen = Join(DemonStart, ["โรธ", "ธาร์", "มอธ", "เวล", "วอส", "เดรธ", "เธียส", "ริก"]);

    private static string[] Join(string[] starts, string[] ends)
    {
        var names = new string[starts.Length * ends.Length];
        for (int i = 0; i < names.Length; i++) names[i] = starts[i % starts.Length] + ends[i / starts.Length];
        return names;
    }

    /// <summary>The names people of this kind can get.</summary>
    public static IReadOnlyList<string> Pool(int species, Sex sex) => species == SpeciesCatalog.Demon ? (sex == Sex.Male ? DemonMen : DemonWomen) : sex == Sex.Male ? HumanMen : HumanWomen;

    /// <summary>The name of the person who was number <paramref name="rank"/> (from 0) of their people and sex to be born.
    /// Nobody shares one: when a list runs out it starts again with "the second", "the third".</summary>
    public static string Person(ulong seed, int rank, int species, Sex sex)
    {
        var pool = Pool(species, sex);
        int total = pool.Count, round = rank / total;
        ulong k = ((ulong)(rank % total) * 37 + seed % (ulong)total) % (ulong)total; // 37 is prime and divides no list's length, so each name comes once a round
        return pool[(int)k] + (round > 0 ? $"ที่ {round + 1} " : "");
    }

    public static bool IsPerson(int species) => species is SpeciesCatalog.Human or SpeciesCatalog.Demon;

    /// <summary>A person's name or an animal's kind, for running text.</summary>
    public static string Of(SimulationBridge bridge, long id) =>
        bridge.Details(id) is not { } d ? "ใครบางคน" : IsPerson(d.SpeciesKey) ? Person(bridge.WorldSeed, bridge.BirthRank(id), d.SpeciesKey, d.Sex) : Species(bridge, d.SpeciesKey);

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
        DeathCause.Starvation => "อดอาหาร", DeathCause.Dehydration => "ขาดน้ำ", DeathCause.Predation => "ถูกล่า", DeathCause.OldAge => "ชราภาพ",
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

    public static string Of(Season season) => season switch
    {
        Season.Spring => "ฤดูใบไม้ผลิ", Season.Summer => "ฤดูร้อน", Season.Autumn => "ฤดูใบไม้ร่วง", Season.Winter => "ฤดูหนาว", _ => season.ToString(),
    };

    public static string Of(Terrain terrain) => terrain switch
    {
        Terrain.Grass => "ทุ่งหญ้า", Terrain.Forest => "ป่า", Terrain.Water => "น้ำ", Terrain.Mountain => "ภูเขา", Terrain.Snow => "หิมะ", _ => terrain.ToString(),
    };

    public static string Of(Faction faction) => faction switch { Faction.Human => "มนุษย์", Faction.Demon => "ปีศาจ", _ => faction.ToString() };

    public static string Of(PlayerVerb verb) => verb switch
    {
        PlayerVerb.Eat => "กิน", PlayerVerb.Drink => "ดื่ม", PlayerVerb.Attack => "โจมตี", PlayerVerb.Firebolt => "ยิงลูกไฟ", PlayerVerb.Heal => "รักษา",
        PlayerVerb.Feed => "ให้อาหารสัตว์", PlayerVerb.Rest => "พัก", PlayerVerb.Shoot => "ยิงธนู", _ => verb.ToString(),
    };

    public static string Of(Weapon weapon) => weapon switch
    {
        Weapon.Spear => "หอก", Weapon.Bow => "ธนู", Weapon.Crossbow => "หน้าไม้", _ => "",
    };

    public static string Of(PlayerVerb verb, Weapon weapon) =>
        verb == PlayerVerb.Shoot && weapon is Weapon.Bow or Weapon.Crossbow ? $"ยิง{Of(weapon)}" : Of(verb);

    /// <summary>Why the world refused a command. Reasons a player cannot meet keep their code, for bug reports.</summary>
    public static string Of(CommandReason reason) => reason switch
    {
        CommandReason.OutOfBounds => "อยู่นอกแผนที่", CommandReason.Impassable => "ตรงนั้นเป็นน้ำหรือภูเขา", CommandReason.NoResource => "ไม่มีอยู่ใกล้ ๆ",
        CommandReason.InsufficientStock => "ตรงนี้หมดแล้ว", CommandReason.ActorDead => "ตัวนี้ตายแล้ว", CommandReason.UnknownEntity => "ไม่พบตัวนี้แล้ว",
        CommandReason.NotNeeded => "ยังไม่จำเป็น", CommandReason.HasResource => "ตรงนั้นมีต้นไม้ พุ่มไม้ หรือเป็นริมน้ำ", CommandReason.Occupied => "มีบางอย่างอยู่ตรงนั้น",
        CommandReason.WrongDiet => "กินสิ่งนี้ไม่ได้", CommandReason.TooClose => "ใกล้เมืองอื่นเกินไป", CommandReason.TooSoon => "ต้องรอสักครู่",
        CommandReason.InvalidTarget => "เป้าหมายไม่อยู่ในระยะแล้ว", CommandReason.NotPossessing => "ออกจากร่างแล้ว",
        _ => $"ทำไม่ได้ ({reason})",
    };

    public static string Of(PlayerVerb verb, CommandReason reason) => (verb, reason) switch
    {
        (PlayerVerb.Shoot, CommandReason.TooSoon) => "กำลังขึ้นสาย",
        _ => Of(reason),
    };

    /// <summary>The same for a command refused before it was queued: its receipt carries the reason as text.</summary>
    public static string Refusal(string reason) => System.Enum.TryParse<CommandReason>(reason, out var known) ? Of(known) : reason;

    public static string Of(Job job, Sex sex) => job switch
    {
        Job.Farmer => "ชาวไร่", Job.Gatherer => "คนหาของป่า", Job.Woodcutter => "คนตัดไม้", Job.Guard => "ยาม", Job.Trader => sex == Sex.Female ? "แม่ค้า" : "พ่อค้า", _ => "ยังไม่มีงานประจำ",
    };

    public static string Of(LifeStage stage) => stage switch
    {
        LifeStage.Juvenile => "วัยเด็ก", LifeStage.Adult => "โตเต็มวัย", LifeStage.Elder => "วัยชรา", _ => "",
    };

    public static string Of(ActionKind action) => action switch
    {
        ActionKind.Idle => "ยืนพัก", ActionKind.Wander => "เดินเล่น", ActionKind.Eat => "กินอาหาร", ActionKind.Drink => "ดื่มน้ำ", ActionKind.Rest => "พักเหนื่อย",
        ActionKind.Flee => "หนีอันตราย", ActionKind.Hunt => "ล่าเหยื่อ", ActionKind.Mate => "หาคู่", ActionKind.Work => "ทำงาน", ActionKind.Defend => "ต่อสู้",
        ActionKind.Read => "อ่านหนังสือ", ActionKind.Tame => "ผูกมิตรกับสัตว์", ActionKind.Sleep => "นอนหลับ", ActionKind.Gather => "หลบภัย", _ => action.ToString(),
    };
}
