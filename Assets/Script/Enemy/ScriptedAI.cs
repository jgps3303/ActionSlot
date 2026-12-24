using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>
/// 表格驅動的敵人 AI：招式在 EnemyMoves.csv（見 EnemyMoves）。
/// 每次行動完就決定下一招（＝意圖，頭上顯示）；回合之間若「HP 低於／落單／同伴變少」的條件成立，意圖會立刻改成該招。
/// 選招：有條件的招式優先（表格順序第一個成立的）→ 否則一般招式依權重隨機（不超過連用上限、本場次數上限）。
/// </summary>
public class ScriptedAI : BaseEnemyAI
{
    /// <summary>沒有 enemyId 時（場景裡直接擺的測試敵人）用哪隻的招式。</summary>
    protected virtual string DefaultEnemy => "";

    EnemyManager em;
    EnemyIntentView view;
    readonly Dictionary<string, int> uses = new Dictionary<string, int>();
    string lastMove;
    int consecutive;
    int actions;          // 已經行動的次數
    bool acting;
    bool plannedByTrigger;
    float nextReactiveCheck;
    static readonly System.Random rng = new System.Random();

    public EnemyMoves.Move Planned { get; private set; }
    public bool IsActing => acting;
    public EnemyManager Owner => em;
    public string EnemyId => em != null && !string.IsNullOrEmpty(em.enemyId) ? em.enemyId : DefaultEnemy;

    void Start()
    {
        em = GetComponent<EnemyManager>();
        if (EnemyMoves.Of(EnemyId).Count == 0) Debug.LogWarning($"[ScriptedAI] {name}：EnemyMoves.csv 沒有「{EnemyId}」的招式");
        Plan();
        view = EnemyIntentView.Attach(this);
    }

    public override IEnumerator Act(TimeLineManager timeLine, RectTransform myIcon)
    {
        if (Planned == null) Plan();
        var mv = Planned;
        acting = true;
        actions++;
        if (mv != null)
        {
            uses[mv.id] = Uses(mv) + 1;
            consecutive = mv.id == lastMove ? consecutive + 1 : 1;
            lastMove = mv.id;
            if (view != null) view.ShowActing(mv.DisplayName);
            yield return new WaitForSeconds(0.35f);
            yield return EnemyCommands.Run(mv.script, em);
        }
        yield return new WaitForSeconds(0.35f);
        acting = false;
        Plan();
    }

    int Uses(EnemyMoves.Move m) => uses.TryGetValue(m.id, out int n) ? n : 0;
    bool UnderLimit(EnemyMoves.Move m) => m.limit <= 0 || Uses(m) < m.limit;

    /// <summary>決定下一招（下一次是第 actions+1 次行動）。</summary>
    void Plan()
    {
        var moves = EnemyMoves.Of(EnemyId);
        plannedByTrigger = false;
        var trig = moves.FirstOrDefault(m => m.IsTrigger && UnderLimit(m) && CondHolds(m.cond));
        if (trig != null) { Planned = trig; plannedByTrigger = true; return; }

        var pool = moves.Where(m => !m.IsTrigger && m.weight > 0 && UnderLimit(m) &&
                                    !(m.id == lastMove && consecutive >= Mathf.Max(1, m.repeat))).ToList();
        if (pool.Count == 0) pool = moves.Where(m => !m.IsTrigger && m.weight > 0).ToList();
        if (pool.Count == 0) { Planned = moves.FirstOrDefault(); return; }
        int roll = rng.Next(pool.Sum(m => m.weight));
        foreach (var m in pool) { roll -= m.weight; if (roll < 0) { Planned = m; return; } }
        Planned = pool[pool.Count - 1];
    }

    void Update()
    {
        // 回合之間：反應型條件成立（HP 掉到門檻、同伴死光…）→ 意圖改成那一招
        if (acting || em == null || em.IsDead || Time.time < nextReactiveCheck) return;
        nextReactiveCheck = Time.time + 0.2f;
        if (plannedByTrigger)
        {
            // 反應型意圖的條件已不成立（被補血回到門檻以上、又多了同伴）→ 撤回重選；開場/接招型（start/after）不撤
            if (Planned != null && EnemyMoves.IsReactive(Planned) && !CondHolds(Planned.cond)) Plan();
            return;
        }
        var trig = EnemyMoves.Of(EnemyId).FirstOrDefault(m => EnemyMoves.IsReactive(m) && UnderLimit(m) && CondHolds(m.cond));
        if (trig != null) { Planned = trig; plannedByTrigger = true; }
    }

    int OtherEnemies() => Unit.All.Count(u => u is EnemyManager x && x != em && !x.IsDead);

    bool CondHolds(string cond)
    {
        foreach (var c in EnemyMoves.ParseCond(cond))
        {
            int N(int i) => i < c.args.Count && int.TryParse(c.args[i], out int v) ? v : 0;
            bool ok;
            switch (c.name)
            {
                case "start": ok = actions == 0; break;
                case "after": ok = c.args.Count > 0 && lastMove == c.args[0]; break;
                case "hp_below": ok = em != null && em.health.MaxHP > 0 && em.health.HP * 100 <= em.health.MaxHP * N(0); break;
                case "alone": ok = OtherEnemies() == 0; break;
                case "allies_below": ok = OtherEnemies() < N(0); break;
                case "every": ok = N(0) > 0 && (actions + 1) % N(0) == 0; break;
                default: Debug.LogWarning($"[ScriptedAI] 未知條件「{c.name}」"); ok = false; break;
            }
            if (!ok) return false;
        }
        return true;
    }
}
