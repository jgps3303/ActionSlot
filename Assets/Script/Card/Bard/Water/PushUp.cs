using UnityEngine;

public class PushUp : CardData
{
    public PushUp()
    {
        cardName = "PushUp";
        cardClass = CardClass.BARD;
        cardTarget = CardTarget.SELF;
        cardType = CardType.SKILL;
        cardRarity = CardRarity.RARE;
        cost = 2;
    }
    public override void Use(PlayerData p, EnemyData e)
    {
        base.Use(p, e);
        foreach (SummonData summonData in p.summons)
        {
            summonData.AdjustTimeLine(25f , false);
        }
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
