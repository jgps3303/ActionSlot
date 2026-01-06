using UnityEngine;

public class SmokeGrenade : CardData
{
    private float enemyDelay = 10f;
    private float selfAdvance = 10f;

    public SmokeGrenade()
    {
        cardName = "SmokeGrenade";
        cardDisplayName = "煙霧彈";
        cardDiscription = "推遲所有敵人行動10%，自身下次行動提前10%";
        cardClass = CardClass.BARD;
        cardTarget = CardTarget.ALL_ENEMY;
        cardType = CardType.SKILL;
        cardRarity = CardRarity.RARE;
        cost = 2;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        var enemies = CardAction.EnemySelector.GetAllEnemies();
        if (enemies != null && enemies.Count > 0)
        {
            for (int i = 0; i < enemies.Count; i++)
            {
                var enemy = enemies[i];
                if (enemy == null) continue;
                enemy.AdjustTimeLine(enemyDelay, false);
            }
        }

        p.AdjustTimeLine(selfAdvance, true);
    }

    public override void Upgrade()
    {
        base.Upgrade();
        UpgradeBaseCost(1);
    }

    public override void TempUpgrade()
    {
        base.TempUpgrade();
        UpgradeBaseCost(1);
    }
}
