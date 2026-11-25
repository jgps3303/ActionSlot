using UnityEngine;

public class DragonScale : CardData
{
    public DragonScale()
    {
        cardName = "DragonScale";
        cardClass = CardClass.BARD;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        base.Use(p, e);
    }
}
