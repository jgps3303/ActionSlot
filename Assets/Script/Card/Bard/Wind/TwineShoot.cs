using UnityEngine;

public class TwineShoot : CardData
{
    public TwineShoot()
    {
        cardName = "TwineShoot";
        cardClass = CardClass.BARD;
    }
    public override void Use(PlayerData p, EnemyManager e)
    {
        base.Use(p, e);
        AddEffect(e,EffectController.EffectId.Speed, -5, 1);
        e.AdjustTimeLine(-15f, false);
        Debug.Log("TwineShot");
    }
}
