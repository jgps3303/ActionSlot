using UnityEngine;

public class Storm : CardData
{
    public Storm()
    {
        cardName = "Storm";
        cardClass = CardClass.BARD;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        base.Use(p, e);
        var tl = Object.FindAnyObjectByType<TimeLineManager>();
        if (tl != null)
            tl.ResetAllProgress(offsetCurrentTurnActor: true);
    }

    /// <summary>時間軸預覽（與 Use() 的推拉條一致）。</summary>
    public override void PreviewTimeline(PlayerData p, EnemyManager e, System.Collections.Generic.List<TimelineShift> s)
    {
        s.Add(new TimelineShift { resetAll = true });
    }
}
