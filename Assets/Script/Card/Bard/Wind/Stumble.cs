using UnityEngine;

public class Stumble : CardData
{
    public Stumble()
    {
        cardName = "Stumble";
        cardClass = CardClass.BARD;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        base.Use(p, e);
        AddEffect(e, EffectController.EffectId.Fragile, 3, 2, BuffStackType.ExtendDuration);
        AddEffect(e, EffectController.EffectId.Speed, -10, 2, BuffStackType.StackValue);
    }
}
