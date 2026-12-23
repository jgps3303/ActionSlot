using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>需要玩家選擇的指令（加卡三選一、從牌組選卡）由介面實作。</summary>
public interface IRunUI
{
    /// <summary>從 options 選一張（picked(null)＝跳過）。</summary>
    IEnumerator PickCard(string title, List<CardData> options, Action<CardData> picked);
    /// <summary>從牌組選一張（filter 篩選；upgradePreview＝顯示升級前後；picked(null)＝取消）。</summary>
    IEnumerator PickFromDeck(string title, Func<CardSave, bool> filter, bool upgradePreview, Action<CardSave> picked);
    /// <summary>點骰子展開六面，選一面（picked(-1)＝取消）。preview＝要加上的效果說明。</summary>
    IEnumerator PickDiceFace(string title, string preview, List<DiceManager.DiceFace> faces, Action<int> picked);
    /// <summary>遺物 N 選一（picked(null)＝跳過）。</summary>
    IEnumerator PickRelic(string title, List<RelicRow> options, Action<RelicRow> picked);
}

/// <summary>執行指令時的狀態。</summary>
public class CommandContext
{
    public RunState S;
    public System.Random rng;
    public IRunUI ui;
    public readonly List<string> notes = new List<string>();   // 結果訊息（給玩家看）
    public int extraSteps;                                    // move(n) 累計（只在地圖擲骰時有意義）
    public bool cancelled;                                     // 玩家取消了需要選擇的指令（例如休息時取消升級）
    public TileState tile;                                     // 觸發的格子（事件：anchor／visits 用）
    public string eventId;                                     // 執行中的事件
    public string battle;                                      // battle(...) 要求開戰（事件結束後進戰鬥）
}

/// <summary>
/// 指令系統（寶箱、休息、戰鬥獎勵、地圖附魔、事件 M4、遺物 M5 共用）。
/// 寫法：名稱(參數, 參數); 名稱(參數)… 數值可寫 30~50（隨機範圍）、+5、-5、30%。
/// 指令說明見 MAP_PLAN.md「事件腳本」。
/// </summary>
public static class RunCommands
{
    public static readonly string[] Known =
        { "money", "hp", "maxhp", "heal", "card.reward", "card.add", "card.remove", "card.upgrade", "dice.face", "dice.enchant", "move", "battle", "relic", "anchor", "unanchor", "stat" };

    public struct Command { public string name; public List<string> args; }

    // ---------- 解析 ----------
    /// <summary>以「最外層」的分隔字元切開（括號內的不切）。</summary>
    public static List<string> SplitTop(string s, char sep)
    {
        var list = new List<string>();
        int depth = 0, start = 0;
        for (int i = 0; i < s.Length; i++)
        {
            if (s[i] == '(') depth++;
            else if (s[i] == ')') depth--;
            else if (s[i] == sep && depth == 0) { list.Add(s.Substring(start, i - start)); start = i + 1; }
        }
        list.Add(s.Substring(start));
        return list.Select(x => x.Trim()).Where(x => x != "").ToList();
    }

    public static List<Command> Parse(string script, List<string> errors = null)
    {
        var result = new List<Command>();
        if (string.IsNullOrWhiteSpace(script)) return result;
        foreach (var part in SplitTop(script, ';'))
        {
            int p = part.IndexOf('(');
            var cmd = new Command { args = new List<string>() };
            if (p < 0) cmd.name = part.Trim();
            else
            {
                if (!part.EndsWith(")")) { errors?.Add($"「{part}」括號不完整"); continue; }
                cmd.name = part.Substring(0, p).Trim();
                cmd.args = SplitTop(part.Substring(p + 1, part.Length - p - 2), ',');
            }
            if (!Known.Contains(cmd.name)) errors?.Add($"未知指令「{cmd.name}」");
            result.Add(cmd);
        }
        return result;
    }

    /// <summary>數值：30~50（範圍）、+5、-5。</summary>
    public static int Value(string s, System.Random rng)
    {
        s = s.Trim().Replace("+", "");
        int t = s.IndexOf('~');
        if (t > 0 && int.TryParse(s.Substring(0, t), out int a) && int.TryParse(s.Substring(t + 1), out int b))
            return rng.Next(Math.Min(a, b), Math.Max(a, b) + 1);
        return int.TryParse(s, out int v) ? v : 0;
    }

    static string Signed(int n) => (n >= 0 ? "+" : "") + n;

