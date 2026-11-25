using UnityEngine;

public class WindBomb : CardData
{
    public WindBomb()
    {
        cardName = "WindBomb";
        cardClass = CardClass.BARD;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        int bonus = isFinale ? baseMagicNumber : 0;


        var enemies = CardAction.EnemySelector.GetAllEnemies();
        for (int i = 0; i < enemies.Count; i++)
        {
            var em = enemies[i];
            if (em == null) continue;

            if (p != null && p.FireEnchant)
                AddEffect(em, EffectController.EffectId.Burn, 1, -1, BuffStackType.StackValue);

            for (int t = 0; t < baseAttackTime; t++)
                em.TakeDamage(Combat.Outgoing(p, baseDamage + bonus));
        }
    }
}
