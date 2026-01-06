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

    public override void Use(PlayerData p, EnemyManager _ignored = null)
    {
        List<EnemyManager> enemies = CardAction.EnemySelector.GetAllEnemies();
        if (enemies == null || enemies.Count == 0) return;
        int enemyCount = enemies.Count;
        int strengthBonus = 0;
        var pEc = p.GetComponent<EffectController>();
        if (pEc != null)
            strengthBonus = Mathf.RoundToInt(pEc.Total(EffectController.EffectId.Strength));

        for (int i = 0; i < enemyCount; i++)
        {
            foreach (var enemy in enemies)
            {
                if (enemy == null) continue;

                int totalDamage = baseDamage + strengthBonus;
                enemy.TakeDamage(totalDamage);
                if (p.FireEnchant)
                {
                    AddEffect(enemy, EffectController.EffectId.Burn, 1f, 1, BuffStackType.StackValue);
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
