using System;
using System.Linq;
using UnityEngine;

/// <summary>
/// 戰鬥中的遺物觸發（只在冒險中生效）：battle_start、turn_start、card_played、hp_below_half。
/// TimeLineManager.Start 呼叫 Begin()；其餘時機由 TimeLineManager / ActionBarManager 呼叫對應方法。
/// </summary>
public class BattleRelics : MonoBehaviour
{
    public static BattleRelics Instance { get; private set; }
    PlayerData player;
    bool belowHalf;   // 已經低於一半（回到一半以上才會再觸發）

    public static void Begin()
    {
        if (!RunManager.Active || Instance != null) return;
        Instance = new GameObject("BattleRelics").AddComponent<BattleRelics>();
        Instance.player = FindAnyObjectByType<PlayerData>();
        Relics.ResetBattle();
        RelicBar.Ensure(RelicBar.Place.Battle);
    }

    // battle_start 延到第一個 Update：PlayerData.Start 會 Health.Init（格擋歸零），兩者 Start 順序不固定
    bool started;

    void OnDestroy() { if (Instance == this) Instance = null; }

    /// <summary>觸發某時機的所有遺物。</summary>
    public static void Fire(string trigger)
    {
        if (Instance == null) return;
        foreach (var (st, row, effect) in Relics.With(trigger))
            if (Relics.TryConsume(st, row))
                BattleCommands.Run(effect, Instance.player);
    }

    void Update()
    {
        if (!started) { started = true; Fire("battle_start"); }
        if (player == null || player.health == null) return;
        bool below = player.health.HP > 0 && player.health.HP * 2 <= player.health.MaxHP;
        if (below && !belowHalf) Fire("hp_below_half");
        belowHalf = below;
    }
}

/// <summary>
/// 戰鬥中的效果指令（遺物用；寫法同 RunCommands：名稱(參數); …）。
/// guard(n) 格擋值、draw(n) 抽牌（出牌結算中＝下回合多抽）、heal(n|n%) 回復、slot(n) 臨時行動槽（玩家回合出牌前＝本回合，否則＝下回合）、
/// effect(效果, 值[, 回合[, self|enemies]]) 上 buff/debuff、damage_all(n) 對所有敵人造成傷害、lose_hp(n) 自身失去 HP（無視格擋）、
/// advance(n[, self|enemies|all]) 提前 n%（負數＝推遲，照推遲規則：別人推的最多到 0%）、
/// start(n[, self|enemies|all]) 開場起點設為 n%（只在 battle_start 用；可為負數＝從推遲區起跑，不受推遲規則限制）。
/// </summary>
public static class BattleCommands
{
    public static readonly string[] Known = { "guard", "draw", "heal", "slot", "effect", "damage_all", "lose_hp", "advance", "start",
        "element_add", "element_discard", "element_base", "element_trait", "alchemy_base", "transmute" };

    static System.Collections.Generic.IEnumerable<Unit> Targets(PlayerData p, string who)
    {
        if (who == "" || who == "self") { yield return p; yield break; }
        foreach (var u in Unit.All.ToList())
            if (!u.IsDead && (u.CompareTag("Enemy") || (who == "all" && (u == p || u.CompareTag("Summon"))))) yield return u;
    }

    public static void Run(string script, PlayerData p)
    {
        if (p == null) return;
        var rng = new System.Random();
        foreach (var c in RunCommands.Parse(script))
        {
            string A(int i) => i < c.args.Count ? c.args[i] : "";
            int V(int i) => RunCommands.Value(A(i), rng);
            switch (c.name)
            {
                case "guard": p.health.GainGuard(V(0)); break;
                case "draw":
                {
                    // 出牌結算中抽到的牌回合結束就會被丟掉 → 改成下回合多抽（和卡牌的「抽N張」一致）
                    var abm = UnityEngine.Object.FindAnyObjectByType<ActionBarManager>();
                    if (abm != null && abm.IsExecuting) p.TurnAddCard(V(0));
                    else { var dm = FindAnyDeck(); if (dm != null) dm.AddCard(V(0)); }
                    break;
                }
                case "heal":
                {
                    string a = A(0);
                    int n = a.EndsWith("%") ? Mathf.CeilToInt(p.health.MaxHP * RunCommands.Value(a.TrimEnd('%'), rng) / 100f) : V(0);
                    p.health.Heal(n);
                    break;
                }
                case "slot":
                {
                    var tl = TimeLineManager.Instance;
                    var abm = UnityEngine.Object.FindAnyObjectByType<ActionBarManager>();
                    // 出牌結算中給的行動槽本回合已用不到（結算完會歸零）→ 算下回合
                    if (tl != null && tl.CurrentActor == p.gameObject && abm != null && !abm.IsExecuting) abm.turnBonusSlot += V(0);
                    else p.effects.Apply(EffectController.EffectId.NextTurnSlot, V(0));
                    break;
                }
                case "effect":
                {
                    if (!Enum.TryParse(A(0), out EffectController.EffectId id)) { Debug.LogWarning($"[BattleCommands] 效果「{A(0)}」不存在"); break; }
                    float value = V(1);
                    // 對象可放最後（可省略回合）：effect(效果, 值, enemies) 或 effect(效果, 值, 回合, enemies)
                    string last = c.args.Count > 2 ? c.args[c.args.Count - 1] : "";
                    bool hasWho = last == "enemies" || last == "self";
                    int numArgs = hasWho ? c.args.Count - 1 : c.args.Count;
                    int duration = numArgs > 2 ? V(2) : -1;
                    if (last == "enemies")
                        foreach (var u in Unit.All.Where(u => u.CompareTag("Enemy") && !u.IsDead).ToList()) u.effects.Apply(id, value, duration);
                    else p.effects.Apply(id, value, duration);
                    break;
                }
                case "damage_all":
                    foreach (var u in Unit.All.Where(u => u.CompareTag("Enemy") && !u.IsDead).ToList()) u.health.TakeDamage(V(0), p.gameObject);
                    break;
                case "lose_hp":
                    p.health.TakeDotDamage(V(0));
                    break;
                case "advance":
                    foreach (var u in Targets(p, A(1))) TimeLineManager.Instance?.AdvanceOwner(u.gameObject, V(0));
                    break;
                case "start":
                    foreach (var u in Targets(p, A(1))) TimeLineManager.Instance?.SetStartProgress(u.gameObject, V(0));
                    break;
                case "element_add":
                case "element_discard":
                case "element_base":
                case "element_trait":
                case "alchemy_base":
                case "transmute":
                    Alchemy.Command(c.name, c.args, p, rng);   // 鍊金術士（見 Alchemy.Command）
                    break;
                default:
                    Debug.LogWarning($"[BattleCommands] 戰鬥中不支援指令「{c.name}」");
                    break;
            }
        }
    }

    static DeckManager deck;
    static DeckManager FindAnyDeck() => deck != null ? deck : (deck = UnityEngine.Object.FindAnyObjectByType<DeckManager>());
}
