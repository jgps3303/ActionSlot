using UnityEngine;

public class BigDraw : CardData
{
    public BigDraw()
    {
        cardName = "BigDraw";
        cardClass = CardClass.BARD;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        base.Use(p, e);
        p.DM.extraTurnThrow += baseMagicNumber;
        
    }
}
