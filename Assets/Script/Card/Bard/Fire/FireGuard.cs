using UnityEngine;

public class FireGuard : CardData
{
    public FireGuard()
    {
        cardName = "FireGuard";
        cardClass = CardClass.BARD;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        if (p == null) return;

        base.Use(p, e);

        var ec = p.GetComponent<EffectController>();
        if (ec != null)
            ec.Apply(EffectController.EffectId.Strength, 1, 1, BuffStackType.StackValue);
    }
}
