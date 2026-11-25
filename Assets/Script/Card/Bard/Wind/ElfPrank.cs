using UnityEngine;

public class ElfPrank : CardData
{
    public ElfPrank()
    {
        cardName = "ElfPrank";
        cardClass = CardClass.BARD;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        if (p == null) return;

        var enemies = CardAction.EnemySelector.GetAllEnemies();
        if (enemies == null || enemies.Count == 0) return;

        for (int i = 0; i < enemies.Count; i++)
        {
            var enemy = enemies[i];
            if (enemy == null) continue;
            AddEffect(enemy, EffectController.EffectId.Weak, 2, 2, BuffStackType.ExtendDuration);
            enemy.AdjustTimeLine(baseAdvance, false);
        }
    }
}
