using UnityEngine;

public class WaterEnchant : CardData
{

    public WaterEnchant()
    {
        cardName = "WaterEnchant";
        cardClass = CardClass.BARD;

    }

    public override void InitialEffect(PlayerData p, EnemyManager e = null)
    {
        if (hasAppliedInitialEffect) return;
        if (p == null || p.actionBarManager == null) return;

        p.actionBarManager.turnExtraSlot += 1;
        hasAppliedInitialEffect = true;
    }

    public override void ResetInitialEffect(PlayerData p, EnemyManager e = null)
    {
        if (!hasAppliedInitialEffect) return;
        if (p == null || p.actionBarManager == null) return;

        p.actionBarManager.turnExtraSlot -= 1;
        hasAppliedInitialEffect = false;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        base.Use(p, e);

        if (p == null) return;
        AddEffect(p, EffectController.EffectId.NextTurnSlot, baseMagicNumber, 1, BuffStackType.StackValue);
        p.AdjustTimeLine(baseAdvance, true);
    }
}