    // ---------- 執行 ----------
    public static IEnumerator Run(string script, CommandContext ctx)
    {
        var errors = new List<string>();
        var cmds = Parse(script, errors);
        foreach (var e in errors) Debug.LogWarning($"[RunCommands] {e}（{script}）");
        var S = ctx.S;
        foreach (var c in cmds)
        {
            if (ctx.cancelled || S.gameOver) yield break;   // 玩家取消選擇（後面的代價不扣）或已死亡
            string A(int i) => i < c.args.Count ? c.args[i] : "";
            switch (c.name)
            {
                case "money":
                {
                    int n = Value(A(0), ctx.rng);
                    S.gold = Mathf.Max(0, S.gold + n);
                    ctx.notes.Add(Loc.Format("cmd.money", "金錢 {n}", ("n", Signed(n))));
                    break;
                }
                case "hp":
                {
                    int n = Value(A(0), ctx.rng);
                    S.hp = Mathf.Clamp(S.hp + n, 0, S.maxHp);
                    ctx.notes.Add(Loc.Format("cmd.hp", "HP {n}", ("n", Signed(n))));
                    if (S.hp <= 0) { S.gameOver = true; S.lastMessage = Loc.Get("run.defeat", "戰敗……冒險結束"); }
                    break;
                }
                case "maxhp":
                {
                    int n = Value(A(0), ctx.rng);
                    S.maxHp = Mathf.Max(1, S.maxHp + n);
                    S.hp = Mathf.Clamp(S.hp + Mathf.Max(0, n), 0, S.maxHp);
                    ctx.notes.Add(Loc.Format("cmd.maxhp", "最大 HP {n}", ("n", Signed(n))));
                    break;
                }
                case "heal":
                {
                    string a = A(0);
                    int n = a.EndsWith("%") ? Mathf.CeilToInt(S.maxHp * Value(a.TrimEnd('%'), ctx.rng) / 100f) : Value(a, ctx.rng);
                    int before = S.hp;
                    S.hp = Mathf.Min(S.maxHp, S.hp + Mathf.Max(0, n));
                    ctx.notes.Add(Loc.Format("cmd.heal", "回復 {n} HP", ("n", S.hp - before)));
                    break;
                }
                case "card.reward":
                {
                    int count = (c.args.Count > 1 ? Mathf.Max(1, Value(A(1), ctx.rng)) : 3) + Relics.Stat("card_choices");
                    var options = RewardOptions(A(0), count, ctx.rng);
                    if (options.Count == 0) break;
                    CardData picked = null;
                    if (ctx.ui != null) yield return ctx.ui.PickCard(Loc.Get("ui.pickReward", "選擇一張卡加入牌組"), options, x => picked = x);
                    if (picked != null)
                    {
                        S.deck.Add(new CardSave { id = picked.cardName, upgraded = picked.upgraded });
                        ctx.notes.Add(Loc.Format("cmd.cardAdd", "獲得 {c}", ("c", picked.DisplayName)));
                    }
                    break;
                }
                case "card.add":
                {
                    var id = A(0);
                    if (CardFactory.CreateCard(id) == null) { Debug.LogWarning($"[RunCommands] card.add：卡牌「{id}」不存在"); break; }
                    bool up = A(1) == "upgraded";
                    S.deck.Add(new CardSave { id = id, upgraded = up });
                    ctx.notes.Add(Loc.Format("cmd.cardAdd", "獲得 {c}", ("c", CardName(id, up))));
                    break;
                }
                case "card.remove":
                case "card.upgrade":
                {
                    bool upgrade = c.name == "card.upgrade";
                    Func<CardSave, bool> filter = upgrade ? (x => !x.upgraded) : (Func<CardSave, bool>)(x => true);
                    CardSave target = null;
                    string mode = A(0);
                    if (mode == "choose" || mode == "")
                    {
                        if (ctx.ui != null)
                            yield return ctx.ui.PickFromDeck(
                                upgrade ? Loc.Get("ui.pickUpgrade", "選擇要升級的卡") : Loc.Get("ui.pickRemove", "選擇要移除的卡"),
                                filter, upgrade, x => target = x);
                        if (target == null) { ctx.cancelled = true; break; }
                    }
                    else if (mode == "random")
                    {
                        var pool = S.deck.Where(filter).ToList();
                        if (pool.Count > 0) target = pool[ctx.rng.Next(pool.Count)];
                    }
                    else target = S.deck.FirstOrDefault(x => x.id == mode && filter(x));
                    if (target == null) break;
                    if (upgrade)
                    {
                        target.upgraded = true;
                        ctx.notes.Add(Loc.Format("cmd.cardUpgrade", "升級 {c}", ("c", CardName(target.id, true))));
                    }
                    else
                    {
                        S.deck.Remove(target);
                        ctx.notes.Add(Loc.Format("cmd.cardRemove", "移除 {c}", ("c", CardName(target.id, target.upgraded))));
                    }
                    break;
                }
                case "dice.face":
                {
                    int n = Value(A(1), ctx.rng);
                    int face = -1;
                    if (A(0) == "choose" && ctx.ui != null)
                    {
                        yield return ctx.ui.PickDiceFace(Loc.Get("ui.pickFace", "選擇骰面"), Loc.Format("cmd.diceFacePreview", "點數 {n}", ("n", Signed(n))), S.dice, x => face = x);
                        if (face < 0) { ctx.cancelled = true; break; }
                    }
                    else face = A(0) == "random" || A(0) == "choose" || A(0) == "" ? ctx.rng.Next(S.dice.Count) : Mathf.Clamp(Value(A(0), ctx.rng), 0, S.dice.Count - 1);
                    S.dice[face].point = Mathf.Max(0, S.dice[face].point + n);
                    ctx.notes.Add(Loc.Format("cmd.diceFace", "骰面點數 {n}（現在 {p}）", ("n", Signed(n)), ("p", S.dice[face].point)));
                    break;
                }
                case "dice.enchant":
                {
                    // dice.enchant(map, 指令) ／ dice.enchant(battle, 效果, 值, 回合)；有選擇視窗就讓玩家選面，否則隨機
                    var en = new DiceManager.enchant();
                    if (A(0) == "map") { en.scope = DiceManager.EnchantScope.Map; en.mapCommand = A(1); }
                    else
                    {
                        en.scope = DiceManager.EnchantScope.Battle;
                        if (!Enum.TryParse(A(1), out en.effectId)) { Debug.LogWarning($"[RunCommands] dice.enchant：效果「{A(1)}」不存在"); break; }
                        en.value = Value(A(2), ctx.rng);
                        en.duration = c.args.Count > 3 ? Value(A(3), ctx.rng) : 1;
                    }
                    int fi = -1;
                    if (ctx.ui != null)
                    {
                        yield return ctx.ui.PickDiceFace(Loc.Get("ui.pickEnchant", "選擇要附魔的骰面"), DescribeEnchant(en), S.dice, x => fi = x);
                        if (fi < 0) { ctx.cancelled = true; break; }
                    }
                    else fi = ctx.rng.Next(S.dice.Count);
                    S.dice[fi].enchants.Add(en);
                    ctx.notes.Add(Loc.Format("cmd.diceEnchant", "骰面 {p} 獲得附魔：{e}", ("p", S.dice[fi].point), ("e", DescribeEnchant(en))));
                    break;
                }
                case "move":
                {
                    int n = Value(A(0), ctx.rng);   // 只取一次（範圍值才不會前後不一致）
                    ctx.extraSteps += n;
                    ctx.notes.Add(Loc.Format("cmd.move", "步數 {n}", ("n", Signed(n))));
                    break;
                }
                case "battle":   // battle(normal|elite|boss|遭遇id)：事件結束後開戰
                    ctx.battle = A(0) == "" ? "normal" : A(0);
                    break;
                case "anchor":   // anchor() 錨定這格（之後停在這格再觸發本事件）／anchor(事件id) 改觸發指定事件
                    if (ctx.tile != null)
                    {
                        ctx.tile.anchored = true;
                        ctx.tile.eventId = A(0) == "" ? ctx.eventId : A(0);
                        ctx.notes.Add(Loc.Get("cmd.anchor", "這一格被錨定了"));
                    }
                    break;
                case "unanchor": // 解除錨定（經過起點時會重新排列）
                    if (ctx.tile != null) { ctx.tile.anchored = false; ctx.tile.eventId = null; }
                    break;
                case "relic":   // relic(random|common|rare|boss|shop|遺物id[, choose])：choose＝三選一，否則直接給
                {
                    string pool = A(0) == "" ? "random" : A(0);
                    var direct = Relics.Row(pool);
                    if (direct != null) { yield return Relics.Gain(direct, ctx); break; }
                    bool choose = A(1) == "choose" && ctx.ui != null;
                    var options = Relics.Options(pool, choose ? 3 : 1, ctx.rng);
                    if (options.Count == 0)
                    {
                        // 遺物都拿光了：改給金錢
                        S.gold += 50;
                        ctx.notes.Add(Loc.Format("cmd.money", "金錢 {n}", ("n", "+50")));
                        break;
                    }
                    RelicRow picked = options[0];
                    if (choose)
                    {
                        picked = null;
                        yield return ctx.ui.PickRelic(Loc.Get("ui.pickRelic", "選擇一個遺物"), options, x => picked = x);
                    }
                    if (picked != null) yield return Relics.Gain(picked, ctx);
                    break;
                }
                case "stat":   // 只用在 passive 遺物（由程式讀取），直接執行無作用
                    break;
            }
        }
    }

