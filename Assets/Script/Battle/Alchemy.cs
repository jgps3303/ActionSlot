using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>一個素材（元素＋詞條＋基礎值加成）。</summary>
public class AlchemyMaterial
{
    public string element;                          // A / B / C（AlchemyElements.csv）
    public List<string> traits = new List<string>(); // 詞條（AlchemyTraits.csv）：Active、Unstable…
    public int baseBonus;                            // 這個素材自己的基礎值加成（給素材時 A+2，或 element_base 指令）
}

/// <summary>
/// 鍊金術士的「練成」（戰鬥中）。
/// - 卡牌的 alchemy 欄（Cards.csv）在打出後給素材，寫法：A、A+Active（詞條）、A+2（基礎值 +2）、A+Active+2、A|B（多個）、Stone（賢者之石）
/// - 素材槽 3 格，滿了再放會把最舊的擠掉；另有一格賢者之石（隱藏槽）
/// - **捨棄**：被擠掉、或卡牌主動捨棄（element_discard）。會觸發詞條的 on_discard、遺物 element_discarded、Discarded 事件。
///   **參與練成被消耗不算捨棄**。
/// - 練成：每個素材觸發自己的元素效果（AlchemyElements.csv），數值先加「基礎值加成」再乘強化；
///   剛好 3 個時再觸發組合效果（AlchemyCombos.csv，不看順序，組合不吃基礎值加成）。
///   參與的詞條加總後套用到整次練成（AlchemyTraits.csv：power 數值 +%、damage 傷害 +%、self_damage 自己失去 HP）；
///   賢者之石參與時 power 再加上 Stone 列的值。練成後素材與賢者之石都消耗掉，觸發遺物 transmute、Transmuted 事件。
/// - 基礎值加成 = 素材自己的 baseBonus ＋ 本場戰鬥對該元素的加成（alchemy_base 指令）＋ 遺物 stat(alchemy_base_元素, n)
/// 數值、名稱都在表格；效果指令用 BattleCommands。
/// </summary>
/// <summary>練成的額外選項（大練成、轟！！、鏡像練成）。</summary>
public class TransmuteOptions
{
    /// <summary>練成傷害倍率（轟！！＝2：在詞條加成之後再翻倍）。</summary>
    public int damageMultiplier = 1;
    /// <summary>同一組素材練成幾次（大練成＝2）。每次都算一次練成（觸發遺物、能力卡）。</summary>
    public int repeat = 1;
    /// <summary>結算後填入：這次練成對敵人造成的傷害（HP＋格擋值的減少量）。</summary>
    public int damageDealt;
}

public static class Alchemy
{
    /// <summary>組合固定看 3 個元素；素材槽基本 3 格（坩堝可加格，組合改看最新的 3 個）。</summary>
    public const int ComboSize = 3;
    public const int MaxSlots = 6;
    public static int SlotCount
    {
        get
        {
            var p = Player();
            int extra = p != null && p.effects != null ? Mathf.RoundToInt(p.effects.Total(EffectController.EffectId.Crucible)) : 0;
            return Mathf.Clamp(ComboSize + extra, ComboSize, MaxSlots);
        }
    }
    public static bool IsFull => Slots.Count >= SlotCount;
    public static readonly List<AlchemyMaterial> Slots = new List<AlchemyMaterial>();
    public static bool Stone { get; private set; }
    /// <summary>本場戰鬥捨棄過的素材數（給「依捨棄數量」的卡用）。</summary>
    public static int DiscardedThisBattle { get; private set; }
    /// <summary>本場戰鬥練成過的次數。</summary>
    public static int TransmutedThisBattle { get; private set; }
    /// <summary>本回合（玩家回合）練成過的次數。</summary>
    public static int TransmutedThisTurn { get; private set; }
    /// <summary>下一次練成時不被消耗、留在素材槽的元素（惰性）。玩家回合開始時清空。</summary>
    static readonly HashSet<string> keepNext = new HashSet<string>();
    public static void KeepOnNextTransmute(string element) { keepNext.Add(element); }

    /// <summary>素材槽中某元素的數量。</summary>
    public static int Count(string element) => Slots.Count(s => s.element == element);

