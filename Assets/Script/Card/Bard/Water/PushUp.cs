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
            if (summonData != null) summonData.AdjustTimeLine(baseAdvance, false);
        }
    }

    /// <summary>時間軸預覽（與 Use() 的推拉條一致）。</summary>
    public override void PreviewTimeline(PlayerData p, EnemyManager e, System.Collections.Generic.List<TimelineShift> s)
    {
        if (p == null) return;
        foreach (var su in p.summons) Shift(s, su, baseAdvance, false);
    }
}
