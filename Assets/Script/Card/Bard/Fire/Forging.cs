using UnityEngine;

public class Forging : CardData
{
    public Forging()
    {
        cardName = "Forging";
        cardClass = CardClass.BARD;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        base.Use(p, e);
        AddEffect(p, EffectController.EffectId.Forge, baseMagicNumber, -1, BuffStackType.StackValue);
    }
}
