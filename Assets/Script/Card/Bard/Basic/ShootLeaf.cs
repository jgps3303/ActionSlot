using UnityEngine;

public class ShootLeaf : CardData
{
    public ShootLeaf()
    {
        cardName = "ShootLeaf";
        cardDisplayName = "百步穿楊";
        cardDiscription = "[固有]造成13點傷害，給予2層易傷、3層弱點";
        cardClass = CardClass.BARD;
        cardTarget = CardTarget.ENEMY;
        cardType = CardType.ATTACK;
        cardRarity = CardRarity.EPIC;

        cost = 1;
        baseDamage = 13;
        baseAttackTime = 1;

        tags |= CardTag.Innate;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        base.Use(p, e);
        if (e == null) return;

        AddEffect(e, EffectController.EffectId.Fragile, 2, 2, BuffStackType.ExtendDuration);
        AddEffect(e, EffectController.EffectId.WeakPoint, 3, -1, BuffStackType.StackValue);
    }

    public override void Upgrade()
    {
        base.Upgrade();
        UpgradeDamage(3);
    }

    public override void TempUpgrade()
    {
        base.TempUpgrade();
        UpgradeDamage(3);
    }
}
