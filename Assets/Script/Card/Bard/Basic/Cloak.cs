using UnityEngine;

public class Cloak : CardData
{
    public Cloak()
    {
        cardName = "Cloak";
        cardDisplayName = "披風";
        cardDiscription = "獲得8點格擋值";
        cardClass = CardClass.BARD;
        cardTarget = CardTarget.SELF;
        cardType = CardType.SKILL;
        cardRarity = CardRarity.NORMAL;
        cost = 1;
        baseGuard = 8;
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
