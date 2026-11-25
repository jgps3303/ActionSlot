using UnityEngine;

public class DirectAttack : CardData
{
    private static int Count = 0;

    public DirectAttack()
    {
        cardName = "DirectAttack";
        cardClass = CardClass.BARD;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        int bonusDamage = Count * 3;
        int totalDamage = baseDamage + bonusDamage;
        e.TakeDamage(Combat.Outgoing(p, totalDamage), p.gameObject);
    }
}
