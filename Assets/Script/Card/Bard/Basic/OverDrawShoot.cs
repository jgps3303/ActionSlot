using UnityEngine;

public class OverDrawShoot : CardData
{
    public OverDrawShoot()
    {
        cardName = "OverDrawShoot";
        cardClass = CardClass.BARD;
    }
    public override void Use(PlayerData p, EnemyManager e)
    {
        base.Use(p, e);
        p.AdjustTimeLine(-baseAdvance, true);
    }
}
