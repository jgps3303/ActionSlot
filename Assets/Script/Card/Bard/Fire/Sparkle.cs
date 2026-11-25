using UnityEngine;

public class Sparkle : CardData
{
    public Sparkle()
    {
        cardName = "Sparkle";
        cardClass = CardClass.BARD;


    }

    public override void ApplyPositionEffect(PlayerData p, bool isFirstPosition, int position)
    {
        isPrelude = isFirstPosition;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        if (isPrelude && p != null && p.DM != null)
        {
            CardData copy = CardFactory.CreateCard(cardName);
            if (upgraded) copy.Upgrade();
            if (tempUpgraded) copy.TempUpgrade();

            p.DM.QueueCreateCardToHandNextTurn(copy);
        }

        base.Use(p, e);
        if (e != null)
        {
            AddEffect(e, EffectController.EffectId.Burn, 1, -1, BuffStackType.StackValue);
        }
    }
}
