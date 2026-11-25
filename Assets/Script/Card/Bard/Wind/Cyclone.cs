using UnityEngine;

public class Cyclone : CardData
{
    public Cyclone()
    {
        cardName = "Cyclone";
        cardClass = CardClass.BARD;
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
        int bonus = isFinale ? baseMagicNumber : 0;
        var enemies = CardAction.EnemySelector.GetAllEnemies();
        for (int k = 0; k < enemies.Count; k++)
        {
            var enemy = enemies[k];
            if (enemy == null) continue;

            for (int t = 0; t < baseAttackTime; t++)
            {
                enemy.TakeDamage(Combat.Outgoing(p, baseDamage + bonus));   // 吃力量/虛弱（原本沒吃）
            }
        }
    }
}
