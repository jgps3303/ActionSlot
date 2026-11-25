using UnityEngine;

public class FireShoot : CardData
{
    public FireShoot()
    {
        cardName = "FireShoot";
        cardDisplayName = "火焰射擊";
        cardDiscription = "造成7點傷害，給予目標3層灼傷";
        cardClass = CardClass.BARD;
        cardTarget = CardTarget.ENEMY;
        cardType = CardType.ATTACK;
        cardRarity = CardRarity.BASIC;
        cost = 1;
        baseDamage = 7;
        baseAttackTime = 1;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        base.Use(p, e);

        if (e == null) return;

        var ec = e.GetComponent<EffectController>();
        if (ec != null)
            ec.Apply(EffectController.EffectId.Burn, 3, -1, BuffStackType.StackValue);
    }

    public override void Upgrade()
    {
        base.Upgrade();
        UpgradeDamage(2);
    }

    public override void TempUpgrade()
    {
        base.TempUpgrade();
        UpgradeDamage(2);
    }
}
