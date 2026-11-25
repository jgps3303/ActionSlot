using UnityEngine;

public class FireEnchant : CardData
{
    public FireEnchant()
    {
        cardName = "FireEnchant";
        cardClass = CardClass.BARD;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        if (p == null) return;
        p.FireEnchant = true;
    }
}
