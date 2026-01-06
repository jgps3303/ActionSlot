using UnityEngine;

public class PreparingShoot : CardData
{
    public PreparingShoot()
    {
        cardName = "PreparingShoot";
        cardDisplayName = "預備射擊";
        cardDiscription = "[前奏：獲得1臨時力量]造成5點傷害";
        cardClass = CardClass.BARD;
        cardTarget = CardTarget.ENEMY;
        cardType = CardType.ATTACK;
        cardRarity = CardRarity.NORMAL;

        cost = 1;
        baseDamage = 5;
        baseAttackTime = 1;
    }

    public override void ApplyPositionEffect(PlayerData p, bool isFirstPosition, int position)
    {
        // 只有第一張才算前奏
        isPrelude = isFirstPosition;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        // 前奏：執行階段才加 buff（避免 UI 點選/取消一直閃）
        if (isPrelude)
            AddEffect(p, EffectController.EffectId.Strength, 1f, 1, BuffStackType.StackValue); // 臨時=1回合

        base.Use(p, e);
    }

    public override void Upgrade()
    {
        base.Upgrade();
        UpgradeDamage(2); // 你說規則：數字通常是加傷害
    }

    public override void TempUpgrade()
    {
        base.TempUpgrade();
        UpgradeDamage(2);
    }
}
