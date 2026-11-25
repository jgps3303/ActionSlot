using UnityEngine;

public class Bubble : CardData
{
    public Bubble()
    {
        cardName = "Bubble";
        cardClass = CardClass.BARD;

    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        base.Use(p, e);
    }
}
