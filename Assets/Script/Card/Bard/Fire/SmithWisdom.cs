using UnityEngine;

public class SmithWisdom : CardData
{
    public SmithWisdom()
    {
        cardName = "SmithWisdom";
        cardClass = CardClass.BARD;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        base.Use(p, e);

        p?.TurnAddCard(1);
        AddEffect(p, EffectController.EffectId.NextTurnSlot, 1, 1, BuffStackType.StackValue);
    }

    public override void InitialEffect(PlayerData p, EnemyManager e = null)
    {
        if (hasAppliedInitialEffect) return;
        if (!upgraded && !tempUpgraded) return;
        if (p == null || p.actionBarManager == null) return;

        p.actionBarManager.turnExtraSlot += 1;
        hasAppliedInitialEffect = true;
    }

    public override void ResetInitialEffect(PlayerData p, EnemyManager e = null)
    {
        if (!hasAppliedInitialEffect) return;
        if (!upgraded && !tempUpgraded) return;
        if (p == null || p.actionBarManager == null) return;

        p.actionBarManager.turnExtraSlot -= 1;
        hasAppliedInitialEffect = false;
    }
}
