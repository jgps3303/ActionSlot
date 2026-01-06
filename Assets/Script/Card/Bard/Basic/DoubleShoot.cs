using UnityEngine;

public class DoubleShoot : CardData
{
    public DoubleShoot()
    {
        cardName = "DoubleShoot";
        cardDisplayName = "雙重射擊";
        cardDiscription = "造成造成6點傷害2次";
        cardClass = CardClass.BARD;
        cardTarget = CardTarget.ENEMY;
        cardType = CardType.ATTACK;
        cardRarity = CardRarity.BASIC;
        cost = 1;
        baseDamage = 6;
        baseAttackTime = 2;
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
