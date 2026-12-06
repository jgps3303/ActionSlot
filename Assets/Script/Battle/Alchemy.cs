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
public static class Alchemy
{
    public const int SlotCount = 3;
    public static readonly List<AlchemyMaterial> Slots = new List<AlchemyMaterial>();
    public static bool Stone { get; private set; }
    /// <summary>本場戰鬥捨棄過的素材數（給「依捨棄數量」的卡用）。</summary>
    public static int DiscardedThisBattle { get; private set; }
    /// <summary>本場戰鬥練成過的次數。</summary>
    public static int TransmutedThisBattle { get; private set; }

    /// <summary>素材或賢者之石變動（面板刷新）。</summary>
    public static event Action Changed;
    /// <summary>素材被捨棄（擠掉或主動捨棄；練成消耗不算）。</summary>
    public static event Action<AlchemyMaterial> Discarded;
    /// <summary>練成完成（參與的素材、組合 key 或 null）。</summary>
    public static event Action<List<AlchemyMaterial>, string> Transmuted;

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
        player = null;
        Changed?.Invoke();
    }

    static PlayerData player;
    static PlayerData Player() => player != null ? player : (player = UnityEngine.Object.FindAnyObjectByType<PlayerData>());

    /// <summary>放入素材（滿了擠掉最舊的＝捨棄）。</summary>
    public static void AddMaterial(AlchemyMaterial m)
    {
        if (m == null) return;
        if (Element(m.element) == null) { Debug.LogWarning($"[Alchemy] 元素「{m.element}」不在 AlchemyElements.csv"); return; }
        Slots.Add(m);
        Changed?.Invoke();
        while (Slots.Count > SlotCount) DiscardAt(0);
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
    public static void AddBattleBase(string element, int n)
    {
        foreach (var id in element == "all" ? ElementIds.ToList() : new List<string> { element })
            battleBase[id] = (battleBase.TryGetValue(id, out int v) ? v : 0) + n;
        Changed?.Invoke();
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

    /// <summary>目前若練成會得到的組合（不足 3 個＝null）。</summary>
    public static string CurrentCombo => Slots.Count == SlotCount ? ComboKey(Slots.Select(s => s.element)) : null;

    /// <summary>參與詞條（含賢者之石）的加總。</summary>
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
        return (power, damage, self);
    }

    /// <summary>練成：素材效果（含基礎值加成）→ 組合效果 → 詞條副作用；素材與賢者之石消耗（不算捨棄）。回傳結果說明。</summary>
    public static string Transmute(PlayerData p)
    {
        if (Slots.Count == 0 && !Stone) return Loc.Get("alchemy.empty", "沒有素材，練成失敗");
        var (power, damage, self) = Modifiers();
        var used = Slots.ToList();
        string combo = CurrentCombo;
        // 先清空再結算：效果裡若又給素材／捨棄，不會動到這次參與的素材
        Slots.Clear();
        Stone = false;
        foreach (var m in used)
        {
            var el = Element(m.element);
            if (el != null) BattleCommands.Run(Scale(AddBase(el.effect, BaseBonusOf(m)), power, damage), p);
        }
        string comboEffect = combo != null ? Combo(combo) : null;
        if (comboEffect != null) BattleCommands.Run(Scale(comboEffect, power, damage), p);
        if (self > 0) BattleCommands.Run($"lose_hp({self})", p);

        TransmutedThisBattle++;
        string result = combo != null ? Loc.Format("alchemy.resultCombo", "練成：{c}", ("c", ComboName(combo)))
                                      : Loc.Format("alchemy.result", "練成：{n} 個素材", ("n", used.Count));
        if (power != 0) result += $"（+{power}%）";
        Changed?.Invoke();
        BattleRelics.Fire("transmute");
        Transmuted?.Invoke(used, combo);
        return result;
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
