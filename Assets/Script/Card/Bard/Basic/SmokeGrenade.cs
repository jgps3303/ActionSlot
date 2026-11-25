using UnityEngine;

public class SmokeGrenade : CardData
{

    public SmokeGrenade()
    {
        cardName = "SmokeGrenade";
        cardClass = CardClass.BARD;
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
                enemy.AdjustTimeLine(baseAdvance, false);
            }
        }

        p.AdjustTimeLine(baseAdvance2, true);
    }
}
