using UnityEngine;

public class Encourage : CardData
{
    public Encourage()
    {
        cardName = "Encourage";
        cardClass = CardClass.BARD;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        if (p == null || p.summons == null || p.summons.Count == 0) return;

        for (int i = 0; i < p.summons.Count; i++)
        {
            var summon = p.summons[i];
            if (summon == null) continue;

            var ec = summon.GetComponent<EffectController>();
            if (ec != null)
                ec.Apply(EffectController.EffectId.Strength, baseMagicNumber, -1, BuffStackType.StackValue);

            summon.AdjustTimeLine(baseAdvance, false);
        }
    }
}
