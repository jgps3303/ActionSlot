using UnityEngine;

public class PrairieFire : CardData
{
    public PrairieFire()
    {
        cardName = "PrairieFire";
        cardDisplayName = "燎原";
        cardDiscription = "[前奏：給予所有敵人2層灼傷][終曲：造成傷害提高5點]對所有敵人造成6點傷害";
        cardClass = CardClass.BARD;
        cardTarget = CardTarget.ALL_ENEMY;
        cardType = CardType.ATTACK;
        cardRarity = CardRarity.NORMAL;

        cost = 1;
        baseDamage = 6;
        baseAttackTime = 1;
    }

    public override void ApplyPositionEffect(PlayerData p, bool isFirstPosition, int position)
    {
        isPrelude = isFirstPosition;
    }
    public override void Use(PlayerData p, EnemyManager e)
    {
        if (isPrelude)
        {
            var enemies = CardAction.EnemySelector.GetAllEnemies();
            for (int i = 0; i < enemies.Count; i++)
            {
                var em = enemies[i];
                if (em == null) continue;
                AddEffect(em, EffectController.EffectId.Burn, 2, -1, BuffStackType.StackValue);
            }
        }

        int bonus = isFinale ? 5 : 0;
        var all = CardAction.EnemySelector.GetAllEnemies();
        for (int k = 0; k < all.Count; k++)
        {
            var em = all[k];
            if (em == null) continue;

            for (int t = 0; t < baseAttackTime; t++)
                em.TakeDamage(baseDamage + bonus);
        }
    }

    public override void Upgrade()
    {
        base.Upgrade();
        // 你表格是 -1 => 通常是減費用
        UpgradeBaseCost(0);
    }

    public override void TempUpgrade()
    {
        base.TempUpgrade();
        UpgradeBaseCost(0);
    }
}
