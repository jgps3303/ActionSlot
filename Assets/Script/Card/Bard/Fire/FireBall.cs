using UnityEngine;

public class FireBall : CardData
{
    public FireBall()
    {
        cardName = "FireBall";
        cardDisplayName = "火球";
        cardDiscription = "給予10層灼傷";
        cardClass = CardClass.BARD;
        cardTarget = CardTarget.ENEMY;
        cardType = CardType.SKILL;
        cardRarity = CardRarity.NORMAL;
        cost = 1;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        if (e == null) return;

        var ec = e.GetComponent<EffectController>();
        if (ec != null)
            ec.Apply(EffectController.EffectId.Burn, 8, -1, BuffStackType.StackValue);
    }

    public override void Upgrade()
    {
        base.Upgrade();
        UpgradeBaseCost(0);
    }

    public override void TempUpgrade()
    {
        base.TempUpgrade();
        UpgradeBaseCost(0);
    }
}
