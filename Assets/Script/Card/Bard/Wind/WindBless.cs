using UnityEngine;

public class WindBless : CardData
{
    public WindBless()
    {
        cardName = "WindBless";
        cardClass = CardClass.BARD;

    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        base.Use(p, e);

        if (p != null && p.actionBarManager != null)
            AddEffect(p, EffectController.EffectId.NextTurnSlot, 1, -1, BuffStackType.StackValue);

        if (p != null && p.DM != null)
            p.DM.extraTurnDraw += 3;
    }
}
