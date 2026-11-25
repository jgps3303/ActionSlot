using UnityEngine;

public class WindGuard : CardData
{

    public WindGuard()
    {
        cardName = "WindGuard";
        cardClass = CardClass.BARD;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        base.Use(p, e);

        if (p != null)
            p.AdjustTimeLine(baseAdvance, true);
    }
}
