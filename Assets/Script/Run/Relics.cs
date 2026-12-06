using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>遺物表的一列（Relics.csv）。</summary>
public class RelicRow
{
    public string id, rarity, trigger, effect, color;
    public string character;   // 限定角色（BARD／ALCHEMIST；空白＝都會出現）
    public int perBattle;   // 每場戰鬥最多觸發幾次（0＝不限）
    public int counter;     // 每累積 N 次觸發條件才生效一次（0＝每次）
    public int charges;     // 整局可用次數（0＝無限；用完變灰）

    /// <summary>
    /// 觸發段：effect 可寫「時機: 指令 / 時機: 指令」做複合遺物（例：battle_start: effect(Strength, 2) / turn_start: lose_hp(1)）；
    /// 沒寫時機前綴＝單一段，用 trigger 欄。次數限制（per_battle/counter/charges）以整個遺物計。
    /// </summary>
    public List<(string trigger, string effect)> parts = new List<(string, string)>();

    public string Name => Loc.Get($"relic.{id}.name", id);
    public string Desc => Loc.Get($"relic.{id}.desc", "");
}

/// <summary>冒險中持有的遺物（存檔用）。</summary>
[Serializable]
public class RelicState
{
    public string id;
    public int counter;      // 計數進度
    public int charges;      // 剩餘次數（表格 charges 為 0 時不用）
    public int battleUses;   // 本場戰鬥已觸發次數
}

/// <summary>
/// 遺物系統。觸發時機（Relics.csv 的 trigger）：
///   冒險端（效果用 RunCommands 指令）：pickup 撿到時、battle_end 戰鬥勝利後、pass_start 經過起點、rest 休息處
///   戰鬥端（效果用 BattleCommands 指令）：battle_start、turn_start（玩家回合開始）、card_played、hp_below_half（HP 降到一半以下）
///   持續：passive，效果寫 stat(名稱, 值)，由程式在對應處讀 Relics.Stat(名稱)
/// </summary>
public static class Relics
{
    public static readonly string[] RunTriggers = { "pickup", "battle_end", "pass_start", "rest" };
    public static readonly string[] BattleTriggers = { "battle_start", "turn_start", "card_played", "hp_below_half", "element_discarded", "transmute" };
    /// <summary>passive 可用的 stat 名稱（程式有讀的才有效）。</summary>
    public static readonly string[] Stats = { "draw", "map_dice", "shop_discount", "card_choices", "burn_bonus", "card_cost", "free_first" };

    /// <summary>遺物獲得／觸發／次數變化時通知（遺物列刷新、閃一下）。</summary>
    public static event Action Changed;
    public static event Action<string> Triggered;

    static Dictionary<string, RelicRow> rows;

    public static IEnumerable<RelicRow> All { get { Load(); return rows.Values; } }
    public static RelicRow Row(string id) { Load(); return id != null && rows.TryGetValue(id, out var r) ? r : null; }

    static void Load()
    {
        if (rows != null) return;
        rows = new Dictionary<string, RelicRow>();
        foreach (var r in GameData.Rows("Relics"))
        {
            int I(string k) => r.TryGetValue(k, out var v) && int.TryParse(v, out int x) ? x : 0;
            rows[r["id"]] = new RelicRow
            {
                id = r["id"], rarity = r["rarity"], trigger = r["trigger"], effect = r["effect"],
                color = r.TryGetValue("color", out var c) ? c : "", perBattle = I("per_battle"), counter = I("counter"), charges = I("charges"),
                character = r.TryGetValue("class", out var cl) ? cl : "",
            };
            rows[r["id"]].parts = ParseParts(r["trigger"], r["effect"]);
        }
    }

    static readonly System.Text.RegularExpressions.Regex PartRx = new System.Text.RegularExpressions.Regex(@"^([a-z_]+)\s*:\s*(.*)$");

    /// <summary>拆「時機: 指令 / 時機: 指令」。</summary>
    public static List<(string, string)> ParseParts(string trigger, string effect)
    {
        var list = new List<(string, string)>();
        var segs = RunCommands.SplitTop(effect ?? "", '/');
        if (segs.Count > 0 && segs.All(s => PartRx.IsMatch(s)))
            foreach (var s in segs) { var m = PartRx.Match(s); list.Add((m.Groups[1].Value, m.Groups[2].Value.Trim())); }
        else list.Add((trigger, effect ?? ""));
        return list;
    }

    static RunState S => RunManager.Active ? RunManager.Instance.State : null;

    public static bool Has(string id) => S != null && S.relics.Any(r => r.id == id);

    /// <summary>持續效果加總：所有 passive 遺物的 stat(name, n)。</summary>
    public static int Stat(string name)
    {
        if (S == null) return 0;
        // 快取：GetCardCost 每幀對每張手牌都會問；持有的遺物（狀態物件、數量）沒變就直接回傳
        if (statOwner != S || statCount != S.relics.Count) { statCache.Clear(); statOwner = S; statCount = S.relics.Count; }
        if (statCache.TryGetValue(name, out int cached)) return cached;
        int sum = 0;
        foreach (var st in S.relics)
        {
            var row = Row(st.id);
            if (row == null) continue;
            foreach (var (trig, eff) in row.parts)
            {
                if (trig != "passive") continue;
                foreach (var c in RunCommands.Parse(eff))
                    if (c.name == "stat" && c.args.Count >= 2 && c.args[0] == name && int.TryParse(c.args[1].Replace("+", ""), out int v)) sum += v;
            }
        }
        statCache[name] = sum;
        return sum;
    }

