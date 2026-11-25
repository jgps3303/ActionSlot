using UnityEngine;

public class TidalSlash : CardData
{

    public TidalSlash()
    {
        cardName = "TidalSlash";
        cardClass = CardClass.BARD;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        base.Use(p, e);

        if (p == null || p.summons == null) return;

        for (int i = 0; i < p.summons.Count; i++)
        {
            var s = p.summons[i];
            if (s == null) continue;

            if (s.GetComponent<WaterFighter>() != null)
            {
                s.AdjustTimeLine(baseAdvance, false);
            }
        }
    }

    /// <summary>時間軸預覽（與 Use() 的推拉條一致）。</summary>
    public override void PreviewTimeline(PlayerData p, EnemyManager e, System.Collections.Generic.List<TimelineShift> s)
    {
        if (p == null) return;
        foreach (var su in p.summons)
            if (su != null && su.GetComponent<WaterFighter>() != null) Shift(s, su, baseAdvance, false);
    }
}
