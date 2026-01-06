using UnityEngine;

public class OverDrawShoot : CardData
{
    public OverDrawShoot()
    {
        cardName = "OverDrawShoot";
        cardDisplayName = "透支射擊";
        cardDiscription = "造成15點傷害，推遲自身下次行動20%";
        cardClass = CardClass.BARD;
        cardTarget = CardTarget.ENEMY;
        cardType = CardType.ATTACK;
        cardRarity = CardRarity.BASIC;
        cost = 1;
        baseDamage = 15;
        baseAttackTime = 1;
    }
    public override void Use(PlayerData p, EnemyManager e)
    {
        base.Use(p, e);
        p.AdjustTimeLine(-20f, true);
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
