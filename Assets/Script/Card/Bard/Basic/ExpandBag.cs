using UnityEngine;

public class ExpandBag : CardData
{
    public ExpandBag()
    {
        cardName = "ExpandBag";
        cardDisplayName = "箭袋擴張";
        cardDiscription = "行動槽增加1";
        cardClass = CardClass.BARD;
        cardTarget = CardTarget.SELF;
        cardType = CardType.POWER;
        cardRarity = CardRarity.RARE;
        cost = 2;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        if (p == null) return;
        p.actionBarManager.ExtraSlot += 1;
    }

    public override void Upgrade()
    {
        base.Upgrade();
        UpgradeBaseCost(1);
    }

    public override void TempUpgrade()
    {
        base.TempUpgrade();
        UpgradeBaseCost(1);
    }
}
