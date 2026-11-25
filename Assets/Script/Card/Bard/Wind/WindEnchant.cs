using UnityEngine;

public class WindEnchant : CardData
{

    public WindEnchant()
    {
        cardName = "WindEnchant";
        cardClass = CardClass.BARD;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        base.Use(p, e);

        if (p != null && p.DM != null)
            p.DM.extraTurnDraw += 1;

        if (p != null)
            p.AdjustTimeLine(baseAdvance, true);
    }
}
