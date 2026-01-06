using UnityEngine;

public class Impaling : CardData
{
    public Impaling()
    {
        cardName = "Impaling";
        cardDisplayName = "穿刺";
        cardDiscription = "造成2點傷害4次";
        cardClass = CardClass.BARD;
        cardTarget = CardTarget.ENEMY;
        cardType = CardType.ATTACK;
        cardRarity = CardRarity.NORMAL;
        cost = 2;

        baseDamage = 2;
        baseAttackTime = 4;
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