using UnityEngine;

public class SandCastle : CardData
{
    public SandCastle()
    {
        cardName = "SandCastle";
        cardClass = CardClass.BARD;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        base.Use(p, e);
        AddEffect(p, EffectController.EffectId.SandCastle, 1, -1, BuffStackType.StackValue);
    }
}