    static readonly Dictionary<string, int> statCache = new Dictionary<string, int>();
    static RunState statOwner;
    static int statCount = -1;

    /// <summary>隨機抽遺物（排除已持有）。pool：random（普通＋稀有）、common、rare、boss、shop。</summary>
    public static List<RelicRow> Options(string pool, int count, System.Random rng)
    {
        var owned = S != null ? new HashSet<string>(S.relics.Select(r => r.id)) : new HashSet<string>();
        var weights = pool == "random" ? new Dictionary<string, float> { { "common", 65 }, { "rare", 35 } }
                                       : new Dictionary<string, float> { { pool, 1 } };
        var result = new List<RelicRow>();
        for (int i = 0; i < count; i++)
        {
            var who = S != null ? S.character.ToString() : "";
            var left = All.Where(r => weights.ContainsKey(r.rarity) && !owned.Contains(r.id) && !result.Contains(r)
                                      && (string.IsNullOrEmpty(r.character) || r.character == who)).ToList();
            if (left.Count == 0) break;
            float total = left.Sum(r => weights[r.rarity]), roll = (float)rng.NextDouble() * total;
            var pick = left[left.Count - 1];
            foreach (var r in left) { roll -= weights[r.rarity]; if (roll <= 0) { pick = r; break; } }
            result.Add(pick);
        }
        return result;
    }

    /// <summary>獲得遺物並觸發 pickup 效果。</summary>
    public static IEnumerator Gain(RelicRow row, CommandContext ctx)
    {
        if (row == null || ctx.S == null || ctx.S.relics.Any(r => r.id == row.id)) yield break;
        ctx.S.relics.Add(new RelicState { id = row.id, charges = row.charges });
        ctx.notes.Add(Loc.Format("cmd.relic", "獲得遺物 {r}", ("r", row.Name)));
        Changed?.Invoke();
        foreach (var (trig, eff) in row.parts)
            if (trig == "pickup") yield return RunCommands.Run(eff, ctx);
    }

    /// <summary>判斷能不能觸發（計數、每場上限、次數），能的話消耗並回傳 true。</summary>
    public static bool TryConsume(RelicState st, RelicRow row)
    {
        if (row.charges > 0 && st.charges <= 0) return false;
        if (row.perBattle > 0 && st.battleUses >= row.perBattle) return false;
        if (row.counter > 0)
        {
            st.counter++;
            if (st.counter < row.counter) { Changed?.Invoke(); return false; }
            st.counter = 0;
        }
        st.battleUses++;
        if (row.charges > 0) st.charges--;
        Changed?.Invoke();          // 先重建圖示
        Triggered?.Invoke(row.id);  // 再讓新圖示閃一下
        return true;
    }

    /// <summary>可觸發的遺物（持有、trigger 相符）。</summary>
    public static IEnumerable<(RelicState st, RelicRow row, string effect)> With(string trigger)
    {
        if (S == null) yield break;
        foreach (var st in S.relics.ToList())
        {
            var row = Row(st.id);
            if (row == null) continue;
            foreach (var (trig, eff) in row.parts)
                if (trig == trigger) yield return (st, row, eff);
        }
    }

    /// <summary>冒險端觸發（battle_end / pass_start / rest）：效果用 RunCommands 執行。</summary>
    public static IEnumerator RunTrigger(string trigger, CommandContext ctx)
    {
        foreach (var (st, row, effect) in With(trigger))
            if (TryConsume(st, row))
                yield return RunCommands.Run(effect, ctx);
    }

    /// <summary>新的一場戰鬥：每場次數歸零。</summary>
    public static void ResetBattle()
    {
        if (S == null) return;
        foreach (var st in S.relics) st.battleUses = 0;
        Changed?.Invoke();
    }

    /// <summary>遺物說明（名稱、稀有度、說明、計數/次數）。</summary>
    public static string Tooltip(RelicState st, RelicRow row)
    {
        string extra = "";
        if (row.counter > 0) extra += "\n" + Loc.Format("relic.counter", "計數 {n}/{m}", ("n", st?.counter ?? 0), ("m", row.counter));
        if (row.charges > 0) extra += "\n" + Loc.Format("relic.charges", "剩餘 {n} 次", ("n", st?.charges ?? row.charges));
        if (row.perBattle > 0) extra += "\n" + Loc.Format("relic.perBattle", "每場戰鬥 {n} 次", ("n", row.perBattle));
        return $"<b>{row.Name}</b>  <size=18>{Loc.Get("relic.rarity." + row.rarity, row.rarity)}</size>\n{row.Desc}{extra}";
    }
}
