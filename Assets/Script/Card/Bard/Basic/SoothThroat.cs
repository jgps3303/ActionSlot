using UnityEngine;

public class SoothThroat : CardData
{
    public SoothThroat()
    {
        cardName = "SoothThroat";
        cardClass = CardClass.BARD;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        base.Use(p, e);
        AddEffect(p, EffectController.EffectId.NextTurnSlot, 1, 1, BuffStackType.StackValue);
    }
}
