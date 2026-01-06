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

    void Start()
    {
        p = FindAnyObjectByType<PlayerData>();
    }

    // =========================
    // ✅ 目標 Map：敵人 + 召喚物
    // =========================
    private readonly Dictionary<CardAction, EnemyManager> enemyTargetMap = new();
    private readonly Dictionary<CardAction, SummonData> summonTargetMap = new();

    public void SetEnemyTarget(CardAction card, EnemyManager enemy)
    {
        enemyTargetMap[card] = enemy;
        summonTargetMap.Remove(card); // 避免同卡雙目標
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
        var pec = p != null ? p.GetComponent<EffectController>() : null;

        for (int i = 0; i < ActionSlot.Count; i++)
        {
            CardAction action = ActionSlot[i];
            int position = i;

            // ✅ 位置效果（你原本的邏輯保留）
            action.cardData.ApplyPositionEffect(p, position == 0, position);

            // ✅ Forge（你原本的邏輯保留）
            if (pec != null && pec.Has(EffectController.EffectId.Forge))
            {
                if (!action.cardData.upgraded && !action.cardData.tempUpgraded)
                {
                    action.cardData.TempUpgrade();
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
    }

    public void AddToActionSlot(CardAction action)
    {
        ActionSlot.Add(action);
        finaleCard = action;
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