    /// <summary>玩家回合開始（AlchemyPowers 呼叫）：本回合計數歸零。</summary>
    public static void BeginPlayerTurn()
    {
        TransmutedThisTurn = 0;
        keepNext.Clear();
    }

    /// <summary>素材或賢者之石變動（面板刷新）。</summary>
    public static event Action Changed;
    /// <summary>素材被捨棄（擠掉或主動捨棄；練成消耗不算）。</summary>
    public static event Action<AlchemyMaterial> Discarded;
    /// <summary>練成完成（參與的素材、組合 key 或 null）。</summary>
    public static event Action<List<AlchemyMaterial>, string> Transmuted;
    /// <summary>外部改了會影響面板的狀態（如坩堝加格）時呼叫。</summary>
    public static void NotifyChanged() => Changed?.Invoke();

    /// <summary>本場戰鬥對某元素的基礎值加成（alchemy_base 指令；之後放入與已在槽中的都算）。</summary>
    static readonly Dictionary<string, int> battleBase = new Dictionary<string, int>();

    // ---------- 表格 ----------
    public class ElementRow { public string id, color, effect; }
    public class TraitRow { public string id, color, onDiscard; public int power, damage, selfDamage; }
    static Dictionary<string, ElementRow> elements;
    static Dictionary<string, string> combos;
    static Dictionary<string, TraitRow> traits;

    public static IEnumerable<string> ElementIds { get { Load(); return elements.Keys; } }
    public static ElementRow Element(string id) { Load(); return id != null && elements.TryGetValue(id, out var e) ? e : null; }
    public static TraitRow Trait(string id) { Load(); return id != null && traits.TryGetValue(id, out var t) ? t : null; }
    public static string Combo(string key) { Load(); return combos.TryGetValue(key, out var c) ? c : null; }

    static void Load()
    {
        if (elements != null) return;
        elements = new Dictionary<string, ElementRow>();
        combos = new Dictionary<string, string>();
        traits = new Dictionary<string, TraitRow>();
        foreach (var r in GameData.Rows("AlchemyElements"))
            elements[r["id"]] = new ElementRow { id = r["id"], color = r["color"], effect = r["effect"] };
        foreach (var r in GameData.Rows("AlchemyCombos"))
            combos[ComboKey(r["combo"].Select(ch => ch.ToString()))] = r["effect"];
        foreach (var r in GameData.Rows("AlchemyTraits"))
        {
            int I(string k) => r.TryGetValue(k, out var v) && int.TryParse(v, out int x) ? x : 0;
            traits[r["id"]] = new TraitRow
            {
                id = r["id"], color = r["color"], power = I("power"), damage = I("damage"), selfDamage = I("self_damage"),
                onDiscard = r.TryGetValue("on_discard", out var od) ? od : "",
            };
        }
    }

    /// <summary>組合 key：元素排序後串起來（AAB、ABC…），不看順序。</summary>
    public static string ComboKey(IEnumerable<string> ids) => string.Concat(ids.OrderBy(x => x, StringComparer.Ordinal));

    // ---------- 名稱（多語言） ----------
    public static string ElementName(string id) => Loc.Get($"alchemy.element.{id}.name", id);
    public static string TraitName(string id) => Loc.Get($"alchemy.trait.{id}.name", id);
    public static string ComboName(string key) => Loc.Get($"alchemy.combo.{key}.name", key);
    public static string MaterialName(AlchemyMaterial m) =>
        ElementName(m.element) + (m.baseBonus != 0 ? (m.baseBonus > 0 ? "+" : "") + m.baseBonus : "") +
        (m.traits.Count > 0 ? "（" + string.Join("、", m.traits.Select(TraitName)) + "）" : "");

    // ---------- 素材 ----------
    /// <summary>解析一個素材：A、A+Active、A+2、A+Active+2（數字＝基礎值加成，其餘＝詞條）。</summary>
    public static AlchemyMaterial ParseMaterial(string spec)
    {
        var bits = (spec ?? "").Trim().Split('+').Select(x => x.Trim()).Where(x => x != "").ToList();
        if (bits.Count == 0) return null;
        var m = new AlchemyMaterial { element = bits[0] };
        foreach (var b in bits.Skip(1))
        {
            if (int.TryParse(b, out int n)) m.baseBonus += n;
            else m.traits.Add(b);
        }
        return m;
    }

