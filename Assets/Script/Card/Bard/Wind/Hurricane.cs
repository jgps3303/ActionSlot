using UnityEngine;

public class Hurricane : CardData
{

    public Hurricane()
    {
        cardName = "Hurricane";
        cardClass = CardClass.BARD;

    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        base.Use(p, e);
        p.AdjustTimeLine(baseAdvance, true);
    }
}
