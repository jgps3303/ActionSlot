using UnityEngine;

public class Splash : CardData
{
    public Splash()
    {
        cardName = "Splash";
        cardDisplayName = "潑濺";
        cardDiscription = "對所有敵人造成8點傷害";
        cardClass = CardClass.BARD;
        cardTarget = CardTarget.ALL_ENEMY;
        cardType = CardType.ATTACK;
        cardRarity = CardRarity.NORMAL;
        cost = 1;
        baseDamage = 8;
        baseAttackTime = 1;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        base.Use(p, e);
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
