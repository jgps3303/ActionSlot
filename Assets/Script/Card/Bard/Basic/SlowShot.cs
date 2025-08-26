using UnityEngine;

public class SlowShot : CardData
{
    public SlowShot()
    {
        cardName = "SlowShot";
        cardClass = CardClass.BARD;
        cardTarget = CardTarget.ENEMY;
        cardType = CardType.ATTACK;
        cardRarity = CardRarity.NORMAL;
        cost = 1;
        baseDamage = 8;
    }

    public override void Use(PlayerData p, EnemyData e)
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