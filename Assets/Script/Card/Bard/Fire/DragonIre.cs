using UnityEngine;

public class DragonIre : CardData
{
    public DragonIre()
    {
        cardName = "DragonIre";
        cardDisplayName = "龍之怒";
        cardDiscription = "給予所有敵人1層易傷，1層虛弱";
        cardClass = CardClass.BARD;
        cardTarget = CardTarget.ALL_ENEMY;
        cardType = CardType.SKILL;
        cardRarity = CardRarity.RARE;
        cost = 1;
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

    public override void Upgrade()
    {
        base.Upgrade();
        UpgradeBaseCost(0);
    }

    public override void TempUpgrade()
    {
        base.TempUpgrade();
        UpgradeBaseCost(0);
    }
}
