using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using DG.Tweening;
using UnityEngine;
using Id = EffectController.EffectId;

/// <summary>
/// 敵人招式的指令（寫法同 BattleCommands：名稱(參數); …）。對象參數 who：self（預設）／allies（其他敵人）／all（所有敵人）。
///   attack(n[, 段數])        對玩家造成 n 點傷害（吃力量、虛弱；受擊方的易傷、弱點照算）
///   guard(n[, who])          獲得格擋值
///   buff(效果, n[, 回合][, who])   給敵方自己 buff（持續型效果 n＝回合數）
///   debuff(效果, n[, 回合])  給玩家 debuff（持續型效果 n＝回合數；灼傷就是 debuff(Burn, n)）
///   heal(n[, who])           回復 HP
///   advance(n[, who])        提前 n%（自己＝下次行動提前）
///   delay(n)                 推遲玩家 n%（照推遲規則：最多推到 0%）
///   slot_down(n)             玩家下回合行動槽 -n
///   summon(敵人id[, 數量])   召喚敵人（場上最多 EncounterSpawner.MaxEnemies 隻）
/// </summary>
public static class EnemyCommands
{
    public static readonly string[] Known = { "attack", "guard", "buff", "debuff", "heal", "advance", "delay", "slot_down", "summon" };
    static readonly string[] Who = { "self", "allies", "all" };

    static PlayerData player;
    static PlayerData Player() => player != null ? player : (player = UnityEngine.Object.FindAnyObjectByType<PlayerData>());

    static IEnumerable<EnemyManager> Targets(EnemyManager self, string who)
    {
        if (who == "" || who == "self") { if (self != null && !self.IsDead) yield return self; yield break; }
        foreach (var u in Unit.All.ToList())
            if (u is EnemyManager em && !em.IsDead && (who == "all" || em != self)) yield return em;
    }

    static string LastWho(List<string> args) => args.Count > 0 && Who.Contains(args[args.Count - 1]) ? args[args.Count - 1] : "";

    /// <summary>buff/debuff 的參數：效果、數值、回合（可省略）、對象（可省略）。</summary>
    static bool EffectArgs(List<string> args, System.Random rng, out Id id, out int value, out int turns)
    {
        value = 0; turns = -1;
        if (args.Count == 0 || !Enum.TryParse(args[0], out id)) { id = default; return false; }
        var nums = args.Skip(1).Where(a => !Who.Contains(a)).ToList();
        value = nums.Count > 0 ? RunCommands.Value(nums[0], rng) : 1;
        turns = nums.Count > 1 ? RunCommands.Value(nums[1], rng) : -1;
        if (EffectDefs.Get(id).kind == EffectKind.Duration && turns < 0) turns = value;   // 持續型：數值＝回合數
        return true;
    }

