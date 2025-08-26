using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ActionBarManager : MonoBehaviour
{
    public List<CardAction> ActionSlot;
    public PlayerData p;

    public int MaxSlot;
    public int CurrentSlot;
    public int ExtraSlot;
    public int TotalSlot => MaxSlot + ExtraSlot;

    void Start()
    {
        p = FindAnyObjectByType<PlayerData>();
    }

    public void reset()
    {
        foreach (CardAction action in ActionSlot)
        {
            action.resetCanvasGroup();
            action.ResetInitialEffect();
        }

        ActionSlot.Clear();
        CurrentSlot = 0;
        cardTargetMap.Clear();
    }

    // 🔹 改成逐張 Coroutine 播放
    public void action()
    {
        StartCoroutine(ExecuteActionsSequentially());
    }

    public IEnumerator ExecuteActionsSequentially()
    {
        for (int i = 0; i < ActionSlot.Count; i++)
        {
            CardAction action = ActionSlot[i];
            int position = i;

            // 位置效果
            if (position == 0 || position == ActionSlot.Count - 1)
            {
                action.cardData.ApplyPositionEffect(p, position == 0, position);
            }

            // 找目標
            EnemyData e = GetTarget(action);

            yield return StartCoroutine(action.PlayCard(p, e));
        }
        ActionSlot.Clear();
        CurrentSlot = 0;
    }

    private Dictionary<CardAction, EnemyData> cardTargetMap = new Dictionary<CardAction, EnemyData>();
    public void SetEnemyTarget(CardAction card, EnemyData enemy)
    {
        cardTargetMap[card] = enemy;
    }

    public EnemyData GetTarget(CardAction card)
    {
        return cardTargetMap.ContainsKey(card) ? cardTargetMap[card] : null;
    }
}
