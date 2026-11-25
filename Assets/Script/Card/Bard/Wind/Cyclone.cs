using UnityEngine;

public class Cyclone : CardData
{
    public Cyclone()
    {
        cardName = "Cyclone";
        cardDisplayName = "氣旋";
        cardDiscription = "[前奏：獲得1臨時行動槽][終曲：此行動卡傷害+2]對所有敵人造成3點傷害4次";
        cardClass = CardClass.BARD;
        cardTarget = CardTarget.ALL_ENEMY;
        cardType = CardType.ATTACK;
        cardRarity = CardRarity.EPIC;
        cost = 2;
        baseDamage = 3;
        baseAttackTime = 4;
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
        int bonus = isFinale ? 2 : 0;
        var enemies = CardAction.EnemySelector.GetAllEnemies();
        for (int k = 0; k < enemies.Count; k++)
        {
            var enemy = enemies[k];
            if (enemy == null) continue;

            for (int t = 0; t < baseAttackTime; t++)
            {
                enemy.TakeDamage(baseDamage + bonus);
            }
        }
    }

    public override void Upgrade()
    {
        base.Upgrade();
        UpgradeDamage(1);
    }

    public override void TempUpgrade()
    {
        base.TempUpgrade();
        UpgradeDamage(1);
    }
}
