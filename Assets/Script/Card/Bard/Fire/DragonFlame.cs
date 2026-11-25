using UnityEngine;

public class DragonFlame : CardData
{
    public DragonFlame()
    {
        cardName = "DragonFlame";
        cardDisplayName = "龍焰";
        cardDiscription = "造成8點傷害，觸發最多5層灼傷";
        cardClass = CardClass.BARD;
        cardTarget = CardTarget.ENEMY;
        cardType = CardType.ATTACK;
        cardRarity = CardRarity.RARE;
        cost = 1;
        baseDamage = 8;
        baseAttackTime = 1;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        base.Use(p, e);
        var ec = e.GetComponent<EffectController>();
        if (ec == null) return;
        int burn = Mathf.FloorToInt(ec.Total(EffectController.EffectId.Burn));
        if (burn <= 0) return;
        int burnDamage = Mathf.Min(burn, 5);
        Health health = e.GetComponent<Health>();
        health.TakeDotDamage(burnDamage);
    }

    public override void Upgrade()
    {
        base.Upgrade();
        UpgradeDamage(5);
    }

    public override void TempUpgrade()
    {
        base.TempUpgrade();
        UpgradeDamage(5);
    }
}