    /// <summary>解析 alchemy 欄：A+Active|B+2|Stone。</summary>
    public static List<AlchemyMaterial> ParseGrant(string grant, out bool stone)
    {
        stone = false;
        var list = new List<AlchemyMaterial>();
        if (string.IsNullOrWhiteSpace(grant)) return list;
        foreach (var part in grant.Split('|'))
        {
            if (part.Trim() == "Stone") { stone = true; continue; }
            var m = ParseMaterial(part);
            if (m != null) list.Add(m);
        }
        return list;
    }

    /// <summary>卡牌說明的附加行：「素材：A（活性）、B+2」。</summary>
    public static string DescribeGrant(string grant)
    {
        var mats = ParseGrant(grant, out bool stone);
        var names = mats.Select(MaterialName).ToList();
        if (stone) names.Add(Loc.Get("alchemy.stone", "賢者之石"));
        return names.Count == 0 ? "" : Loc.Format("alchemy.grant", "素材：{m}", ("m", string.Join("、", names)));
    }

    public static void ResetBattle()
    {
        Slots.Clear();
        Stone = false;
        battleBase.Clear();
        DiscardedThisBattle = 0;
        TransmutedThisBattle = 0;
        TransmutedThisTurn = 0;
        keepNext.Clear();
        player = null;
        AlchemyPowers.ResetBattle();
        Changed?.Invoke();
    }

    static PlayerData player;
    static PlayerData Player() => player != null ? player : (player = UnityEngine.Object.FindAnyObjectByType<PlayerData>());

    /// <summary>隨機元素的寫法（alchemy 欄 Random、element_add(Random)）：放入時才決定種類。</summary>
    public const string RandomElement = "Random";
    static readonly System.Random randomPick = new System.Random();

    /// <summary>放入素材（滿了擠掉最舊的＝捨棄）。觸發「獲得元素時」的能力卡。</summary>
    public static void AddMaterial(AlchemyMaterial m)
    {
        if (m == null) return;
        if (m.element == RandomElement)
        {
            var ids = ElementIds.ToList();
            m = new AlchemyMaterial { element = ids[randomPick.Next(ids.Count)], traits = new List<string>(m.traits), baseBonus = m.baseBonus };
        }
        if (Element(m.element) == null) { Debug.LogWarning($"[Alchemy] 元素「{m.element}」不在 AlchemyElements.csv"); return; }
        Slots.Add(m);
        Changed?.Invoke();
        while (Slots.Count > SlotCount) DiscardAt(0);
        AlchemyPowers.OnElementAdded(m, Player());
    }

    // ---------- 調整素材順序／種類（攪拌棒、元素轉化、萬能溶劑） ----------
    /// <summary>最舊的元素移到最新（延後被擠掉）。</summary>
    public static void MoveOldestToNewest()
    {
        if (Slots.Count < 2) return;
        var m = Slots[0];
        Slots.RemoveAt(0);
        Slots.Add(m);
        Changed?.Invoke();
    }

    /// <summary>最新的元素轉成下一種（依 AlchemyElements.csv 的順序循環）。</summary>
    public static void CycleNewest()
    {
        if (Slots.Count == 0) return;
        var ids = ElementIds.ToList();
        var m = Slots[Slots.Count - 1];
        int i = ids.IndexOf(m.element);
        m.element = ids[(i + 1) % ids.Count];
        Changed?.Invoke();
    }

    /// <summary>所有元素變成最新元素的種類。</summary>
    public static void UnifyToNewest()
    {
        if (Slots.Count == 0) return;
        string e = Slots[Slots.Count - 1].element;
        foreach (var m in Slots) m.element = e;
        Changed?.Invoke();
    }