    /// <summary>骰面附魔的說明文字（UI 與提示共用）。</summary>
    public static string DescribeEnchant(DiceManager.enchant en)
    {
        if (en.scope == DiceManager.EnchantScope.Map)
            return Loc.Format("dice.enchantMap", "地圖擲到：{c}", ("c", DescribeScript(en.mapCommand)));
        string name = Loc.Get($"effect.{en.effectId}.name", en.effectId.ToString());
        return Loc.Format("dice.enchantBattle", "戰鬥擲到：{e} {v}（{d} 回合）", ("e", name), ("v", en.value), ("d", en.duration));
    }

    /// <summary>指令腳本 → 給玩家看的說明（不執行），例如 money(5) → 「金錢 +5」。不認得的指令原樣顯示。</summary>
    public static string DescribeScript(string script)
    {
        if (string.IsNullOrWhiteSpace(script)) return "";
        var parts = new List<string>();
        foreach (var c in Parse(script))
        {
            string A(int i) => i < c.args.Count ? c.args[i] : "";
            string Num(string a) => a.StartsWith("-") || a.StartsWith("+") ? a : "+" + a;   // 範圍（5~10）也適用
            switch (c.name)
            {
                case "money": parts.Add(Loc.Format("cmd.money", "金錢 {n}", ("n", Num(A(0))))); break;
                case "hp": parts.Add(Loc.Format("cmd.hp", "HP {n}", ("n", Num(A(0))))); break;
                case "maxhp": parts.Add(Loc.Format("cmd.maxhp", "最大 HP {n}", ("n", Num(A(0))))); break;
                case "heal": parts.Add(Loc.Format("cmd.heal", "回復 {n} HP", ("n", A(0)))); break;
                case "move": parts.Add(Loc.Format("cmd.move", "步數 {n}", ("n", Num(A(0))))); break;
                case "card.add": parts.Add(Loc.Format("cmd.cardAdd", "獲得 {c}", ("c", CardName(A(0), A(1) == "upgraded")))); break;
                case "relic":
                {
                    var row = Relics.Row(A(0));
                    parts.Add(Loc.Format("cmd.relic", "獲得遺物 {r}", ("r", row != null ? row.Name : Loc.Get("cmd.relicRandom", "隨機遺物"))));
                    break;
                }
                default: parts.Add(c.name + "(" + string.Join(", ", c.args) + ")"); break;
            }
        }
        return string.Join("、", parts);
    }

