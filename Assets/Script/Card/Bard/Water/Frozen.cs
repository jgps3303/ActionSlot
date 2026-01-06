using UnityEngine;

public class FrozenShoot : CardData
{
    public FrozenShoot()
    {
        cardName = "FrozenShoot";
        cardDisplayName = "寒冰射擊";
        cardDiscription = "造成8點傷害，目標減少0.5速度1回合";
        cardClass = CardClass.BARD;
        cardTarget = CardTarget.ENEMY;
        cardType = CardType.ATTACK;
        cardRarity = CardRarity.RARE;
        cost = 2;
        baseDamage = 8;
        baseAttackTime = 1;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        base.Use(p, e);
        if (e == null) return;

        AddEffect(e, EffectController.EffectId.Speed, -0.5f, 1, BuffStackType.ExtendDuration);
    }

    public override void Upgrade()
    {
        base.Upgrade();
        UpgradeDamage(5);
    }

    public override void TempUpgrade()
    {
        base.TempUpgrade();
        UpgradeDamage(5);
    }
}
