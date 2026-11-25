using UnityEngine;

public class Hiding : CardData
{

    public Hiding()
    {
        cardName = "Hiding";
        cardClass = CardClass.BARD;

    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        base.Use(p, e);
        p.AdjustTimeLine(baseAdvance, true);
    }
}