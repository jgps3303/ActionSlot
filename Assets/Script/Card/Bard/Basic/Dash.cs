using UnityEngine;

public class Dash : CardData
{
    public Dash()
    {
        cardName = "Dash";
        cardDisplayName = "衝刺";
        cardDiscription = "下次行動提前50%";
        cardClass = CardClass.BARD;
        cardTarget = CardTarget.SELF;
        cardType = CardType.SKILL;
        cardRarity = CardRarity.RARE;
        cost = 2;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        base.Use(p, e);

        if (p == null) return;
        p.AdjustTimeLine(50f, true);
    }

    public override void Upgrade()
    {
        base.Upgrade();
        UpgradeBaseCost(1);
    }

    public override void TempUpgrade()
    {
        base.TempUpgrade();
        UpgradeBaseCost(1);
    }
}
