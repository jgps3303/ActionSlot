/// <summary>鍊金術士：傷害＋推遲目標。</summary>
public class QuicksilverShot : CardData
{
    public QuicksilverShot()
    {
        cardName = "QuicksilverShot";
        cardClass = CardClass.ALCHEMIST;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        base.Use(p, e);
        if (e != null) e.AdjustTimeLine(-baseAdvance, false);
    }

    /// <summary>時間軸預覽（與 Use() 的推拉條一致）。</summary>
    public override void PreviewTimeline(PlayerData p, EnemyManager e, System.Collections.Generic.List<TimelineShift> s)
    {
        Shift(s, e, -baseAdvance, false);
    }
}
