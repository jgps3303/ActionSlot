using UnityEngine;

public class MakingArrow : CardData
{
    public MakingArrow()
    {
        cardName = "MakingArrow";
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

        p.actionBarManager.turnExtraSlot = Mathf.Max(0, p.actionBarManager.turnExtraSlot - 1);
        hasAppliedInitialEffect = false;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        base.Use(p, e);
        p.TurnAddCard(2);
    }
}
