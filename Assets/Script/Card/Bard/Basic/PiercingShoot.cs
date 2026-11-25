using UnityEngine;

public class PiercingShoot : CardData
{
    public PiercingShoot()
    {
        cardName = "PiercingShoot";
        cardClass = CardClass.BARD;
    }
    public override void Use(PlayerData p, EnemyManager e)
    {
        base.Use(p, e);
    }
}
