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

    void Update()
    {
        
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

    public void action()
    {
        for (int i = 0; i < ActionSlot.Count; i++)
        {
            CardAction action = ActionSlot[i];
            int position = i; // 當前位置索引

            // 檢查位置觸發效果
            if (position == 0 || position == ActionSlot.Count - 1)
            {
                action.cardData.ApplyPositionEffect(p, position == 0, position);
            }

            // 執行卡牌效果
            if (action.cardData.cardTarget == CardTarget.ALL_ENEMY)
            {
                var allEnemies = CardAction.EnemySelector.GetAllEnemies();
                foreach (var enemy in allEnemies)
                {
                    action.cardData.Use(p, enemy.enemyData);
                }
            }
            else
            {
                EnemyData e = GetTarget(action);
                action.action(p, e);
            }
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