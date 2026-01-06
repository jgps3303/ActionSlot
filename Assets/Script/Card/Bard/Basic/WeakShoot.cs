using UnityEngine;

public class WeakShoot : CardData
{
    public WeakShoot()
    {
        cardName = "WeakShoot";
        cardDisplayName = "弱點射擊";
        cardDiscription = "造成8點傷害，給予1層[弱點]效果";
        cardClass = CardClass.BARD;
        cardTarget = CardTarget.ENEMY;
        cardType = CardType.ATTACK;
        cardRarity = CardRarity.RARE;
        cost = 1;
        baseDamage = 8;
        baseAttackTime = 1;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        base.Use(p, e);
        AddEffect(e, EffectController.EffectId.WeakPoint, 1, -1, BuffStackType.StackValue);
    }

    public override void Upgrade()
    {
        base.Upgrade();
        UpgradeDamage(1);
    }

    public override void TempUpgrade()
    {
        base.TempUpgrade();
        UpgradeDamage(1);
    }
}