    /// <summary>打出卡牌後給素材（ActionBarManager 呼叫）。</summary>
    public static void OnCardPlayed(CardData card)
    {
        if (card == null || string.IsNullOrWhiteSpace(card.alchemy)) return;
        var mats = ParseGrant(card.alchemy, out bool stone);
        foreach (var m in mats) AddMaterial(m);
        if (stone) { Stone = true; Changed?.Invoke(); }
    }

    // ---------- 捨棄 ----------
    static int discardDepth;

    /// <summary>捨棄第 i 個素材：觸發詞條 on_discard、遺物 element_discarded、Discarded 事件。</summary>
    static void DiscardAt(int i)
    {
        if (i < 0 || i >= Slots.Count) return;
        var m = Slots[i];
        Slots.RemoveAt(i);
        DiscardedThisBattle++;
        Changed?.Invoke();
        if (discardDepth > 5) return;   // 捨棄效果又造成捨棄：避免無限連鎖
        discardDepth++;
        try
        {
            var p = Player();
            foreach (var t in m.traits)
            {
                var row = Trait(t);
                if (row != null && !string.IsNullOrWhiteSpace(row.onDiscard)) BattleCommands.Run(row.onDiscard, p);
            }
            BattleRelics.Fire("element_discarded");
            Discarded?.Invoke(m);
        }
        finally { discardDepth--; }
    }

    /// <summary>選取素材：oldest（最舊）、newest（最新）、all、或元素 id（A/B/C＝該元素全部）。</summary>
    public static List<AlchemyMaterial> Select(string target)
    {
        if (Slots.Count == 0) return new List<AlchemyMaterial>();
        switch (string.IsNullOrEmpty(target) ? "oldest" : target)
        {
            case "oldest": return new List<AlchemyMaterial> { Slots[0] };
            case "newest": return new List<AlchemyMaterial> { Slots[Slots.Count - 1] };
            case "all": return Slots.ToList();
            default: return Slots.Where(s => s.element == target).ToList();
        }
    }

    /// <summary>主動捨棄（卡牌/遺物）：target 同 Select，count＝最多捨棄幾個（all 不看 count）。回傳捨棄數。</summary>
    public static int Discard(string target, int count = 1)
    {
        var list = Select(target);
        if (target != "all") list = list.Take(Math.Max(1, count)).ToList();
        foreach (var m in list) DiscardAt(Slots.IndexOf(m));
        return list.Count;
    }

    // ---------- 基礎值 ----------
    /// <summary>本場戰鬥對某元素的基礎值 +n（alchemy_base 指令；"all"＝所有元素）。</summary>
    /// <summary>素材槽中最新的 n 個元素加上詞條（易燃物／結晶化／液化）。</summary>
    public static void AddTraitNewest(string trait, int n)
    {
        for (int i = Slots.Count - 1; i >= 0 && i >= Slots.Count - n; i--) Slots[i].traits.Add(trait);
        Changed?.Invoke();
    }

    public static void AddBattleBase(string element, int n)
    {
        foreach (var id in element == "all" ? ElementIds.ToList() : new List<string> { element })
            battleBase[id] = (battleBase.TryGetValue(id, out int v) ? v : 0) + n;
        Changed?.Invoke();
    }

    // ---------- 卡面顯示：素材文字標色、懸停說明（殺戮尖塔式關鍵字說明） ----------
    /// <summary>DescribeGrant 的上色版：元素名用元素色、詞條用詞條色，加粗。dark＝淺底（紙卡）用，顏色壓暗一點。</summary>
    public static string DescribeGrantRich(string grant, bool dark)
    {
        var mats = ParseGrant(grant, out bool stone);
        string Paint(string text, string hex) => $"<color={Shade(hex, dark)}><b>{text}</b></color>";
        var names = mats.Select(m =>
        {
            var el = Element(m.element);
            string s = Paint(ElementName(m.element) + (m.baseBonus != 0 ? (m.baseBonus > 0 ? "+" : "") + m.baseBonus : ""), el != null ? el.color : "#888888");
            if (m.traits.Count > 0) s += "（" + string.Join("、", m.traits.Select(t => Paint(TraitName(t), Trait(t)?.color ?? "#888888"))) + "）";
            return s;
        }).ToList();
        if (stone) names.Add(Paint(Loc.Get("alchemy.stone", "賢者之石"), Trait("Stone")?.color ?? "#E6BE3C"));
        return names.Count == 0 ? "" : Loc.Format("alchemy.grant", "素材：{m}", ("m", string.Join("、", names)));
    }

