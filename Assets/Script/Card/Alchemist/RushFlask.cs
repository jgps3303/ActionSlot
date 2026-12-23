/// <summary>鍊金術士：多段＋提前自身。</summary>
public class RushFlask : CardData
{
    public RushFlask()
    {
        cardName = "RushFlask";
        cardClass = CardClass.ALCHEMIST;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        base.Use(p, e);
        p.AdjustTimeLine(baseAdvance, true);
    }

    /// <summary>時間軸預覽（與 Use() 的推拉條一致）。</summary>
    public override void PreviewTimeline(PlayerData p, EnemyManager e, System.Collections.Generic.List<TimelineShift> s)
    {
        Shift(s, p, baseAdvance, true);
    }
}
