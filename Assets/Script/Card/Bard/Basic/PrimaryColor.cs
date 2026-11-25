using UnityEngine;

public class PrimaryColor : CardData
{
    public PrimaryColor()
    {
        cardName = "PrimaryColor";
        cardClass = CardClass.BARD;
    }
    public override void Use(PlayerData p, EnemyManager e)
    {
        base.Use(p, e);
        AddEffect(p, EffectController.EffectId.PrimaryColor, 1f, -1);
    }
}
