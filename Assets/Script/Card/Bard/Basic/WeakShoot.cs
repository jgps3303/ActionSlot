using UnityEngine;

public class WeakShoot : CardData
{
    public WeakShoot()
    {
        cardName = "WeakShoot";
        cardClass = CardClass.BARD;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        base.Use(p, e);
        AddEffect(e, EffectController.EffectId.WeakPoint, 1, -1, BuffStackType.StackValue);
    }
}
