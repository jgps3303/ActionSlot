using UnityEngine;

public class GreenMelody : CardData
{
    public GreenMelody()
    {
        cardName = "GreenMelody";
        cardDisplayName = "綠色旋律";
        cardDiscription = "增加100速度，每回合額外抽取1張行動卡";
        cardClass = CardClass.BARD;
        cardTarget = CardTarget.SELF;
        cardType = CardType.POWER;
        cardRarity = CardRarity.EPIC;
        cost = 3;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        base.Use(p, e);

        AddEffect(p, EffectController.EffectId.Speed, 100, -1, BuffStackType.StackValue);
        AddEffect(p, EffectController.EffectId.PrimaryColor, 1f, -1, BuffStackType.StackValue);
    }

    public override void Upgrade()
    {
        base.Upgrade();
        UpgradeBaseCost(2);
    }

    public override void TempUpgrade()
    {
        base.TempUpgrade();
        UpgradeBaseCost(2);
    }
}
