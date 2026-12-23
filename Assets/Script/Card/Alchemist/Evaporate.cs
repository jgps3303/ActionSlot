/// <summary>鍊金術士：捨棄最舊元素＋提前自身。</summary>
public class Evaporate : CardData
{
    public Evaporate()
    {
        cardName = "Evaporate";
        cardClass = CardClass.ALCHEMIST;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        BattleCommands.Run("element_discard(oldest)", p);
        p.AdjustTimeLine(baseAdvance, true);
    }

    /// <summary>時間軸預覽（與 Use() 的推拉條一致）。</summary>
    public override void PreviewTimeline(PlayerData p, EnemyManager e, System.Collections.Generic.List<TimelineShift> s)
    {
        Shift(s, p, baseAdvance, true);
    }
}
