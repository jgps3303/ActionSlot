using UnityEngine;

public class PlayingWater : CardData
{
    public PlayingWater()
    {
        cardName = "PlayingWater";
        cardClass = CardClass.BARD;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        base.Use(p, e);
        AddEffect(p, EffectController.EffectId.PlayingWater, 1, -1, BuffStackType.StackValue);
    }
}
