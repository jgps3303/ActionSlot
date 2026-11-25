using UnityEngine;

public class Guard : CardData
{
    public Guard()
    {
        cardName = "Guard";
        cardClass = CardClass.BARD;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        base.Use(p, e);
    }
}