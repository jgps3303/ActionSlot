using UnityEngine;

public class Volcano : CardData
{
    public Volcano()
    {
        cardName = "Volcano";
        cardDisplayName = "火山噴發";
        cardDiscription = "[前奏：獲得1臨時行動槽]對所有敵人造成10傷害，觸發全部的灼傷";
        cardClass = CardClass.BARD;
        cardTarget = CardTarget.ALL_ENEMY;
        cardType = CardType.ATTACK;
        cardRarity = CardRarity.EPIC;
        cost = 1;
        baseDamage = 10;
        baseAttackTime = 1;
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
        TriggerAllBurn();
    }

    private void TriggerAllBurn()
    {
        var enemies = CardAction.EnemySelector.GetAllEnemies();
        for (int i = 0; i < enemies.Count; i++)
        {
            var em = enemies[i];
            if (em == null || em.enemyData == null) continue;
            em.enemyData.ApplyBurn(em.gameObject);
        }
    }

    public override void Upgrade()
    {
        base.Upgrade();
        UpgradeDamage(5);
    }

    public override void TempUpgrade()
    {
        base.TempUpgrade();
        UpgradeDamage(5);
    }
}
