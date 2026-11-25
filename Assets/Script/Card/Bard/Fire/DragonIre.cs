using UnityEngine;

public class DragonIre : CardData
{
    public DragonIre()
    {
        cardName = "DragonIre";
        cardClass = CardClass.BARD;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        if (p == null) return;

        var enemies = CardAction.EnemySelector.GetAllEnemies();
        for (int i = 0; i < enemies.Count; i++)
        {
            var enemy = enemies[i];
            if (enemy == null) continue;
            AddEffect(enemy, EffectController.EffectId.Fragile, 1, 1, BuffStackType.ExtendDuration);
            AddEffect(enemy, EffectController.EffectId.Weak, 1, 1, BuffStackType.ExtendDuration);
        }
    }
}
