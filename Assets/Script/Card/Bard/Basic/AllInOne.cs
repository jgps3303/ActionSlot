using UnityEngine;
using System.Collections.Generic;

public class AllInOne : CardData
{
    public AllInOne()
    {
        cardName = "AllInOne";
        cardDisplayName = "萬箭齊發";
        cardDiscription = "打出抽牌堆中所有攻擊行動卡並將其[消耗]";
        UpgradeDiscription = "[前奏：獲得1臨時力量]";
        cardClass = CardClass.BARD;
        cardTarget = CardTarget.ENEMY;  // 要先選敵人
        cardType = CardType.SKILL;
        cost = 3;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        // 前奏（升級後）：獲得1臨時力量
        if (isPrelude && (upgraded || tempUpgraded))
            AddEffect(p, EffectController.EffectId.Strength, 1, 1);
        base.Use(p, e);


        // 打出抽牌堆中所有攻擊行動卡，並將其消耗（移出本場牌組）
        var attacks = p.DM.currentDeck.drawPile.FindAll(d => d != null && d.cardType == CardType.ATTACK);
        foreach (var card in attacks)
        {
            card.Use(p, e);
            p.DM.currentDeck.drawPile.Remove(card);
            p.DM.exhaustPile.Add(card);
        }
    }

    public override void Upgrade()
    {
        base.Upgrade();
        UpgradeBaseCost(2);
    }

    public override void TempUpgrade()
    {
        base.TempUpgrade();
        UpgradeBaseCost(2);
    }
}
