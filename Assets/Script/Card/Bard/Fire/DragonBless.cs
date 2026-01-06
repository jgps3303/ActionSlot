using UnityEngine;

public class DragonBless : CardData
{
    public DragonBless()
    {
        cardName = "DragonBless";
        cardDisplayName = "龍之加護";
        cardDiscription = "[消耗]下回合額外抽取1張行動卡並獲得3臨時力量且使下次行動提前10%";
        cardClass = CardClass.BARD;
        cardTarget = CardTarget.SELF;
        cardType = CardType.SKILL;
        cardRarity = CardRarity.EPIC;
        cost = 1;

        actionType = ActionType.CONSUMABLE;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        p.TurnAddCard(1);
        AddEffect(p, EffectController.EffectId.Strength, 3, 1, BuffStackType.StackValue);
        p.AdjustTimeLine(10f, true);
    }

    public override void Upgrade()
    {
        base.Upgrade();
        UpgradeBaseCost(0);
    }

    public override void TempUpgrade()
    {
        base.TempUpgrade();
        UpgradeBaseCost(0);
    }
}
