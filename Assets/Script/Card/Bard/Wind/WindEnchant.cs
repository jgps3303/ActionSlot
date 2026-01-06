using UnityEngine;

public class WindEnchant : CardData
{
    private float nextActionAdvance = 10f;

    public WindEnchant()
    {
        cardName = "WindEnchant";
        cardDisplayName = "箭矢附魔-風";
        cardDiscription = "下回合額外抽取1張行動卡，下次行動提前10%";
        cardClass = CardClass.BARD;
        cardTarget = CardTarget.SELF;
        cardType = CardType.SKILL;
        cardRarity = CardRarity.NORMAL;
        cost = 1;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        base.Use(p, e);

        if (p != null && p.DM != null)
            p.DM.extraTurnDraw += 1;

        if (p != null)
            p.AdjustTimeLine(nextActionAdvance, true);
    }

    public override void Upgrade()
    {
        base.Upgrade();
        UpgradeDamage(1);
    }

    public override void TempUpgrade()
    {
        base.TempUpgrade();
        UpgradeDamage(1);
    }
}
