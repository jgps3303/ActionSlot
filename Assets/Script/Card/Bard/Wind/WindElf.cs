using UnityEngine;

public class WindElf : CardData
{
    public WindElf()
    {
        cardName = "WindElf";
        cardClass = CardClass.BARD;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        base.Use(p, e);

        if (p == null) return;

        AddEffect(p, EffectController.EffectId.Speed, baseMagicNumber, 1, BuffStackType.StackValue);
        p.AdjustTimeLine(baseAdvance, true);
    }
}
