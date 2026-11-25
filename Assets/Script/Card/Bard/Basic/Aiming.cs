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
        // 前奏（升級後）：獲得1臨時力量
        if (isPrelude && (upgraded || tempUpgraded))
            AddEffect(p, EffectController.EffectId.Strength, 1, 1);
        base.Use(p, e);
        AddEffect(e, EffectController.EffectId.Fragile, 2, 2, BuffStackType.ExtendDuration);
    }

}
