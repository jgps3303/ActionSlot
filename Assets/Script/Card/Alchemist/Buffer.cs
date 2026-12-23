/// <summary>鍊金術士：格擋＋推遲自身。</summary>
public class Buffer : CardData
{
    public Buffer()
    {
        cardName = "Buffer";
        cardClass = CardClass.ALCHEMIST;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        base.Use(p, e);
        p.AdjustTimeLine(-baseAdvance, true);
    }

    /// <summary>時間軸預覽（與 Use() 的推拉條一致）。</summary>
    public override void PreviewTimeline(PlayerData p, EnemyManager e, System.Collections.Generic.List<TimelineShift> s)
    {
        Shift(s, p, -baseAdvance, true);
    }
}