    static string Shade(string hex, bool dark)
    {
        if (!dark || !ColorUtility.TryParseHtmlString(hex, out var c)) return hex;
        return "#" + ColorUtility.ToHtmlStringRGB(c * 0.78f);
    }

    /// <summary>卡牌懸停說明：這張卡給的元素、詞條、賢者之石各一條（標題、說明、顏色），重複的只列一次。
    /// 數值含本場基礎值加成與遺物加成（和實際練成相同）。</summary>
    public static List<(string title, string body, string color)> GrantTips(string grant)
    {
        var list = new List<(string, string, string)>();
        if (string.IsNullOrWhiteSpace(grant)) return list;
        var seen = new HashSet<string>();
        var mats = ParseGrant(grant, out bool stone);
        foreach (var m in mats)
        {
            var el = Element(m.element);
            if (el == null) continue;
            int bonus = BaseBonusOf(m);
            if (seen.Add("E:" + m.element + ":" + bonus))
            {
                string name = ElementName(m.element) + (m.baseBonus != 0 ? (m.baseBonus > 0 ? "+" : "") + m.baseBonus : "");
                int n = MainValue(AddBase(el.effect, bonus));
                list.Add((Loc.Format("alchemy.tip.element", "{e} 練成元素", ("e", name)),
                          Loc.Format($"alchemy.element.{m.element}.desc", el.effect, ("n", n)), el.color));
            }
            foreach (var t in m.traits)
            {
                var tr = Trait(t);
                if (tr == null || !seen.Add("T:" + t)) continue;
                list.Add((TraitName(t), Loc.Format($"alchemy.trait.{t}.desc", t,
                    ("power", tr.power), ("damage", tr.damage), ("self", tr.selfDamage)), tr.color));
            }
        }
        if (stone)
        {
            var st = Trait("Stone");
            list.Add((Loc.Get("alchemy.stone", "賢者之石"), Loc.Format("alchemy.stone.desc", "", ("power", st != null ? st.power : 0)), st != null ? st.color : "#E6BE3C"));
        }
        return list;
    }

    /// <summary>指令腳本第一個指令的主要數值（說明用）。</summary>
    static int MainValue(string script)
    {
        var cmds = RunCommands.Parse(script);
        if (cmds.Count == 0) return 0;
        int i = MainArg(cmds[0].name);
        return i >= 0 && i < cmds[0].args.Count ? RunCommands.Value(cmds[0].args[i], new System.Random()) : 0;
    }

    /// <summary>素材練成時的基礎值加成合計。</summary>
    public static int BaseBonusOf(AlchemyMaterial m) =>
        m.baseBonus + (battleBase.TryGetValue(m.element, out int b) ? b : 0) + Relics.Stat("alchemy_base_" + m.element);

    /// <summary>把基礎值加成加到指令的主要數值上（和強化同一個位置；方向跟原數值相同，最低 0）。</summary>
    public static string AddBase(string script, int bonus)
    {
        if (bonus == 0) return script;
        var outCmds = new List<string>();
        var rng = new System.Random();
        foreach (var c in RunCommands.Parse(script))
        {
            var args = new List<string>(c.args);
            int index = MainArg(c.name);
            if (index >= 0 && index < args.Count && !args[index].EndsWith("%"))
            {
                int v = RunCommands.Value(args[index], rng);
                int mag = Math.Max(0, Math.Abs(v) + bonus);
                args[index] = (v < 0 ? -mag : mag).ToString();
            }
            outCmds.Add(args.Count > 0 ? $"{c.name}({string.Join(", ", args)})" : c.name);
        }
        return string.Join("; ", outCmds);
    }

    /// <summary>指令的「主要數值」在第幾個參數（-1＝沒有可調整的數值）。</summary>
    static int MainArg(string name) =>
        RoundUp.Contains(name) || name == "slot" || name == "draw" ? 0 : name == "effect" ? 1 : -1;

