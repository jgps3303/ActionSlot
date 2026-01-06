using UnityEngine;

public class RiskingLife : CardData
{
    public RiskingLife()
    {
        cardName = "RiskingLife";
        cardDisplayName = "奮不顧身";
        cardDiscription = "召喚物死亡後會觸發2次遺言效果";
        cardClass = CardClass.BARD;
        cardTarget = CardTarget.SELF;
        cardType = CardType.POWER;
        cardRarity = CardRarity.RARE;
        cost = 2;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        base.Use(p, e);

        // 給 1 層 => deathTimes = 1 + 1 = 2 次
        AddEffect(p, EffectController.EffectId.RiskingLife, 1, -1, BuffStackType.StackValue);
    }

    public override void Upgrade()
    {
        base.Upgrade();
        UpgradeBaseCost(1);
    }

    public override void TempUpgrade()
    {
        base.TempUpgrade();
        UpgradeBaseCost(1);
    }
}
