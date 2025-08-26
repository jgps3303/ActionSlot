using UnityEngine;

public class PrimaryColor : CardData
{
    public PrimaryColor()
    {
        cardName = "PrimaryColor";
        cardClass = CardClass.BARD;
        cardTarget = CardTarget.SELF;
        cardType = CardType.POWER;
        cost = 3;
    }
    public override void Use(PlayerData p, EnemyData e)
    {
        base.Use(p, e);
        p.ApplyEffect("PrimaryColor", 1f, -1);
    }

}
