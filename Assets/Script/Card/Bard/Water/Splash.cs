using UnityEngine;

public class Splash : CardData
{
    public Splash()
    {
        cardName = "Splash";
        cardClass = CardClass.BARD;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        base.Use(p, e);
    }
}
