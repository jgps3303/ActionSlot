using UnityEngine;

public class WindShoot : CardData
{
    private float nextActionAdvance = 5f;

    public WindShoot()
    {
        cardName = "WindShoot";
        cardDisplayName = "微風射擊";
        cardDiscription = "造成4點傷害，下次行動提前5%";
        cardClass = CardClass.BARD;
        cardTarget = CardTarget.ENEMY;
        cardType = CardType.ATTACK;
        cardRarity = CardRarity.BASIC;
        cost = 1;
        baseDamage = 4;
        baseAttackTime = 1;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        base.Use(p, e);

        if (p != null)
            p.AdjustTimeLine(nextActionAdvance, true);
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
