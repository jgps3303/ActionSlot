using UnityEngine;

public class Strong : CardData
{
    public Strong()
    {
        cardName = "Strong";
        cardDisplayName = "強壯";
        cardDiscription = "獲得1力量，獲得3臨時力量";
        cardClass = CardClass.BARD;
        cardTarget = CardTarget.SELF;
        cardType = CardType.SKILL;
        cardRarity = CardRarity.RARE;
        cost = 1;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        base.Use(p, e);
        AddEffect(p, EffectController.EffectId.Strength, 1, -1, BuffStackType.StackValue);
        AddEffect(p, EffectController.EffectId.Strength, 3, 1, BuffStackType.StackValue);
    }

    public override void Upgrade()
    {
        base.Upgrade();
        UpgradeBaseCost(0); // upgrade -1 => cost -1
    }

    public override void TempUpgrade()
    {
        base.TempUpgrade();
        UpgradeBaseCost(0);
    }
}
