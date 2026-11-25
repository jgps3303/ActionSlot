using UnityEngine;

public class FrozenShoot : CardData
{
    public FrozenShoot()
    {
        cardName = "FrozenShoot";
        cardClass = CardClass.BARD;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        base.Use(p, e);
        if (e == null) return;

        AddEffect(e, EffectController.EffectId.Speed, -baseMagicNumber, 1, BuffStackType.ExtendDuration);
    }
}
