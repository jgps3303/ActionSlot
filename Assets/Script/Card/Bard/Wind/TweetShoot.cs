using UnityEngine;

public class TweetShoot : CardData
{
    public TweetShoot()
    {
        cardName = "TweetShoot";
        cardClass = CardClass.BARD;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        base.Use(p, e);
        AddEffect(e, EffectController.EffectId.Strength, -3, 1, BuffStackType.StackValue);
    }
}
