using UnityEngine;

public class ToolKit : CardData
{
    public ToolKit()
    {
        cardName = "ToolKit";
        cardDisplayName = "工具袋";
        cardDiscription = "每回合額外抽取1張行動卡，並捨棄1張手牌";
        cardClass = CardClass.BARD;
        cardTarget = CardTarget.SELF;
        cardType = CardType.POWER;
        cardRarity = CardRarity.RARE;
        cost = 2;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        base.Use(p, e);
        p.DM.extraTurnDraw += 1;
        p.DM.extraThrow += 1;
    }

    public override void Upgrade()
    {
        base.Upgrade();
        UpgradeBaseCost(1); // upgrade -1 => cost 1
    }

    public override void TempUpgrade()
    {
        base.TempUpgrade();
        UpgradeBaseCost(1);
    }
}
