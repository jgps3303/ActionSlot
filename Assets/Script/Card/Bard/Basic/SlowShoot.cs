using UnityEngine;

public class SlowShoot : CardData
{
    public SlowShoot()
    {
        cardName = "SlowShoot";
        cardClass = CardClass.BARD;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        base.Use(p, e);
        AddEffect(e,EffectController.EffectId.Speed, -baseMagicNumber, 1);
    }
}