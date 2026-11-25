using UnityEngine;

public class WindGuard : CardData
{
    private float nextActionAdvance = 5f;

    public WindGuard()
    {
        cardName = "WindGuard";
        cardDisplayName = "微風防禦";
        cardDiscription = "獲得3點格擋值，下次行動提前5%";
        cardClass = CardClass.BARD;
        cardTarget = CardTarget.SELF;
        cardType = CardType.SKILL;
        cardRarity = CardRarity.BASIC;
        cost = 1;
        baseGuard = 3;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        base.Use(p, e);

        if (p != null)
            p.AdjustTimeLine(nextActionAdvance, true);
    }

    public override void Upgrade()
    {
        base.Upgrade();
        UpgradeGuard(1);
    }

    public override void TempUpgrade()
    {
        base.TempUpgrade();
        UpgradeGuard(1);
    }
}
