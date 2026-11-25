using UnityEngine;

public class DisguiseAndWaiting : CardData
{
    public DisguiseAndWaiting()
    {
        cardName = "DisguiseAndWaiting";
        cardDisplayName = "偽裝等待";
        cardDiscription = "獲得6點格擋值，抽取1張行動卡";
        cardClass = CardClass.BARD;
        cardTarget = CardTarget.SELF;
        cardType = CardType.SKILL;
        cardRarity = CardRarity.NORMAL;

        cost = 1;
        baseGuard = 6;
        baseDraw = 1;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        base.Use(p,e);
    }

    public override void Upgrade()
    {
        base.Upgrade();
        UpgradeDraw(1);
    }

    public override void TempUpgrade()
    {
        base.TempUpgrade();
        UpgradeDraw(1);
    }
}
