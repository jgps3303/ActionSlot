using UnityEngine;

public class RiskingLife : CardData
{
    public RiskingLife()
    {
        cardName = "RiskingLife";
        cardClass = CardClass.BARD;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        base.Use(p, e);
        AddEffect(p, EffectController.EffectId.RiskingLife, 1, -1, BuffStackType.StackValue);
    }
}
