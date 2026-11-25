using UnityEngine;

public class SongPreparing : CardData
{
    public SongPreparing()
    {
        cardName = "SongPreparing";
        cardClass = CardClass.BARD;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        base.Use(p, e);
        AddEffect(p, EffectController.EffectId.SongPreparing, 1, 1, BuffStackType.StackValue);
    }
}
