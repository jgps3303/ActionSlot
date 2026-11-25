using UnityEngine;

public class Puddle : CardData
{

    public Puddle()
    {
        cardName = "Puddle";
        cardClass = CardClass.BARD;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        var enemies = CardAction.EnemySelector.GetAllEnemies();
        if (enemies == null || enemies.Count == 0) return;

        for (int i = 0; i < enemies.Count; i++)
        {
            var enemy = enemies[i];
            if (enemy == null) continue;

            AddEffect(enemy, EffectController.EffectId.Weak, baseMagicNumber, baseMagicNumber, BuffStackType.ExtendDuration);
            enemy.AdjustTimeLine(baseAdvance, false);
        }
    }
}
