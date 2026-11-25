using System.Collections.Generic;
using UnityEngine;

public class Surprise : CardData
{
    public Surprise()
    {
        cardName = "Surprise";
        cardDisplayName = "出其不意";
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
        // 打出抽牌堆中隨機 1 張攻擊行動卡，之後進棄牌堆
        var attacks = p.DM.currentDeck.drawPile.FindAll(d => d != null && d.cardType == CardType.ATTACK);
        if (attacks.Count == 0) return;
        CardData chosen = attacks[Random.Range(0, attacks.Count)];
        chosen.Use(p, e);
        p.DM.currentDeck.drawPile.Remove(chosen);
        p.DM.Discard(chosen);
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
