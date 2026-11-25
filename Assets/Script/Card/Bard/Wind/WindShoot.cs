using UnityEngine;

public class WindShoot : CardData
{

    public WindShoot()
    {
        cardName = "WindShoot";
        cardClass = CardClass.BARD;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        base.Use(p, e);

        if (p != null)
            p.AdjustTimeLine(baseAdvance, true);
    }
}