    // ---------- 執行 ----------
    public static IEnumerator Run(string script, EnemyManager self)
    {
        var rng = new System.Random();
        foreach (var c in RunCommands.Parse(script))
        {
            var p = Player();
            if (self == null || self.IsDead || p == null || p.IsDead) yield break;
            var args = c.args;
            string A(int i) => i < args.Count ? args[i] : "";
            int V(int i) => RunCommands.Value(A(i), rng);
            var tl = TimeLineManager.Instance;
            switch (c.name)
            {
                case "attack":
                {
                    int hits = Mathf.Max(1, args.Count > 1 ? V(1) : 1);
                    for (int h = 0; h < hits; h++)
                    {
                        if (self == null || self.IsDead || p.IsDead) yield break;
                        Lunge(self);
                        self.DealDamageToPlayer(V(0));
                        if (h < hits - 1) yield return new WaitForSeconds(0.22f);
                    }
                    break;
                }
                case "guard":
                    foreach (var u in Targets(self, LastWho(args)).ToList()) u.GainGuard(V(0));
                    break;
                case "heal":
                    foreach (var u in Targets(self, LastWho(args)).ToList()) u.Heal(V(0));
                    break;
                case "buff":
                    if (EffectArgs(args, rng, out var bid, out int bv, out int bt))
                        foreach (var u in Targets(self, LastWho(args)).ToList()) u.effects.Apply(bid, bv, bt);
                    break;
                case "debuff":
                    if (EffectArgs(args, rng, out var did, out int dv, out int dt)) p.effects.Apply(did, dv, dt);
                    break;
                case "advance":
                    if (tl != null)
                        foreach (var u in Targets(self, LastWho(args)).ToList())
                            tl.AdvanceOwner(u.gameObject, V(0), isNextTurn: u.gameObject == tl.CurrentActor);
                    break;
                case "delay":
                    if (tl != null) tl.AdvanceOwner(p.gameObject, -V(0));
                    break;
                case "slot_down":
                    p.effects.Apply(Id.NextTurnSlot, -V(0));
                    break;
                case "summon":
                {
                    int n = Mathf.Max(1, args.Count > 1 ? V(1) : 1);
                    for (int i = 0; i < n; i++)
                    {
                        if (i > 0) yield return new WaitForSeconds(0.15f);   // 一隻一隻冒出來
                        if (EncounterSpawner.SpawnSummon(A(0)) == null) break;   // 場上滿了
                    }
                    break;
                }
                default:
                    Debug.LogWarning($"[EnemyCommands] 不支援的指令「{c.name}」（{script}）");
                    break;
            }
            yield return new WaitForSeconds(0.15f);
        }
    }

    /// <summary>攻擊時往玩家方向（左）撞一下。</summary>
    static void Lunge(EnemyManager self)
    {
        if (self.transform is RectTransform rt)
        {
            rt.DOKill(true);
            rt.DOPunchAnchorPos(new Vector2(-40f, 0f), 0.25f, 6, 0.5f);
        }
    }

    // ---------- 意圖（顯示用） ----------
    public enum Category { Attack, Guard, Buff, Debuff, Heal, Move, Summon }

    public static readonly Dictionary<Category, Color> CategoryColor = new Dictionary<Category, Color>
    {
        { Category.Attack, PaperUI.Red }, { Category.Guard, PaperUI.Blue }, { Category.Buff, PaperUI.Gold },
        { Category.Debuff, new Color32(142, 108, 192, 255) }, { Category.Heal, PaperUI.Green },
        { Category.Move, new Color32(38, 166, 154, 255) }, { Category.Summon, new Color32(120, 96, 72, 255) },
    };

    static Category CategoryOf(string cmd)
    {
        switch (cmd)
        {
            case "attack": return Category.Attack;
            case "guard": return Category.Guard;
            case "buff": return Category.Buff;
            case "debuff": case "slot_down": case "delay": return Category.Debuff;   // 推遲玩家＝妨礙
            case "heal": return Category.Heal;
            case "summon": return Category.Summon;
            default: return Category.Move;
        }
    }

    public static string CategoryName(Category c) => Loc.Get("intent.cat." + c, c.ToString());

    /// <summary>實際會受到的傷害（攻擊方力量/虛弱 → 玩家易傷/弱點，和 Health.TakeDamage 相同順序）。</summary>
    public static int PredictDamage(EnemyManager self, int n)
    {
        int d = Combat.Outgoing(self, n);
        var p = Player();
        var ec = p != null ? p.effects : null;
        if (ec != null && ec.Has(Id.Fragile)) d = Mathf.RoundToInt(d * 1.25f);
        if (ec != null && ec.Has(Id.WeakPoint)) d += Mathf.RoundToInt(ec.Total(Id.WeakPoint)) * 2;
        return d;
    }

