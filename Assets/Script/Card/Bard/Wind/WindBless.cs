using UnityEngine;

public class WindBless : CardData
{
    public WindBless()
    {
        cardName = "WindBless";
        cardDisplayName = "風之加護";
        cardDiscription = "[消耗]下回合獲得1臨時行動槽，並額外抽取3張行動卡";
        cardClass = CardClass.BARD;
        cardTarget = CardTarget.SELF;
        cardType = CardType.SKILL;
        cardRarity = CardRarity.EPIC;
        cost = 2;

        actionType = ActionType.CONSUMABLE;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        base.Use(p, e);

        if (p != null && p.actionBarManager != null)
            AddEffect(p, EffectController.EffectId.NextTurnSlot, 1, -1, BuffStackType.StackValue);

        if (p != null && p.DM != null)
            p.DM.extraTurnDraw += 3;
    }

    public override void Upgrade()
    {
        base.Upgrade();
        UpgradeBaseCost(1); // upgrade -1 => cost 1
    }

    public override void TempUpgrade()
    {
        base.TempUpgrade();
        UpgradeBaseCost(1);
    }
}
