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
            p.actionBarManager.ExtraSlot += baseMagicNumber2;
        }
        AddEffect(p, EffectController.EffectId.Strength, baseMagicNumber, -1, BuffStackType.StackValue);
    }
}
