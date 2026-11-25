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
        p.AdjustTimeLine(-50f, true);

        if (p.summons == null || p.summons.Count == 0) return;

        for (int i = 0; i < p.summons.Count; i++)
        {
            var summon = p.summons[i];
            if (summon == null) continue;

            var ec = summon.GetComponent<EffectController>();
            if (ec != null)
                ec.Apply(EffectController.EffectId.Strength, 3, 1, BuffStackType.StackValue);
            summon.AdjustTimeLine(100f, false);
        }
    }
}
