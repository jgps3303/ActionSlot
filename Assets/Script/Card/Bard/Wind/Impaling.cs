using UnityEngine;

public class Impaling : CardData
{
    public Impaling()
    {
        cardName = "Impaling";
        cardClass = CardClass.BARD;

    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        base.Use(p, e);
    }
}