using UnityEngine;

public class PiercingShoot : CardData
{
    public PiercingShoot()
    {
        cardName = "PiercingShoot";
        cardDisplayName = "穿透射擊";
        cardDiscription = "對所有敵人造成7點傷害";
        cardClass = CardClass.BARD;
        cardTarget = CardTarget.ALL_ENEMY;
        cardType = CardType.ATTACK;
        cardRarity = CardRarity.BASIC;
        cost = 1;
        baseDamage = 7;
        baseAttackTime = 1;
    }
    public override void Use(PlayerData p, EnemyManager e)
    {
        base.Use(p, e);
    }
    public override void Upgrade()
    {
        base.Upgrade();
        UpgradeDamage(2);
    }
    public override void TempUpgrade()
    {
        base.TempUpgrade();
        UpgradeDamage(2);
    }
}
