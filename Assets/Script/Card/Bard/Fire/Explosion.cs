using UnityEngine;

public class Explosion : CardData
{
    public Explosion()
    {
        cardName = "Explosion";
        cardDisplayName = "爆炸！！";
        cardDiscription = "對自身造成5點傷害，對所有敵人造成25點傷害";
        cardClass = CardClass.BARD;
        cardTarget = CardTarget.ALL_ENEMY;
        cardType = CardType.ATTACK;
        cardRarity = CardRarity.RARE;
        cost = 2;
        baseDamage = 25;
        baseAttackTime = 1;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        if (p == null) return;

        var hp = p.GetComponent<Health>();
        if (hp != null)
            hp.TakeDamage(5);
        base.Use(p, e);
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
