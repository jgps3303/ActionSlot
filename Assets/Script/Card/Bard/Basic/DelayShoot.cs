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
        e.AdjustTimeLine(-10f,false);
    }
}