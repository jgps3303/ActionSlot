using UnityEngine;

public class Perfection : CardData
{
    public Perfection()
    {
        cardName = "Perfection";
        cardClass = CardClass.BARD;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        base.Use(p, e);
        AddEffect(p, EffectController.EffectId.CostDown, 1f, -1, BuffStackType.StackValue);
    }
}
