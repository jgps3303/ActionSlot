using UnityEngine;

public class Ignite : CardData
{
    public Ignite()
    {
        cardName = "Ignite";
        cardClass = CardClass.BARD;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        var enemies = CardAction.EnemySelector.GetAllEnemies();
        for (int i = 0; i < enemies.Count; i++)
        {
            var enemy = enemies[i];
            AddEffect(enemy, EffectController.EffectId.Ignite, 1, -1, BuffStackType.StackValue);
        }
    }
}
