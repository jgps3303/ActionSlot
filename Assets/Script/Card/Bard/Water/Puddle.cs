using UnityEngine;

public class Puddle : CardData
{
    private float delay = 10f;
    private int effect = 1;

    public Puddle()
    {
        cardName = "Puddle";
        cardDisplayName = "水窪";
        cardDiscription = "給予所有敵人"+effect+"層虛弱，推遲行動10%";
        cardClass = CardClass.BARD;
        cardTarget = CardTarget.ALL_ENEMY;
        cardType = CardType.SKILL;
        cardRarity = CardRarity.NORMAL;
        cost = 1;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        var enemies = CardAction.EnemySelector.GetAllEnemies();
        if (enemies == null || enemies.Count == 0) return;

        for (int i = 0; i < enemies.Count; i++)
        {
            var enemy = enemies[i];
            if (enemy == null) continue;

            AddEffect(enemy, EffectController.EffectId.Weak, effect, effect, BuffStackType.ExtendDuration);
            enemy.AdjustTimeLine(delay, false);
        }
    }

    public override void Upgrade()
    {
        base.Upgrade();
        effect = 2;
    }

    public override void TempUpgrade()
    {
        base.TempUpgrade();
        effect = 2;
    }

}
