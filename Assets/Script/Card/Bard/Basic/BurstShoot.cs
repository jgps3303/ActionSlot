using UnityEngine;

public class BurstShoot : CardData
{
    public BurstShoot()
    {
        cardName = "BurstShoot";
        cardDisplayName = "爆裂射擊";
        cardDiscription = "造成13點傷害，給予目標6點灼傷";
        cardClass = CardClass.BARD;
        cardTarget = CardTarget.ENEMY;
        cardType = CardType.ATTACK;
        cardRarity = CardRarity.NORMAL;
        cost = 2;
        baseDamage = 13;
        baseAttackTime = 1;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        base.Use(p, e);

        if (e == null) return;

        AddEffect(e, EffectController.EffectId.Burn, 6, 1, BuffStackType.StackValue);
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
