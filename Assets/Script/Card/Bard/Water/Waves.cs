using UnityEngine;

public class Waves : CardData
{
    public Waves()
    {
        cardName = "Waves";
        cardDisplayName = "波浪";
        cardDiscription = "造成13點傷害，獲得6點格擋值";
        cardClass = CardClass.BARD;
        cardTarget = CardTarget.ENEMY;
        cardType = CardType.ATTACK;
        cardRarity = CardRarity.NORMAL;
        cost = 2;
        baseDamage = 13;
        baseGuard = 6;
        baseAttackTime = 1;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        base.Use(p, e);
    }

    public override void Upgrade()
    {
        base.Upgrade();
        UpgradeBaseCost(1); // upgrade -1 => cost 1
    }

    public override void TempUpgrade()
    {
        base.TempUpgrade();
        UpgradeBaseCost(1);
    }
}
