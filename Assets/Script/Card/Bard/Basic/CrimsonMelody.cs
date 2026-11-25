using UnityEngine;

public class CrimsonMelody : CardData
{
    public CrimsonMelody()
    {
        cardName = "CrimsonMelody";
        cardClass = CardClass.BARD;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        if (p != null && p.actionBarManager != null)
        {
            p.actionBarManager.ExtraSlot += 1;
        }
        AddEffect(p, EffectController.EffectId.Strength, 2, -1, BuffStackType.StackValue);
    }
}
