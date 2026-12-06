using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>一個素材（元素＋詞條）。</summary>
public class AlchemyMaterial
{
    public string element;                          // A / B / C（AlchemyElements.csv）
    public List<string> traits = new List<string>(); // 詞條（AlchemyTraits.csv）：Active、Unstable…
}

/// <summary>
/// 鍊金術士的「練成」（戰鬥中）。
/// - 卡牌的 alchemy 欄（Cards.csv）在打出後給素材，寫法：A、A+Active、A|B（多個）、Stone（賢者之石）
/// - 素材槽 3 格，滿了再放會把最舊的擠掉；另有一格賢者之石（隱藏槽）
/// - 練成：每個素材觸發自己的元素效果（AlchemyElements.csv）；剛好 3 個時再觸發組合效果（AlchemyCombos.csv，不看順序）
///   參與的詞條加總後套用到整次練成（AlchemyTraits.csv：power 所有數值 +%、damage 傷害 +%、self_damage 自己失去 HP）；
///   賢者之石參與時 power 再加上 Stone 列的值。練成後素材與賢者之石都消耗掉。
/// 數值、名稱都在表格；效果指令用 BattleCommands（guard、damage_all、advance…）。
/// </summary>
public static class Alchemy
{
    public const int SlotCount = 3;
    public static readonly List<AlchemyMaterial> Slots = new List<AlchemyMaterial>();
    public static bool Stone { get; private set; }

    /// <summary>素材或賢者之石變動（面板刷新）。</summary>
    public static event Action Changed;

    // ---------- 表格 ----------
    public class ElementRow { public string id, color, effect; }
    public class TraitRow { public string id, color; public int power, damage, selfDamage; }
    static Dictionary<string, ElementRow> elements;
    static Dictionary<string, string> combos;
    static Dictionary<string, TraitRow> traits;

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
            traits[r["id"]] = new TraitRow { id = r["id"], color = r["color"], power = I("power"), damage = I("damage"), selfDamage = I("self_damage") };
        }
    }

    /// <summary>組合 key：元素排序後串起來（AAB、ABC…），不看順序。</summary>
    public static string ComboKey(IEnumerable<string> ids) => string.Concat(ids.OrderBy(x => x, StringComparer.Ordinal));

    // ---------- 名稱（多語言） ----------
    public static string ElementName(string id) => Loc.Get($"alchemy.element.{id}.name", id);
    public static string TraitName(string id) => Loc.Get($"alchemy.trait.{id}.name", id);
    public static string ComboName(string key) => Loc.Get($"alchemy.combo.{key}.name", key);
    public static string MaterialName(AlchemyMaterial m) =>
        ElementName(m.element) + (m.traits.Count > 0 ? "（" + string.Join("、", m.traits.Select(TraitName)) + "）" : "");

    // ---------- 素材 ----------
    /// <summary>解析 alchemy 欄：A+Active|B|Stone。</summary>
    public static List<AlchemyMaterial> ParseGrant(string grant, out bool stone)
    {
        stone = false;
        var list = new List<AlchemyMaterial>();
        if (string.IsNullOrWhiteSpace(grant)) return list;
        foreach (var part in grant.Split('|'))
        {
            var bits = part.Trim().Split('+').Select(x => x.Trim()).Where(x => x != "").ToList();
            if (bits.Count == 0) continue;
            if (bits[0] == "Stone") { stone = true; continue; }
            list.Add(new AlchemyMaterial { element = bits[0], traits = bits.Skip(1).ToList() });
        }
        return list;
    }

    /// <summary>卡牌說明的附加行：「素材：A（活性）、B」。</summary>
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
        Changed?.Invoke();
    }

    /// <summary>打出卡牌後給素材（ActionBarManager 呼叫）。</summary>
    public static void OnCardPlayed(CardData card)
    {
        if (card == null || string.IsNullOrWhiteSpace(card.alchemy)) return;
        var mats = ParseGrant(card.alchemy, out bool stone);
        foreach (var m in mats)
        {
            if (Element(m.element) == null) { Debug.LogWarning($"[Alchemy] 元素「{m.element}」不在 AlchemyElements.csv"); continue; }
            Slots.Add(m);
            while (Slots.Count > SlotCount) Slots.RemoveAt(0);   // 擠掉最舊的
        }
        if (stone) Stone = true;
        Changed?.Invoke();
    }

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

    /// <summary>練成：素材效果 → 組合效果 → 詞條副作用；素材與賢者之石消耗。回傳結果說明。</summary>
    public static string Transmute(PlayerData p)
    {
        if (Slots.Count == 0 && !Stone) return Loc.Get("alchemy.empty", "沒有素材，練成失敗");
        var (power, damage, self) = Modifiers();
        foreach (var m in Slots)
        {
            var el = Element(m.element);
            if (el != null) BattleCommands.Run(Scale(el.effect, power, damage), p);
        }
        string combo = CurrentCombo;
        string comboEffect = combo != null ? Combo(combo) : null;
        if (comboEffect != null) BattleCommands.Run(Scale(comboEffect, power, damage), p);
        if (self > 0) BattleCommands.Run($"lose_hp({self})", p);

        string result = combo != null ? Loc.Format("alchemy.resultCombo", "練成：{c}", ("c", ComboName(combo)))
                                      : Loc.Format("alchemy.result", "練成：{n} 個素材", ("n", Slots.Count));
        if (power != 0) result += $"（+{power}%）";
        Slots.Clear();
        Stone = false;
        Changed?.Invoke();
        return result;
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
            int index = RoundUp.Contains(c.name) || c.name == "slot" || c.name == "draw" ? 0 : c.name == "effect" ? 1 : -1;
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
