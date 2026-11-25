using UnityEngine;

public class DelayShoot : CardData
{
    public DelayShoot()
    {
        cardName = "DelayShoot";
        cardClass = CardClass.BARD;
    }

    public override void Use(PlayerData p, EnemyManager  e)
    {
        base.Use(p, e);
        if (e != null) e.AdjustTimeLine(-baseAdvance, false);   // 目標可能已被前面的卡打死
    }

    /// <summary>時間軸預覽（與 Use() 的推拉條一致）。</summary>
    public override void PreviewTimeline(PlayerData p, EnemyManager e, System.Collections.Generic.List<TimelineShift> s)
    {
        Shift(s, e, -baseAdvance, false);
    }
}
