using UnityEngine;

public class Campfire : CardData
{
    public Campfire()
    {
        cardName = "Campfire";
        cardClass = CardClass.BARD;

    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        base.Use(p, e);
        p.health.Heal(8);
    }

    public override void InitialEffect(PlayerData p, EnemyManager e = null)
    {
        if (hasAppliedInitialEffect) return;
        if (p == null) return;

        p.TurnAddCard(1);
        hasAppliedInitialEffect = true;
    }

    public override void ResetInitialEffect(PlayerData p, EnemyManager e = null)
    {
        if (!hasAppliedInitialEffect) return;
        if (p == null) return;

        p.TurnAddCard(-1);
        hasAppliedInitialEffect = false;
    }
}
