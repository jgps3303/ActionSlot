using System.Collections.Generic;
using UnityEngine;

public class BouncingArrow : CardData
{
    public BouncingArrow()
    {
        cardName = "BouncingArrow";
        cardDisplayName = "彈跳箭矢";
        cardDiscription = "每有1個敵人就所有敵人造成4點傷害1次";
        cardClass = CardClass.BARD;
        cardTarget = CardTarget.ALL_ENEMY;
        cardType = CardType.ATTACK;
        cardRarity = CardRarity.RARE;
        cost = 1;
        baseDamage = 4;
    }

    public override void Use(PlayerData p, EnemyData e)
    {
        List<EnemyManager> enemies = CardAction.EnemySelector.GetAllEnemies();
        if (enemies == null || enemies.Count == 0)
            return;

        int enemyCount = enemies.Count;

        for (int i = 0; i < enemyCount; i++)
        {
            foreach (var enemy in enemies)
            {
                if (enemy == null || enemy.enemyData == null) continue;

                int totalDamage = baseDamage;
                if (p.Effects.ContainsKey("Strength"))
                {
                    totalDamage += (int)p.GetEffectTotal("Strength");
                }

                enemy.enemyData.TakeDamage(totalDamage);

                if (p.FireEnchant)
                {
                    enemy.enemyData.ApplyEffect("Burn", 1, 1, BuffStackType.StackValue);
                }
            }
        }
    }

    public override void Upgrade()
    {
        base.Upgrade();
        UpgradeDamage(2);
    }

    public override void TempUpgrade()
    {
        base.TempUpgrade();
        UpgradeDamage(2);
    }
}
