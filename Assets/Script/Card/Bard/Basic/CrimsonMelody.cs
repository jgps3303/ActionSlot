using UnityEngine;

public class CrimsonMelody : CardData
{
    public CrimsonMelody()
    {
        cardName = "CrimsonMelody";
        cardDisplayName = "赤色旋律";
        cardDiscription = "獲得1行動槽，獲得2力量";
        cardClass = CardClass.BARD;
        cardTarget = CardTarget.SELF;
        cardType = CardType.POWER;
        cardRarity = CardRarity.EPIC;
        cost = 2;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        if (p != null && p.actionBarManager != null)
        {
            p.actionBarManager.ExtraSlot += 1;
        }
        AddEffect(p, EffectController.EffectId.Strength, 2, -1, BuffStackType.StackValue);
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
