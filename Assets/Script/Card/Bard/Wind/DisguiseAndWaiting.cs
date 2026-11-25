using UnityEngine;

public class DisguiseAndWaiting : CardData
{
    public DisguiseAndWaiting()
    {
        cardName = "DisguiseAndWaiting";
        cardClass = CardClass.BARD;

    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        base.Use(p,e);
    }
}
