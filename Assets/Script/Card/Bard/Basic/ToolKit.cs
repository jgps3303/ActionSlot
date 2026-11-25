using UnityEngine;

public class ToolKit : CardData
{
    public ToolKit()
    {
        cardName = "ToolKit";
        cardClass = CardClass.BARD;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        base.Use(p, e);
        p.DM.extraTurnDraw += 1;
        p.DM.extraThrow += 1;
    }
}
