using UnityEngine;

public class DragonScale : CardData
{
    public DragonScale()
    {
        cardName = "DragonScale";
        cardDisplayName = "龍鱗";
        cardDiscription = "獲得12點格擋值";
        cardClass = CardClass.BARD;
        cardTarget = CardTarget.SELF;
        cardType = CardType.SKILL;
        cardRarity = CardRarity.NORMAL;
        cost = 1;
        baseGuard = 12;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        base.Use(p, e);
    }

    public override void Upgrade()
    {
        base.Upgrade();
        UpgradeGuard(4);
    }

    public override void TempUpgrade()
    {
        base.TempUpgrade();
        UpgradeGuard(4);
    }
}
