using UnityEngine;

public class PushUp : CardData
{
    public PushUp()
    {
        cardName = "PushUp";
        cardClass = CardClass.BARD;
    }
    public override void Use(PlayerData p, EnemyManager e)
    {
        base.Use(p, e);
        foreach (SummonData summonData in p.summons)
        {
            summonData.AdjustTimeLine(25f , false);
        }
    }
}