    static string CardName(string id, bool upgraded)
    {
        var d = CardFactory.CreateCard(id);
        if (d == null) return id;
        if (upgraded) d.Upgrade();
        return d.DisplayName;
    }

    // ---------- 卡牌獎勵 ----------
    static readonly Dictionary<string, CardClass> classCache = new Dictionary<string, CardClass>();
    static CardClass ClassOf(string id)
    {
        if (!classCache.TryGetValue(id, out var c)) classCache[id] = c = CardFactory.CreateCard(id)?.cardClass ?? CardClass.BARD;
        return c;
    }

    /// <summary>依獎勵池（RewardPools.csv）的稀有度權重抽 count 張不重複的卡。池名找不到時，可直接寫稀有度（normal/rare/epic）。</summary>
    public static List<CardData> RewardOptions(string poolId, int count, System.Random rng)
    {
        var weights = GameData.RewardPool(poolId);
        if (weights == null && Enum.TryParse(poolId, true, out CardRarity only))
            weights = new Dictionary<CardRarity, float> { { only, 1f } };
        if (weights == null) { Debug.LogWarning($"[RunCommands] 獎勵池「{poolId}」不存在"); return new List<CardData>(); }

        var byRarity = new Dictionary<CardRarity, List<string>>();
        var character = RunManager.Active ? RunManager.Instance.State.character : CardClass.BARD;
        foreach (var id in CardFactory.GetAllCardIds())
        {
            if (!CardDatabase.TryGet(id, out var row)) continue;
            if (row.rarity == CardRarity.BASIC || (row.tags & CardTag.NoReward) != 0) continue;
            if (ClassOf(id) != character) continue;   // 只出這個角色的卡
            if (!byRarity.TryGetValue(row.rarity, out var l)) byRarity[row.rarity] = l = new List<string>();
            l.Add(id);
        }
        var result = new List<CardData>();
        var used = new HashSet<string>();
        for (int i = 0; i < count; i++)
        {
            // 抽稀有度（該稀有度沒有剩餘卡時重抽，最多 20 次）
            for (int tries = 0; tries < 20; tries++)
            {
                float total = weights.Values.Sum(), roll = (float)rng.NextDouble() * total;
                CardRarity r = weights.Keys.First();
                foreach (var kv in weights) { roll -= kv.Value; if (roll <= 0) { r = kv.Key; break; } }
                if (!byRarity.TryGetValue(r, out var pool)) continue;
                var left = pool.Where(x => !used.Contains(x)).ToList();
                if (left.Count == 0) continue;
                var id = left[rng.Next(left.Count)];
                used.Add(id);
                result.Add(CardFactory.CreateCard(id));
                break;
            }
        }
        return result;
    }
}
