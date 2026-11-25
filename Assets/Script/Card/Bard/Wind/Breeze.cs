using UnityEngine;

public class Breeze : CardData
{
    public Breeze()
    {
        cardName = "Breeze";
        cardDisplayName = "吹拂";
        cardDiscription = "造成8點傷害，獲得8點格擋值";

        cardClass = CardClass.BARD;
        cardTarget = CardTarget.ENEMY;
        cardType = CardType.ATTACK;
        cardRarity = CardRarity.NORMAL;

        cost = 2;
        baseDamage = 8;
        baseGuard = 8;
        baseAttackTime = 1;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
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
