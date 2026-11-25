using UnityEngine;

public class Walking : CardData
{
    public Walking()
    {
        cardName = "Walking";
        cardClass = CardClass.BARD;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        base.Use(p, e);

        if (p != null && p.DM != null)
            p.DM.extraTurnDraw += 1;
    }
}
