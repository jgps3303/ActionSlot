using UnityEngine;

public class Hook : CardData
{

    public Hook()
    {
        cardName = "Hook";
        cardClass = CardClass.BARD;

    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        base.Use(p, e);
        e.AdjustTimeLine(-baseAdvance, false);   // 推遲（原本正數＝把敵人往前推）
    }

    /// <summary>時間軸預覽（與 Use() 的推拉條一致）。</summary>
    public override void PreviewTimeline(PlayerData p, EnemyManager e, System.Collections.Generic.List<TimelineShift> s)
    {
        Shift(s, e, -baseAdvance, false);
    }
}
