using UnityEngine;

public class Campfire : CardData
{
    public Campfire()
    {
        cardName = "Campfire";
        cardDisplayName = "營火堆";
        cardDiscription = "[消耗][前奏：下回合額外抽取1張行動卡]回復8點生命";
        cardClass = CardClass.BARD;
        cardTarget = CardTarget.SELF;
        cardType = CardType.SKILL;
        cardRarity = CardRarity.NORMAL;
        cost = 2;

        actionType = ActionType.CONSUMABLE;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        base.Use(p, e);
        p.health.Heal(8);
    }

    public override void InitialEffect(PlayerData p, EnemyManager e = null)
    {
        if (hasAppliedInitialEffect) return;
        if (p == null) return;

        p.TurnAddCard(1);
        hasAppliedInitialEffect = true;
    }

    public override void ResetInitialEffect(PlayerData p, EnemyManager e = null)
    {
        if (!hasAppliedInitialEffect) return;
        if (p == null) return;

        p.TurnAddCard(-1);
        hasAppliedInitialEffect = false;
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
