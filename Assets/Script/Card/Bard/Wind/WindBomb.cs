using UnityEngine;

public class WindBomb : CardData
{
    public WindBomb()
    {
        cardName = "WindBomb";
        cardDisplayName = "風彈";
        cardDiscription = "[終曲：造成傷害提高5點]對所有敵人造成5點傷害";
        cardClass = CardClass.BARD;
        cardTarget = CardTarget.ALL_ENEMY;
        cardType = CardType.ATTACK;
        cardRarity = CardRarity.NORMAL;
        cost = 2;
        baseDamage = 5;
        baseAttackTime = 1;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        int bonus = isFinale ? 5 : 0;

        int strengthBonus = 0;
        var pec = p != null ? p.GetComponent<EffectController>() : null;
        if (pec != null)
            strengthBonus = Mathf.RoundToInt(pec.Total(EffectController.EffectId.Strength));

        var enemies = CardAction.EnemySelector.GetAllEnemies();
        for (int i = 0; i < enemies.Count; i++)
        {
            var em = enemies[i];
            if (em == null) continue;

            if (p != null && p.FireEnchant)
                AddEffect(em, EffectController.EffectId.Burn, 1, -1, BuffStackType.StackValue);

            for (int t = 0; t < baseAttackTime; t++)
                em.TakeDamage(baseDamage + bonus + strengthBonus);
        }
    }

    public override void Upgrade()
    {
        base.Upgrade();
        UpgradeBaseCost(1); // upgrade -1 => cost 1
    }

    public override void TempUpgrade()
    {
        base.TempUpgrade();
        UpgradeBaseCost(1);
    }
}
