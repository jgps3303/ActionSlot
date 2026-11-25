using UnityEngine;

public class ExpandBag : CardData
{
    public ExpandBag()
    {
        cardName = "ExpandBag";
        cardClass = CardClass.BARD;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        if (p == null) return;
        p.actionBarManager.ExtraSlot += 1;
    }
}
