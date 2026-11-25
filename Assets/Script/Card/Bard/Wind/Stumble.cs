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
        AddEffect(e, EffectController.EffectId.Fragile, baseMagicNumber, baseMagicNumber, BuffStackType.ExtendDuration);
        AddEffect(e, EffectController.EffectId.Speed, -baseMagicNumber2, baseDuration, BuffStackType.StackValue);
    }
}
