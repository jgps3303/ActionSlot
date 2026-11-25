using UnityEngine;

public class Warming : CardData
{

    public Warming()
    {
        cardName = "Warming";
        cardClass = CardClass.BARD;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        if (p != null && p.DM != null)
            p.DM.extraTurnDraw += 1;

        if (p == null || p.summons == null) return;

        for (int i = 0; i < p.summons.Count; i++)
        {
            var s = p.summons[i];
            if (s == null) continue;
            s.GainGuard(baseMagicNumber);
        }
    }
}
