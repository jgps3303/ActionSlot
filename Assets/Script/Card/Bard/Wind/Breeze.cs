using UnityEngine;

public class Breeze : CardData
{
    public Breeze()
    {
        cardName = "Breeze";

        cardClass = CardClass.BARD;

    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        base.Use(p, e);
    }
}
