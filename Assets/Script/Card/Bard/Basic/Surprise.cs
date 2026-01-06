using System.Collections.Generic;
using UnityEngine;

public class Surprise : CardData
{
    public Surprise()
    {
        cardName = "Surprise";
        cardDisplayName = "出其不易";
        cardDiscription = "打出抽牌堆中的隨機1張行動卡";
        cardClass = CardClass.BARD;
        cardTarget = CardTarget.ENEMY;
        cardType = CardType.SKILL;
        cardRarity = CardRarity.RARE;
        cost = 1;
    }
    public override void Use(PlayerData p, EnemyManager e)
    {
        base.Use(p, e);
        List<GameObject> attackCards = new List<GameObject>();
        foreach (var cardObj in p.DM.currentDeck.drawPile)
        {
            CardDisplay cd = cardObj.GetComponent<CardDisplay>();
            if (cd.CtypeDisplay == CardDisplay.cardtypeDisplay.ATTACK)
            {
                attackCards.Add(cardObj);
            }
        }
        if (attackCards.Count == 0) return;
        int num = Random.Range(0, attackCards.Count);
        GameObject chosenCardObj = attackCards[num];
        CardDisplay chosenCd = chosenCardObj.GetComponent<CardDisplay>();
        CardData temp = CardFactory.CreateCard(chosenCd.cardName);
        temp.Use(p, e);
        p.DM.currentDeck.drawPile.Remove(chosenCardObj);
        p.DM.currentDeck.throwPile.Add(chosenCardObj);
    }
        public override void Upgrade()
    {
        base.Upgrade();
        UpgradeBaseCost(0);
    }

    public override void TempUpgrade()
    {
        base.TempUpgrade();
        UpgradeBaseCost(0);
    }
}