    /// <summary>意圖：頭上標籤（例「攻 6×2・守」）、底色、提示框內容（招式名＋逐條說明）。</summary>
    public static (string label, Color color, string tip) Describe(EnemyMoves.Move m, EnemyManager self)
    {
        if (m == null) return ("?", PaperUI.Ink, "");
        var cmds = RunCommands.Parse(m.script);
        if (cmds.Count == 0) return ("?", PaperUI.Ink, m.DisplayName);
        var rng = new System.Random();
        var lines = new List<string>();
        var cats = new List<Category>();
        string main = "";
        foreach (var c in cmds)
        {
            var args = c.args;
            string A(int i) => i < args.Count ? args[i] : "";
            string N(int i) => A(i).Contains("~") ? A(i) : RunCommands.Value(A(i), rng).ToString();
            var cat = CategoryOf(c.name);
            string who = LastWho(args);
            string W(string key) => who == "allies" ? key + ".allies" : who == "all" ? key + ".all" : key;
            string line;
            switch (c.name)
            {
                case "attack":
                {
                    int hits = Mathf.Max(1, args.Count > 1 ? RunCommands.Value(A(1), rng) : 1);
                    string dmg = A(0).Contains("~") ? A(0) : PredictDamage(self, RunCommands.Value(A(0), rng)).ToString();
                    line = hits > 1 ? Loc.Format("intent.attackMulti", "造成 {n} 點傷害 {hits} 次", ("n", dmg), ("hits", hits))
                                    : Loc.Format("intent.attack", "造成 {n} 點傷害", ("n", dmg));
                    if (main == "") main = dmg + (hits > 1 ? "×" + hits : "");
                    break;
                }
                case "guard":
                    line = Loc.Format(W("intent.guard"), "獲得 {n} 點格擋值", ("n", N(0)));
                    if (main == "" && cats.Count == 0) main = N(0);
                    break;
                case "heal":
                    line = Loc.Format(W("intent.heal"), "回復 {n} 點 HP", ("n", N(0)));
                    break;
                case "buff":
                case "debuff":
                {
                    Enum.TryParse(A(0), out Id id);
                    var nums = args.Skip(1).Where(a => !Who.Contains(a)).ToList();
                    string v = nums.Count > 0 ? nums[0] : "1", t = nums.Count > 1 ? nums[1] : "";
                    string e = Loc.Get($"effect.{id}.name", A(0));
                    bool dur = EffectDefs.Get(id).kind == EffectKind.Duration;
                    string key = c.name == "buff" ? W("intent.buff") : "intent.debuff";
                    if (id == Id.Speed) { line = Loc.Format(key + ".speed", "速度 +{n}", ("n", v)); break; }   // 速度寫「速度+N」不寫層
                    line = dur ?Loc.Format(key + ".turns", "{t} 回合{e}", ("t", t != "" ? t : v), ("e", e))
                               : Loc.Format(key, "{n} 層{e}", ("n", v), ("e", e))
                                 + (t != "" ? Loc.Format("intent.forTurns", "（{t} 回合）", ("t", t)) : "");
                    break;
                }
                case "advance":
                    line = Loc.Format(W("intent.advance"), "自身提前 {n}%", ("n", N(0)));
                    break;
                case "delay":
                    line = Loc.Format("intent.delay", "推遲你的行動 {n}%", ("n", N(0)));
                    break;
                case "slot_down":
                    line = Loc.Format("intent.slotDown", "你下回合的行動槽 -{n}", ("n", N(0)));
                    break;
                case "summon":
                {
                    int n = Mathf.Max(1, args.Count > 1 ? RunCommands.Value(A(1), rng) : 1);
                    line = Loc.Format("intent.summon", "召喚{e}", ("e", Loc.Get($"enemy.{A(0)}.name", A(0)))) + (n > 1 ? "×" + n : "");
                    break;
                }
                default: line = c.name; break;
            }
            lines.Add(line);
            if (!cats.Contains(cat)) cats.Add(cat);
        }
        string label = CategoryName(cats[0]) + (main != "" ? " " + main : "");
        if (cats.Count > 1) label += "・" + string.Join("・", cats.Skip(1).Select(CategoryName));
        string tip = m.DisplayName + "\n" + string.Join("\n", lines.Select(l => "・" + l));
        return (label, CategoryColor[cats[0]], tip);
    }
}
