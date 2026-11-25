using UnityEngine;

public class WaterGuard : CardData
{

    public WaterGuard()
    {
        cardName = "WaterGuard";
        cardClass = CardClass.BARD;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        base.Use(p, e);

        var summons = CardAction.SummonSelector.GetAllSummons();
        if (summons == null || summons.Count == 0) return;

        int idx = Random.Range(0, summons.Count);
        var s = summons[idx];
        if (s != null)
            s.AdjustTimeLine(baseAdvance, false);
    }
}
