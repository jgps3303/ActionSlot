using UnityEngine;

public class Cloak : CardData
{
    public Cloak()
    {
        cardName = "Cloak";
        cardClass = CardClass.BARD;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        base.Use(p, e);
    }
}
