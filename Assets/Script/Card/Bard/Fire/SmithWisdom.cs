using UnityEngine;

public class SmithWisdom : CardData
{
    public SmithWisdom()
    {
        cardName = "SmithWisdom";
        cardDisplayName = "工匠的智慧";
        cardDiscription = "下回合獲得1臨時行動槽並額外抽取1張行動卡";
        UpgradeDiscription = "升級後獲得[前奏：本回合下1張行動卡佔用格數-1]";
        cardClass = CardClass.BARD;
        cardTarget = CardTarget.SELF;
        cardType = CardType.SKILL;
        cardRarity = CardRarity.RARE;
        cost = 1;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        base.Use(p, e);

        p?.TurnAddCard(1);
        AddEffect(p, EffectController.EffectId.NextTurnSlot, 1, 1, BuffStackType.StackValue);
    }

    public override void InitialEffect(PlayerData p, EnemyManager e = null)
    {
        if (hasAppliedInitialEffect) return;
        if (!upgraded && !tempUpgraded) return;
        if (p == null || p.actionBarManager == null) return;

        p.actionBarManager.turnExtraSlot += 1;
        hasAppliedInitialEffect = true;
    }

    public override void ResetInitialEffect(PlayerData p, EnemyManager e = null)
    {
        if (!hasAppliedInitialEffect) return;
        if (!upgraded && !tempUpgraded) return;
        if (p == null || p.actionBarManager == null) return;

        p.actionBarManager.turnExtraSlot -= 1;
        hasAppliedInitialEffect = false;
    }

    public override void Upgrade()
    {
        base.Upgrade();
    }

    public override void TempUpgrade()
    {
        base.TempUpgrade();
    }
}
