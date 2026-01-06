using UnityEngine;

public class SlowShoot : CardData
{
    public SlowShoot()
    {
        cardName = "SlowShoot";
        cardDisplayName = "緩速射擊";
        cardDiscription = "造成8點傷害，減少5點速度1回合";
        cardClass = CardClass.BARD;
        cardTarget = CardTarget.ENEMY;
        cardType = CardType.ATTACK;
        cardRarity = CardRarity.NORMAL;
        cost = 1;
        baseDamage = 8;
        baseAttackTime = 1;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        base.Use(p, e);
        AddEffect(e,EffectController.EffectId.Speed, -0.05f, 1);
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