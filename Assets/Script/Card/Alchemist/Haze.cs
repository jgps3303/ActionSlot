/// <summary>鍊金術士：推遲所有敵人。</summary>
public class Haze : CardData
{
    public Haze()
    {
        cardName = "Haze";
        cardClass = CardClass.ALCHEMIST;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        foreach (var en in LiveEnemies()) en.AdjustTimeLine(-baseAdvance, false);
    }

    /// <summary>時間軸預覽（與 Use() 的推拉條一致）。</summary>
    public override void PreviewTimeline(PlayerData p, EnemyManager e, System.Collections.Generic.List<TimelineShift> s)
    {
        foreach (var en in LiveEnemies()) Shift(s, en, -baseAdvance, false);
    }
}
