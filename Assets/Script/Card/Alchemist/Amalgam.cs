/// <summary>鍊金術士：傷害＋依槽中辰砂數提前自身。</summary>
public class Amalgam : CardData
{
    public Amalgam()
    {
        cardName = "Amalgam";
        cardClass = CardClass.ALCHEMIST;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        int c = Alchemy.Count("C");
        base.Use(p, e);
        if (c > 0) p.AdjustTimeLine(baseAdvance * c, true);
    }

    /// <summary>時間軸預覽（與 Use() 的推拉條一致）。</summary>
    public override void PreviewTimeline(PlayerData p, EnemyManager e, System.Collections.Generic.List<TimelineShift> s)
    {
        int c = Alchemy.Count("C");
        if (c > 0) Shift(s, p, baseAdvance * c, true);
    }
}
