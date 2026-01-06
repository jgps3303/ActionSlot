using UnityEngine;

public class ElfPrank : CardData
{
    private float delay = 10f;
    public ElfPrank()
    {
        cardName = "ElfPrank";
        cardDisplayName = "惡作劇";
        cardDiscription = "給予所有敵人2層虛弱，推遲行動10%";
        cardClass = CardClass.BARD;
        cardTarget = CardTarget.ALL_ENEMY;
        cardType = CardType.SKILL;
        cardRarity = CardRarity.RARE;
        cost = 2;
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
            enemy.AdjustTimeLine(delay, false);
        }
    }

    public override void Upgrade()
    {
        base.Upgrade();
        delay = 20f;
        cardDiscription = "給予所有敵人2層虛弱，推遲行動20%";
    }

    public override void TempUpgrade()
    {
        base.TempUpgrade();
        delay = 20f;
        cardDiscription = "給予所有敵人2層虛弱，推遲行動20%";
    }
}
