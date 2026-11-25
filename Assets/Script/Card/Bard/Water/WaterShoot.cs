using UnityEngine;

public class WaterShoot : CardData
{

    public WaterShoot()
    {
        cardName = "WaterShoot";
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
