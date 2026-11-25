using UnityEngine;

public class EveryBodyGO : CardData
{
    public EveryBodyGO()
    {
        cardName = "EveryBodyGO";
        cardClass = CardClass.BARD;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        if (p == null) return;
        p.AdjustTimeLine(-baseAdvance, true);

        if (p.summons == null || p.summons.Count == 0) return;

        for (int i = 0; i < p.summons.Count; i++)
        {
            var summon = p.summons[i];
            if (summon == null) continue;

            var ec = summon.GetComponent<EffectController>();
            if (ec != null)
                ec.Apply(EffectController.EffectId.Strength, baseMagicNumber, 1, BuffStackType.StackValue);
            summon.AdjustTimeLine(baseAdvance2, false);
        }
    }

    /// <summary>時間軸預覽（與 Use() 的推拉條一致）。</summary>
    public override void PreviewTimeline(PlayerData p, EnemyManager e, System.Collections.Generic.List<TimelineShift> s)
    {
        if (p == null) return;
        Shift(s, p, -baseAdvance, true);
        foreach (var su in p.summons) Shift(s, su, baseAdvance2, false);
    }
}
