/// <summary>鍊金術士：練成＋推遲自身。</summary>
public class Quench : CardData
{
    public Quench()
    {
        cardName = "Quench";
        cardClass = CardClass.ALCHEMIST;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        BattleHUD.Toast(Alchemy.Transmute(p));
        p.AdjustTimeLine(-baseAdvance, true);
    }

    /// <summary>時間軸預覽（與 Use() 的推拉條一致）。</summary>
    public override void PreviewTimeline(PlayerData p, EnemyManager e, System.Collections.Generic.List<TimelineShift> s)
    {
        Shift(s, p, -baseAdvance, true);
    }
}
