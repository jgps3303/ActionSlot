using UnityEngine;

public class PrairieFire : CardData
{
    public PrairieFire()
    {
        cardName = "PrairieFire";
        cardClass = CardClass.BARD;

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
                AddEffect(em, EffectController.EffectId.Burn, baseMagicNumber2, -1, BuffStackType.StackValue);
            }
        }

        int bonus = isFinale ? baseMagicNumber : 0;
        var all = CardAction.EnemySelector.GetAllEnemies();
        for (int k = 0; k < all.Count; k++)
        {
            var em = all[k];
            if (em == null) continue;

            for (int t = 0; t < baseAttackTime; t++)
                em.TakeDamage(Combat.Outgoing(p, baseDamage + bonus));   // 吃力量/虛弱（原本沒吃）
        }
    }
}