    /// <summary>目前若練成會得到的組合（不足 3 個＝null；坩堝多出的格子：看最新的 3 個）。</summary>
    public static string CurrentCombo => ComboOf(Slots);

    static string ComboOf(List<AlchemyMaterial> mats) =>
        mats.Count >= ComboSize ? ComboKey(mats.Skip(mats.Count - ComboSize).Select(s => s.element)) : null;

    /// <summary>參與詞條（含賢者之石）的加總。護目鏡：不穩定不再自損。</summary>
    public static (int power, int damage, int selfDamage) Modifiers()
    {
        int power = 0, damage = 0, self = 0;
        foreach (var t in Slots.SelectMany(s => s.traits))
        {
            var row = Trait(t);
            if (row == null) continue;
            power += row.power; damage += row.damage; self += row.selfDamage;
        }
        if (Stone) power += Trait("Stone")?.power ?? 0;
        var p = Player();
        if (p != null && p.effects != null && p.effects.Has(EffectController.EffectId.Goggles)) self = 0;
        return (power, damage, self);
    }

    /// <summary>
    /// 練成：素材效果（含基礎值加成）→ 組合效果 → 詞條副作用；素材與賢者之石消耗（不算捨棄）。回傳結果說明。
    /// opt：額外傷害%（轟！！）、重複次數（大練成）、回填造成的傷害（鏡像練成）。
    /// 惰性指定的元素參與練成但不消耗，練成後放回素材槽（當作最舊的）。
    /// </summary>
    public static string Transmute(PlayerData p, TransmuteOptions opt = null)
    {
        if (opt == null) opt = new TransmuteOptions();
        if (Slots.Count == 0 && !Stone) return Loc.Get("alchemy.empty", "沒有素材，練成失敗");
        var (power, damage, self) = Modifiers();
        damage = (100 + damage) * Math.Max(1, opt.damageMultiplier) - 100;   // ×(1+damage%) 再乘倍率
        var used = Slots.ToList();
        string combo = CurrentCombo;
        var kept = keepNext.Count > 0 ? used.Where(m => keepNext.Contains(m.element)).ToList() : new List<AlchemyMaterial>();
        keepNext.Clear();
        var before = EnemyHealthSnapshot();
        // 先清空再結算：效果裡若又給素材／捨棄，不會動到這次參與的素材
        Slots.Clear();
        Stone = false;
        int times = Math.Max(1, opt.repeat);
        for (int r = 0; r < times; r++)
        {
            foreach (var m in used)
            {
                var el = Element(m.element);
                if (el != null) BattleCommands.Run(Scale(AddBase(el.effect, BaseBonusOf(m)), power, damage), p);
            }
            string comboEffect = combo != null ? Combo(combo) : null;
            if (comboEffect != null) BattleCommands.Run(Scale(comboEffect, power, damage), p);
            if (self > 0) BattleCommands.Run($"lose_hp({self})", p);

            TransmutedThisBattle++;
            TransmutedThisTurn++;
            BattleRelics.Fire("transmute");
            Transmuted?.Invoke(used, combo);
            AlchemyPowers.OnTransmuted(p, TransmutedThisTurn == 1);
        }
        if (kept.Count > 0)
        {
            Slots.InsertRange(0, kept);
            while (Slots.Count > SlotCount) DiscardAt(0);
        }
        opt.damageDealt = DamageSince(before);

        string result = combo != null ? Loc.Format("alchemy.resultCombo", "練成：{c}", ("c", ComboName(combo)))
                                      : Loc.Format("alchemy.result", "練成：{n} 個素材", ("n", used.Count));
        if (power != 0) result += $"（+{power}%）";
        if (times > 1) result += " ×" + times;
        Changed?.Invoke();
        return result;
    }

    /// <summary>敵人目前的 HP＋格擋值（計算練成造成的傷害用）。</summary>
    static Dictionary<Unit, int> EnemyHealthSnapshot()
    {
        var d = new Dictionary<Unit, int>();
        foreach (var u in Unit.All)
            if (u != null && !u.IsDead && u.CompareTag("Enemy") && u.health != null) d[u] = u.health.HP + u.health.Guard;
        return d;
    }

