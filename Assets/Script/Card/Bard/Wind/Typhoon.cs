using UnityEngine;

public class Typhoon : CardData
{
    public Typhoon()
    {
        cardName = "Typhoon";
        cardClass = CardClass.BARD;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        base.Use(p, e);
        AddEffect(p, EffectController.EffectId.Speed, baseMagicNumber, -1, BuffStackType.StackValue);
    }
}
