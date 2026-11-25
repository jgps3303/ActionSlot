using UnityEngine;

public class WaterMelody : CardData
{
    public WaterMelody()
    {
        cardName = "WaterMelody";
        cardClass = CardClass.BARD;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        base.Use(p, e);
        if (p != null)
            p.maxSummons += 1;
    }
}
