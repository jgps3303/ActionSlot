using UnityEngine;

public class Waves : CardData
{
    public Waves()
    {
        cardName = "Waves";
        cardClass = CardClass.BARD;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        base.Use(p, e);
    }
}
