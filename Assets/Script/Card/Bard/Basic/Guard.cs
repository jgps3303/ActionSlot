using UnityEngine;

public class Guard : CardData
{
    public Guard()
    {
        cardName = "Guard";
        cardDisplayName = "防禦";
        cardDiscription = "獲得4點格擋值";
        cardClass = CardClass.BARD;
        cardTarget = CardTarget.SELF;
        cardType = CardType.SKILL;
        cardRarity = CardRarity.BASIC;
        cost = 1;
        baseGuard = 4;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        base.Use(p, e);
    }

    public override void Upgrade()
    {
        base.Upgrade();
        UpgradeGuard(2);
    }

    public override void TempUpgrade()
    {
        base.TempUpgrade();
        UpgradeGuard(2);
    }
}