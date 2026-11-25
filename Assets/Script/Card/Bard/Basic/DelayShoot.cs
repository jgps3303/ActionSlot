using UnityEngine;

public class DelayShoot : CardData
{
    public DelayShoot()
    {
        cardName = "DelayShoot";
        cardClass = CardClass.BARD;
    }

    public override void Use(PlayerData p, EnemyManager  e)
    {
        base.Use(p, e);
        if (e != null) e.AdjustTimeLine(-baseAdvance, false);   // 目標可能已被前面的卡打死
    }
}