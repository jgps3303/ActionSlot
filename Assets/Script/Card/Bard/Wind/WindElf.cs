using UnityEngine;

public class WindElf : CardData
{
    public WindElf()
    {
        cardName = "WindElf";
        cardClass = CardClass.BARD;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        base.Use(p, e);

        if (p == null) return;

        AddEffect(p, EffectController.EffectId.Speed, baseMagicNumber, 1, BuffStackType.StackValue);
        p.AdjustTimeLine(baseAdvance, true);
    }

    /// <summary>時間軸預覽（與 Use() 的推拉條一致）。</summary>
    public override void PreviewTimeline(PlayerData p, EnemyManager e, System.Collections.Generic.List<TimelineShift> s)
    {
        Shift(s, p, baseAdvance, true);
    }
}
