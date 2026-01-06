using UnityEngine;

public class Hurricane : CardData
{
    private float advance = 20f;

    public Hurricane()
    {
        cardName = "Hurricane";
        cardDisplayName = "颶風";
        cardDiscription = "造成9點傷害，下次行動提前20%";
        cardClass = CardClass.BARD;
        cardTarget = CardTarget.ALL_ENEMY;
        cardType = CardType.ATTACK;
        cardRarity = CardRarity.RARE;
        cost = 1;

        baseDamage = 9;
        baseAttackTime = 1;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        base.Use(p, e);
        p.AdjustTimeLine(advance, true);
    }

    public override void Upgrade()
    {
        base.Upgrade();
        UpgradeDamage(5);
        cardDiscription = "造成14點傷害，下次行動提前20%";
    }

    public override void TempUpgrade()
    {
        base.TempUpgrade();
        UpgradeDamage(5);
        cardDiscription = "造成14點傷害，下次行動提前20%";
    }
}
