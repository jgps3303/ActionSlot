using UnityEngine;

public class MakingArrow : CardData
{
    public MakingArrow()
    {
        cardName = "MakingArrow";
        cardDisplayName = "箭矢製作";
        cardDiscription = "[前奏：獲得1臨時行動槽]下回合額外抽取2張行動卡";
        cardClass = CardClass.BARD;
        cardTarget = CardTarget.SELF;
        cardType = CardType.SKILL;
        cardRarity = CardRarity.NORMAL;

        cost = 2;
    }

    public override void InitialEffect(PlayerData p, EnemyManager e = null)
    {
        if (hasAppliedInitialEffect) return;
        if (p == null || p.actionBarManager == null) return;

        p.actionBarManager.turnExtraSlot += 1;
        hasAppliedInitialEffect = true;
    }

    public override void ResetInitialEffect(PlayerData p, EnemyManager e = null)
    {
        if (!hasAppliedInitialEffect) return;
        if (p == null || p.actionBarManager == null) return;

        p.actionBarManager.turnExtraSlot = Mathf.Max(0, p.actionBarManager.turnExtraSlot - 1);
        hasAppliedInitialEffect = false;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        base.Use(p, e);
        p.TurnAddCard(2);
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
