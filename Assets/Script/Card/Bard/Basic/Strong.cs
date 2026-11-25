using UnityEngine;

public class Strong : CardData
{
    public Strong()
    {
        cardName = "Strong";
        cardClass = CardClass.BARD;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        base.Use(p, e);
        AddEffect(p, EffectController.EffectId.Strength, baseMagicNumber, -1, BuffStackType.StackValue);
        AddEffect(p, EffectController.EffectId.Strength, baseMagicNumber2, 1, BuffStackType.StackValue);
    }
}
