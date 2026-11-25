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

        AddEffect(e, EffectController.EffectId.Fragile, baseMagicNumber, baseMagicNumber, BuffStackType.ExtendDuration);
        AddEffect(e, EffectController.EffectId.WeakPoint, baseMagicNumber2, -1, BuffStackType.StackValue);
    }
}
