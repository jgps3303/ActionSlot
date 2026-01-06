using UnityEngine;

public class Perfection : CardData
{
    public Perfection()
    {
        cardName = "Perfection";
        cardDisplayName = "登峰造極";
        cardDiscription = "這場戰鬥中所有行動卡費用-1";
        cardClass = CardClass.BARD;
        cardTarget = CardTarget.SELF;
        cardType = CardType.SKILL;
        cardRarity = CardRarity.EPIC;
        cost = 3;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        base.Use(p, e);

        // 這場戰鬥永久：cost -1
        AddEffect(p, EffectController.EffectId.CostDown, 1f, -1, BuffStackType.StackValue);
    }

    public override void Upgrade()
    {
        base.Upgrade();
        // 你的規則：-1 大概率是減費
        UpgradeBaseCost(2);
    }

    public override void TempUpgrade()
    {
        base.TempUpgrade();
        UpgradeBaseCost(2);
    }
}
