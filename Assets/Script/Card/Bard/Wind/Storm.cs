using UnityEngine;

public class Storm : CardData
{
    public Storm()
    {
        cardName = "Storm";
        cardDisplayName = "風暴降臨";
        cardDiscription = "對所有敵人造成5點傷害5次，重製所有單位的行動條";
        cardClass = CardClass.BARD;
        cardTarget = CardTarget.ALL_ENEMY;
        cardType = CardType.ATTACK;
        cardRarity = CardRarity.EPIC;
        cost = 3;
        baseDamage = 5;
        baseAttackTime = 5;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        base.Use(p, e);
        var tl = Object.FindAnyObjectByType<TimeLineManager>();
        if (tl != null)
            tl.ResetAllProgress(offsetCurrentTurnActor: true);
    }
    public override void Upgrade()
    {
        base.Upgrade();
        UpgradeBaseCost(2);
    }

    public override void TempUpgrade()
    {
        base.TempUpgrade();
        UpgradeBaseCost(2);
    }
}
