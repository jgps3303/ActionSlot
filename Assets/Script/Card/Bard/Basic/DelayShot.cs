using UnityEngine;

public class DelayShot : CardData
{
    public DelayShot()
    {
        cardName = "DelayShot";
        cardClass = CardClass.BARD;
        cardTarget = CardTarget.SELF;
        cardType = CardType.ATTACK;
        cardRarity = CardRarity.NORMAL;
        cost = 2;
        baseDamage = 11;
    }

    public override void Use(PlayerData p, EnemyData e)
    {
        base.Use(p, e);
        e.AdjustTimeLine(-10f,false);
    }

    public override void Upgrade()
    {
        base.Upgrade();
        UpgradeBaseCost(cost - 1);
    }

    public override void TempUpgrade()
    {
        base.TempUpgrade();
        UpgradeBaseCost(cost - 1);
    }
}