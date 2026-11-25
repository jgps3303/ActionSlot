using UnityEngine;

public class GreenMelody : CardData
{
    public GreenMelody()
    {
        cardName = "GreenMelody";
        cardClass = CardClass.BARD;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        base.Use(p, e);

        AddEffect(p, EffectController.EffectId.Speed, 100, -1, BuffStackType.StackValue);
        AddEffect(p, EffectController.EffectId.PrimaryColor, 1f, -1, BuffStackType.StackValue);
    }
}
