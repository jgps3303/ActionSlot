using UnityEngine;

public class MasterOfBow : CardData
{
    public MasterOfBow()
    {
        cardName = "MasterOfBow";
        cardClass = CardClass.BARD;

    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        base.Use(p, e);
        AddEffect(p, EffectController.EffectId.MasterOfBow, 1, -1, BuffStackType.StackValue);
    }
}
