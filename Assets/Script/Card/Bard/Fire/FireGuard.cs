using UnityEngine;

public class FireGuard : CardData
{
    public FireGuard()
    {
        cardName = "FireGuard";
        cardDisplayName = "火焰防禦";
        cardDiscription = "獲得5點格擋值，獲得1臨時力量";
        cardClass = CardClass.BARD;
        cardTarget = CardTarget.SELF;
        cardType = CardType.SKILL;
        cardRarity = CardRarity.BASIC;
        cost = 1;
        baseGuard = 5;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        if (p == null) return;

        base.Use(p, e);

        var ec = p.GetComponent<EffectController>();
        if (ec != null)
            ec.Apply(EffectController.EffectId.Strength, 1, 1, BuffStackType.StackValue);
    }

    public override void Upgrade()
    {
        base.Upgrade();
        UpgradeGuard(2);
    }

    public override void TempUpgrade()
    {
        base.TempUpgrade();
        UpgradeGuard(2);
    }
}
