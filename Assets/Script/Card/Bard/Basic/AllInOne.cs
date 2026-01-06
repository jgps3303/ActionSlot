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
        base.Use(p, e);


        List<GameObject> toRemove = new List<GameObject>();
        foreach (GameObject cardPrefab in p.DM.currentDeck.drawPile)
        {
            CardDisplay cd = cardPrefab.GetComponent<CardDisplay>();
            if (cd.CtypeDisplay == CardDisplay.cardtypeDisplay.ATTACK)
            {
                CardData temp = CardFactory.CreateCard(cd.cardName);
                temp.Use(p, e);

                toRemove.Add(cardPrefab);
            }
        }
        foreach (var card in toRemove)
        {
            p.DM.currentDeck.drawPile.Remove(card);
            p.DM.InbattleMainDrawPile.Remove(card);
            p.DM.consumable.Add(card);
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
