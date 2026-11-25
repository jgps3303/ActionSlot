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
        if (e == null) return;
        int totalDamage = baseDamage + Count * baseMagicNumber;
        e.TakeDamage(Combat.Outgoing(p, totalDamage), p.gameObject);
        Count++;   // 本場戰鬥使用次數（原本從未遞增，加成永遠是 0）
    }
}
