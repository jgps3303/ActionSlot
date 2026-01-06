using UnityEngine;

public class Typhoon : CardData
{
    public Typhoon()
    {
        cardName = "Typhoon";
        cardDisplayName = "颱風";
        cardDiscription = "速度增加0.5";
        cardClass = CardClass.BARD;
        cardTarget = CardTarget.SELF;
        cardType = CardType.POWER;
        cardRarity = CardRarity.RARE;
        cost = 1;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        base.Use(p, e);
        AddEffect(p, EffectController.EffectId.Speed, 0.5f, -1, BuffStackType.StackValue);
    }

    public override void Upgrade()
    {
        base.Upgrade();
        UpgradeBaseCost(0); // upgrade -1 => cost 0
    }

    public override void TempUpgrade()
    {
        base.TempUpgrade();
        UpgradeBaseCost(0);
    }
}
