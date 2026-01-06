using UnityEngine;

public class FireArmor : CardData
{
    public FireArmor()
    {
        cardName = "FireArmor";
        cardDisplayName = "火鎧";
        cardDiscription = "受傷害時給予攻擊者5層灼傷";
        cardClass = CardClass.BARD;
        cardTarget = CardTarget.SELF;
        cardType = CardType.POWER;
        cardRarity = CardRarity.RARE;
        cost = 2;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        base.Use(p, e);
        AddEffect(p, EffectController.EffectId.FireArmor, 1, -1, BuffStackType.StackValue);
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
