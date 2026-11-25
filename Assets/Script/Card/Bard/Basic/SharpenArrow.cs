using UnityEngine;

public class SharpenArrow : CardData
{
    public SharpenArrow()
    {
        cardName = "SharpenArrow";
        cardClass = CardClass.BARD;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        AddEffect(p, EffectController.EffectId.Strength, baseMagicNumber, -1, BuffStackType.StackValue);
    }
}
