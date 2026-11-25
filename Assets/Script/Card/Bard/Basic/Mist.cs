using UnityEngine;

public class Mist : CardData
{
    public Mist()
    {
        cardName = "Mist";
        cardClass = CardClass.BARD;

    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        base.Use(p, e);
    }

    public override void ApplyPositionEffect(PlayerData p, bool isFirstPosition, int position)
    {
        int Muli = upgraded || tempUpgraded ? 3 : 2;
        int extraGuard = position * Muli;
        if (extraGuard > 0)
            p.GainGuard(extraGuard);
    }   
}
