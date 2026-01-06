using UnityEngine;

public class Aiming : CardData
{
    public Aiming()
    {
        cardName = "Aiming";
        cardDisplayName = "瞄準";
        cardDiscription = "給予2層易傷";
        UpgradeDiscription = "[前奏：獲得1臨時力量]";
        cardClass = CardClass.BARD;
        cardTarget = CardTarget.ENEMY;
        cardType = CardType.SKILL;
        cardRarity = CardRarity.NORMAL;
        cost = 0;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        base.Use(p, e);

        // 給予 2 層 Fragile，持續 2 回合
        AddEffect(e, EffectController.EffectId.Fragile, 2, 2, BuffStackType.ExtendDuration);
    }

    public override void InitialEffect(PlayerData p, EnemyManager e = null)
    {
        if (upgraded || tempUpgraded)
        {
            AddEffect(p, EffectController.EffectId.Strength, 1, -1, BuffStackType.StackValue);
            hasAppliedInitialEffect = true;
        }
    }

    public override void ResetInitialEffect(PlayerData p, EnemyManager e = null)
    {
        if (upgraded || tempUpgraded)
        {
            if (hasAppliedInitialEffect)
            {
                // 用 -1 抵掉前奏的 +1
                AddEffect(p, EffectController.EffectId.Strength, -1, -1, BuffStackType.StackValue);
                hasAppliedInitialEffect = false;
            }
        }
    }
}
