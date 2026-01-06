using UnityEngine;

public class SandCastle : CardData
{
    public SandCastle()
    {
        cardName = "SandCastle";
        cardDisplayName = "沙堡+";
        cardDiscription = "召喚物行動後使我方全部單位獲得3點格擋";
        cardClass = CardClass.BARD;
        cardTarget = CardTarget.SELF;
        cardType = CardType.POWER;
        cardRarity = CardRarity.RARE;
        cost = 2;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        base.Use(p, e);
        AddEffect(p, EffectController.EffectId.SandCastle, 1, -1, BuffStackType.StackValue);
    }

    public override void Upgrade()
    {
        base.Upgrade();
        UpgradeBaseCost(1); // -1 cost
    }

    public override void TempUpgrade()
    {
        base.TempUpgrade();
        UpgradeBaseCost(1); // -1 cost
    }
}
