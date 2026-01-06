using UnityEngine;

public class Stumble : CardData
{
    public Stumble()
    {
        cardName = "Stumble";
        cardDisplayName = "絆倒";
        cardDiscription = "給予3層易傷，目標減少5速度2回合";
        cardClass = CardClass.BARD;
        cardTarget = CardTarget.ENEMY;
        cardType = CardType.SKILL;
        cardRarity = CardRarity.RARE;
        cost = 1;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        base.Use(p, e);
        AddEffect(e, EffectController.EffectId.Fragile, 3, 2, BuffStackType.ExtendDuration);
        AddEffect(e, EffectController.EffectId.Speed, -0.1f, 2, BuffStackType.StackValue);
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
