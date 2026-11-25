using UnityEngine;

public class ShootLeaf : CardData
{
    public ShootLeaf()
    {
        cardName = "ShootLeaf";
        cardClass = CardClass.BARD;


    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        base.Use(p, e);
        if (e == null) return;

        AddEffect(e, EffectController.EffectId.Fragile, 2, 2, BuffStackType.ExtendDuration);
        AddEffect(e, EffectController.EffectId.WeakPoint, 3, -1, BuffStackType.StackValue);
    }
}
