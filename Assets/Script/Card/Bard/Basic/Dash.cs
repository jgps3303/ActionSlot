using UnityEngine;

public class Dash : CardData
{
    public Dash()
    {
        cardName = "Dash";
        cardClass = CardClass.BARD;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        base.Use(p, e);

        if (p == null) return;
        p.AdjustTimeLine(baseAdvance, true);
    }
}
