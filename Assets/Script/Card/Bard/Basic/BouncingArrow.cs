using System.Collections.Generic;
using UnityEngine;

public class BouncingArrow : CardData
{
    public BouncingArrow()
    {
        cardName = "BouncingArrow";
        cardClass = CardClass.BARD;
    }

    public override void Use(PlayerData p, EnemyManager _ignored = null)
    {
        List<EnemyManager> enemies = CardAction.EnemySelector.GetAllEnemies();
        if (enemies == null || enemies.Count == 0) return;
        int enemyCount = enemies.Count;

        for (int i = 0; i < enemyCount; i++)
        {
            foreach (var enemy in enemies)
            {
                if (enemy == null) continue;

                int totalDamage = Combat.Outgoing(p, baseDamage);
                enemy.TakeDamage(totalDamage);
                if (p.FireEnchant)
                {
                    AddEffect(enemy, EffectController.EffectId.Burn, 1f, 1, BuffStackType.StackValue);
                }
            }
        }
    }
}
