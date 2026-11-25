using UnityEngine;

public class LightLeg : CardData
{
    public LightLeg()
    {
        cardName = "LightLeg";
        cardClass = CardClass.BARD;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        base.Use(p, e);
        AddEffect(p, EffectController.EffectId.Speed, 50, -1, BuffStackType.StackValue);
    }
}
