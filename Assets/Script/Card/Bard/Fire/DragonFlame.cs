using UnityEngine;

public class DragonFlame : CardData
{
    public DragonFlame()
    {
        cardName = "DragonFlame";
        cardClass = CardClass.BARD;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        base.Use(p, e);
        if (e == null) return;
        var ec = e.GetComponent<EffectController>();
        if (ec == null) return;
        int burn = Mathf.FloorToInt(ec.Total(EffectController.EffectId.Burn));
        if (burn <= 0) return;
        int burnDamage = Mathf.Min(burn, baseMagicNumber);
        Health health = e.GetComponent<Health>();
        health.TakeDotDamage(burnDamage);
    }
}
