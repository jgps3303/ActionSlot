using UnityEngine;

public class LightLeg : CardData
{
    public LightLeg()
    {
        cardName = "LightLeg";
        cardDisplayName = "輕盈步伐";
        cardDiscription = "[固有]速度增加50";
        cardClass = CardClass.BARD;
        cardTarget = CardTarget.SELF;
        cardType = CardType.POWER;
        cardRarity = CardRarity.RARE;
        cost = 1;
        tags |= CardTag.Innate;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        base.Use(p, e);
        AddEffect(p, EffectController.EffectId.Speed, 50, -1, BuffStackType.StackValue);
    }

    public override void Upgrade()
    {
        base.Upgrade();
        tags |= CardTag.Innate;
    }

    public override void TempUpgrade()
    {
        base.TempUpgrade();
        tags |= CardTag.Innate;
    }
}
