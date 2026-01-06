using UnityEngine;

public class WaterEnchant : CardData
{
    private float nextActionAdvance = 20f;

    public WaterEnchant()
    {
        cardName = "WaterEnchant";
        cardDisplayName = "箭矢附魔-水";
        cardDiscription = "[前奏：獲得1臨時行動槽]下回合獲得1臨時行動槽，下次行動提前20%";
        cardClass = CardClass.BARD;
        cardTarget = CardTarget.SELF;
        cardType = CardType.SKILL;
        cardRarity = CardRarity.RARE;
        cost = 0;

        baseMagicNumber = 1; // 下回合獲得的行動槽數量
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

        p.actionBarManager.turnExtraSlot -= 1;
        hasAppliedInitialEffect = false;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        base.Use(p, e);

        if (p == null) return;
        AddEffect(p, EffectController.EffectId.NextTurnSlot, baseMagicNumber, 1, BuffStackType.StackValue);
        p.AdjustTimeLine(nextActionAdvance, true);
    }

    public override void Upgrade()
    {
        base.Upgrade();
        UpgradeMagicNumber(1);
    }

    public override void TempUpgrade()
    {
        base.TempUpgrade();
        UpgradeMagicNumber(1);
    }
}
