using UnityEngine;

public class Mist : CardData
{
    public Mist()
    {
        cardName = "Mist";
        cardDisplayName = "煙盾";
        cardDiscription = "獲得6點格擋值，本回合每打出1張行動卡額外獲得2點格擋值";
        cardClass = CardClass.BARD;
        cardTarget = CardTarget.SELF;
        cardType = CardType.SKILL;
        cardRarity = CardRarity.NORMAL;

        cost = 0;
        baseGuard = 6;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        base.Use(p, e);
    }

    public override void ApplyPositionEffect(PlayerData p, bool isFirstPosition, int position)
    {
        int Muli = upgraded || tempUpgraded ? 3 : 2;
        int extraGuard = position * Muli;
        if (extraGuard > 0)
            p.GainGuard(extraGuard);
    }   

    public override void Upgrade()
    {
        base.Upgrade();
    }

    public override void TempUpgrade()
    {
        base.TempUpgrade();
    }
}
