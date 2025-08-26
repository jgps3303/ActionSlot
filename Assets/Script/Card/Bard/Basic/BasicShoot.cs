using UnityEngine;

public class BasicShoot : CardData
{
    public BasicShoot()
    {
        cardName = "BasicShoot";
        cardClass = CardClass.BARD;
        cardTarget = CardTarget.ENEMY;
        cardType = CardType.ATTACK;
        cardRarity = CardRarity.BASIC;
        actionType = ActionType.CONSUMABLE;
        cost = 1;
        baseDamage = 5;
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
