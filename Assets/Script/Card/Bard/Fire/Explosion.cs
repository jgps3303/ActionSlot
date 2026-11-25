using UnityEngine;

public class Explosion : CardData
{
    public Explosion()
    {
        cardName = "Explosion";
        cardClass = CardClass.BARD;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        if (p == null) return;

        var hp = p.GetComponent<Health>();
        if (hp != null)
            hp.TakeDamage(baseMagicNumber);
        base.Use(p, e);
    }
}
