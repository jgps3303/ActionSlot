using UnityEngine;

public class TwineShoot : CardData
{
    public TwineShoot()
    {
        cardName = "TwineShoot";
        cardClass = CardClass.BARD;
    }
    public override void Use(PlayerData p, EnemyManager e)
    {
        base.Use(p, e);
        AddEffect(e,EffectController.EffectId.Speed, -baseMagicNumber, 1);
        if (e != null) e.AdjustTimeLine(-baseAdvance, false);
    }

    /// <summary>時間軸預覽（與 Use() 的推拉條一致）。</summary>
    public override void PreviewTimeline(PlayerData p, EnemyManager e, System.Collections.Generic.List<TimelineShift> s)
    {
        Shift(s, e, -baseAdvance, false);
    }
}
