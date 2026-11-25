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
        AddEffect(p, EffectController.EffectId.Speed, baseMagicNumber, -1, BuffStackType.StackValue);
    }
}
