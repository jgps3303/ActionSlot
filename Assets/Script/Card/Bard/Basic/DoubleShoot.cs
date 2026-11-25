using UnityEngine;

public class DoubleShoot : CardData
{
    public DoubleShoot()
    {
        cardName = "DoubleShoot";
        cardClass = CardClass.BARD;
    }
    public override void Use(PlayerData p, EnemyManager e)
    {
        base.Use(p, e);
    }
}
