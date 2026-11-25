using UnityEngine;

public class BurstShoot : CardData
{
    public BurstShoot()
    {
        cardName = "BurstShoot";
        cardClass = CardClass.BARD;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        base.Use(p, e);

        if (e == null) return;

        AddEffect(e, EffectController.EffectId.Burn, baseMagicNumber);
    }
}
