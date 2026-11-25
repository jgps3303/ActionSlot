using UnityEngine;

public class FireArmor : CardData
{
    public FireArmor()
    {
        cardName = "FireArmor";
        cardClass = CardClass.BARD;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        base.Use(p, e);
        AddEffect(p, EffectController.EffectId.FireArmor, 1, -1, BuffStackType.StackValue);
    }
}
