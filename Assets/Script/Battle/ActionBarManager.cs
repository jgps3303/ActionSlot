using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ActionBarManager : MonoBehaviour
{
    public List<CardAction> ActionSlot;
    public CardAction finaleCard;
    public PlayerData p;

    public int MaxSlot;
    public int CurrentSlot;
    public int ExtraSlot;
    public int turnExtraSlot;
    public int TotalSlot => MaxSlot + ExtraSlot + turnExtraSlot;
    /// <summary>出牌結算中（期間手牌不可再入槽）。</summary>
    public bool IsExecuting { get; private set; }
    /// <summary>正在指定目標的卡（非 null 時，其他卡與確認鈕都不可操作）。</summary>
    public CardAction TargetingCard { get; set; }
    public bool IsTargeting => TargetingCard != null;

    void Start()
    {
        p = FindAnyObjectByType<PlayerData>();
    }
    private readonly Dictionary<CardAction, EnemyManager> enemyTargetMap = new();
    private readonly Dictionary<CardAction, SummonData> summonTargetMap = new();

    public void SetEnemyTarget(CardAction card, EnemyManager enemy)
    {
        enemyTargetMap[card] = enemy;
        summonTargetMap.Remove(card);
    }

    public void SetSummonTarget(CardAction card, SummonData summon)
    {
        summonTargetMap[card] = summon;
        enemyTargetMap.Remove(card);
    }

    public EnemyManager GetEnemyTarget(CardAction card)
        => enemyTargetMap.TryGetValue(card, out var enemy) ? enemy : null;

    public SummonData GetSummonTarget(CardAction card)
        => summonTargetMap.TryGetValue(card, out var summon) ? summon : null;

    public void reset()
    {
        foreach (CardAction action in ActionSlot)
        {
            action.resetCanvasGroup();
            action.ResetInitialEffect();
        }

        ActionSlot.Clear();
        CurrentSlot = 0;
        turnExtraSlot = 0;
        finaleCard = null;

        enemyTargetMap.Clear();
        summonTargetMap.Clear();
    }

    public void action()
    {
        StartCoroutine(ExecuteActionsSequentially());
    }

    public IEnumerator ExecuteActionsSequentially()
    {
        IsExecuting = true;
        var pec = p != null ? p.GetComponent<EffectController>() : null;

        for (int i = 0; i < ActionSlot.Count; i++)
        {
            CardAction action = ActionSlot[i];
            int position = i;
            // 前奏＝行動槽第一格、終曲＝最後一格（依實際位置，不看點擊順序）
            action.cardData.ApplyPositionEffect(p, position == 0, position);
            action.cardData.isFinale = position == ActionSlot.Count - 1;
            if (pec != null && pec.Has(EffectController.EffectId.Forge))
            {
                // 鍛造：「在本場戰鬥中升級」→ 正式升級這張卡的資料。
                // 牌組每場戰鬥開始時由 DeckManager 重建，所以效果正好持續到本場戰鬥結束。
                // （之後若做「跨戰鬥的冒險牌組」，戰鬥開始時要複製卡牌資料，否則會變成永久升級）
                if (!action.cardData.upgraded && !action.cardData.tempUpgraded)
                {
                    action.cardData.Upgrade();
                    pec.AdjustFirstValue(EffectController.EffectId.Forge, -1);
                }
            }
            EnemyManager e = GetEnemyTarget(action);
            SummonData s = GetSummonTarget(action);
            yield return StartCoroutine(action.PlayCard(p, e, s));
            action.cardData.isPrelude = false;
            action.cardData.isFinale = false;
        }
        ActionSlot.Clear();
        CurrentSlot = 0;
        turnExtraSlot = 0;
        finaleCard = null;
        enemyTargetMap.Clear();
        summonTargetMap.Clear();
        IsExecuting = false;
    }

    /// <summary>
    /// 入槽。放在第一格的卡立即觸發「入槽型前奏」（InitialEffect，如 +1臨時行動槽，
    /// 必須入槽當下生效才能多放牌）；其餘前奏在出牌時依 isPrelude 結算。
    /// </summary>
    public void AddToActionSlot(CardAction action, EnemyManager target = null)
    {
        bool isFirst = ActionSlot.Count == 0;
        ActionSlot.Add(action);
        finaleCard = action;
        if (isFirst)
            action.cardData.InitialEffect(p, target);
    }

    public bool IsFinale(CardAction action)
    {
        return action != null && action == finaleCard;
    }

    public int GetCardCost(CardData card)
    {
        if (card == null) return 0;

        int reduce = 0;
        var ec = p != null ? p.GetComponent<EffectController>() : null;
        if (ec != null)
            reduce = Mathf.RoundToInt(ec.Total(EffectController.EffectId.CostDown));

        if (card.cardName == "TidalSlash")
        {
            bool hasGuardian = false;
            if (p != null && p.summons != null)
            {
                for (int i = 0; i < p.summons.Count; i++)
                {
                    var s = p.summons[i];
                    if (s == null) continue;
                    if (s.GetComponent<WaterGuardian>() != null)
                    {
                        hasGuardian = true;
                        break;
                    }
                }
            }
            if (!hasGuardian) reduce += 1;
        }
        int real = card.cost - reduce;
        if (real < 0) real = 0;
        return real;
    }
}
