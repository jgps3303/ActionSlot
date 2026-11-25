using UnityEngine;

public class DelayShoot : CardData
{
    public DelayShoot()
    {
        cardName = "DelayShoot";
        cardDisplayName = "推遲射擊";
        cardDiscription = "造成11點傷害，推遲目標行動10%";
        cardClass = CardClass.BARD;
        cardTarget = CardTarget.ENEMY;
        cardType = CardType.ATTACK;
        cardRarity = CardRarity.NORMAL;
        cost = 2;
        baseDamage = 11;
        baseAttackTime = 1;
    }

    public override void Use(PlayerData p, EnemyManager  e)
    {
        base.Use(p, e);
        e.AdjustTimeLine(-10f,false);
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