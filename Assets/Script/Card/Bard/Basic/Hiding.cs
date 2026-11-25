using UnityEngine;

public class Hiding : CardData
{
    private float advance = 5f;

    public Hiding()
    {
        cardName = "Hiding";
        cardDisplayName = "藏匿";
        cardDiscription = "獲得3點格擋值，下次行動提前5%";
        cardClass = CardClass.BARD;
        cardTarget = CardTarget.SELF;
        cardType = CardType.SKILL;
        cardRarity = CardRarity.NORMAL;
        cost = 0;

        baseGuard = 3;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        base.Use(p, e);
        p.AdjustTimeLine(advance, true);
    }

    public override void Upgrade()
    {
        base.Upgrade();
        advance = 15f;
        cardDiscription = "獲得3點格擋值，下次行動提前10%";
    }

    public override void TempUpgrade()
    {
        base.TempUpgrade();
        advance = 15f;
        cardDiscription = "獲得3點格擋值，下次行動提前10%";
    }
}