using UnityEngine;

public class BasicShoot : CardData
{
    public BasicShoot()
    {
        cardName = "BasicShoot";
        cardClass = CardClass.BARD;
    }
    public override void Use(PlayerData p, EnemyManager e)
    {
        base.Use(p, e);
    }
}
