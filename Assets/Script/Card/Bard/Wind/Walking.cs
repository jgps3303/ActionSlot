using UnityEngine;

public class Walking : CardData
{
    public Walking()
    {
        cardName = "Walking";
        cardDisplayName = "林中漫步";
        cardDiscription = "獲得3點格擋值，下回合額外抽取1張行動卡";
        cardClass = CardClass.BARD;
        cardTarget = CardTarget.SELF;
        cardType = CardType.SKILL;
        cardRarity = CardRarity.NORMAL;
        cost = 1;
        baseGuard = 3;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        base.Use(p, e);

        if (p != null && p.DM != null)
            p.DM.extraTurnDraw += 1;
    }

    public override void Upgrade()
    {
        base.Upgrade();
        UpgradeGuard(3);
    }

    public override void TempUpgrade()
    {
        base.TempUpgrade();
        UpgradeGuard(3);
    }
}
