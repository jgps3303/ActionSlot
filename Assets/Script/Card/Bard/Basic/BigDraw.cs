using UnityEngine;

public class BigDraw : CardData
{
    public BigDraw()
    {
        cardName = "BigDraw";
        cardDisplayName = "豪邁";
        cardDiscription = "下回合額外抽取3張行動卡，並捨去2張行動卡";
        cardClass = CardClass.BARD;
        cardTarget = CardTarget.SELF;
        cardType = CardType.SKILL;
        cardRarity = CardRarity.RARE;
        cost = 1;
        baseDraw = 3;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        base.Use(p, e);
        p.DM.extraTurnThrow += 2;
        
    }

    public override void Upgrade()
    {
        base.Upgrade();
    }

    public override void TempUpgrade()
    {
        base.TempUpgrade();
    }
}