    static int DamageSince(Dictionary<Unit, int> before)
    {
        int sum = 0;
        foreach (var kv in before)
        {
            if (kv.Key == null) { sum += kv.Value; continue; }   // 物件已被刪除＝被打死
            int now = kv.Key.health != null ? kv.Key.health.HP + kv.Key.health.Guard : 0;
            sum += Math.Max(0, kv.Value - now);
        }
        return sum;
    }

    /// <summary>戰鬥指令（BattleCommands 轉過來）：element_add / element_discard / element_base / element_trait / alchemy_base / transmute。</summary>
    public static void Command(string name, List<string> args, PlayerData p, System.Random rng)
    {
        string A(int i) => i < args.Count ? args[i] : "";
        switch (name)
        {
            case "element_add":      // element_add(A+Active+2)
                AddMaterial(ParseMaterial(A(0)));
                break;
            case "element_discard":  // element_discard(oldest|newest|all|A[, 數量])
                Discard(A(0), args.Count > 1 ? RunCommands.Value(A(1), rng) : 1);
                break;
            case "element_base":     // element_base(n[, oldest|newest|all|A])：槽中素材基礎值 +n（預設 all）
            {
                int n = RunCommands.Value(A(0), rng);
                foreach (var m in Select(args.Count > 1 ? A(1) : "all")) m.baseBonus += n;
                Changed?.Invoke();
                break;
            }
            case "element_trait":    // element_trait(詞條[, oldest|newest|all|A])：槽中素材加詞條（預設 newest）
                foreach (var m in Select(args.Count > 1 ? A(1) : "newest")) m.traits.Add(A(0));
                Changed?.Invoke();
                break;
            case "alchemy_base":     // alchemy_base(A|all, n)：本場戰鬥該元素基礎值 +n
                AddBattleBase(A(0), RunCommands.Value(A(1), rng));
                break;
            case "transmute":        // 立刻練成一次
                BattleHUD.Toast(Transmute(p));
                break;
        }
    }

    // 強化規則（使用者定案 2026-12-06）：
    //   無條件進位：guard、damage_all、heal、advance（第 1 個參數）
    //   無條件捨去（要真的跨過下一個整數才增加）：draw、slot（第 1 個參數）、effect 的層數（第 2 個參數）
    //   不放大：lose_hp（代價）、effect 的回合數
    static readonly HashSet<string> RoundUp = new HashSet<string> { "guard", "damage_all", "heal", "advance" };

    /// <summary>
    /// 數值 ×(1+power%)×(1+damage%)；roundUp＝無條件進位，否則無條件捨去。
    /// 用整數運算避免浮點誤差（10×1.1 用浮點會變 11.0000001 → 進位成 12）；負數（推遲）以絕對值計算。
    /// </summary>
    public static int ScaleValue(int value, int power, int damage, bool roundUp = true)
    {
        long num = (long)Math.Abs(value) * (100 + power) * (100 + damage);
        long scaled = roundUp ? (num + 9999) / 10000 : num / 10000;   // 除以 100×100
        return (int)(value < 0 ? -scaled : scaled);
    }

    /// <summary>把指令裡的數值依 power/damage 放大（見 ScaleValue）。</summary>
    public static string Scale(string script, int power, int damage)
    {
        if (power == 0 && damage == 0) return script;
        var rng = new System.Random();
        var outCmds = new List<string>();
        foreach (var c in RunCommands.Parse(script))
        {
            var args = new List<string>(c.args);
            int index = MainArg(c.name);
            if (index >= 0 && index < args.Count && !args[index].EndsWith("%"))
            {
                int v = RunCommands.Value(args[index], rng);
                args[index] = ScaleValue(v, power, c.name == "damage_all" ? damage : 0, RoundUp.Contains(c.name)).ToString();
            }
            outCmds.Add(args.Count > 0 ? $"{c.name}({string.Join(", ", args)})" : c.name);
        }
        return string.Join("; ", outCmds);
    }
}
