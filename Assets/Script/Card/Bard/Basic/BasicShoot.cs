using UnityEngine;

public class BasicShoot : CardData
{
    public BasicShoot()
    {
        cardName = "BasicShoot";
        cardDisplayName = "射擊";
        cardDiscription = "造成5點傷害";
        cardClass = CardClass.BARD;
        cardTarget = CardTarget.ENEMY;
        cardType = CardType.ATTACK;
        cardRarity = CardRarity.BASIC;
        cost = 1;
        baseDamage = 5;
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
