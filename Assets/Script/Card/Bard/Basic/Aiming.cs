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

    public override void Use(PlayerData p, EnemyData e)
    {
        base.Use(p, e);
        e.ApplyEffect("Fragile", 2, 2, BuffStackType.StackValue);
    }

    public override void Upgrade()
    {
        base.Upgrade();
    }

    public override void TempUpgrade()
    {
        base.TempUpgrade();
    }
    public override void InitialEffect(PlayerData p, EnemyData e = null)
    {
        if (upgraded == true || tempUpgraded == true)
        {
            p.ApplyEffect("Strength", 1, -1, BuffStackType.StackValue);
            hasAppliedInitialEffect = true;
        }
    }
    public override void ResetInitialEffect(PlayerData p, EnemyData e = null)
    {
        if (upgraded == true || tempUpgraded == true)
        {
            if (hasAppliedInitialEffect)
            {
                p.ApplyEffect("Strength", -1, -1, BuffStackType.StackValue);
                hasAppliedInitialEffect = false;
            }
        }
    }
}
