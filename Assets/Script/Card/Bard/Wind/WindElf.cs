using UnityEngine;

public class WindElf : CardData
{
    public WindElf()
    {
        cardName = "WindElf";
        cardDisplayName = "風妖精";
        cardDiscription = "獲得5點格擋，增加5速度1回合，下次行動提前10%";
        cardClass = CardClass.BARD;
        cardTarget = CardTarget.SELF;
        cardType = CardType.SKILL;
        cardRarity = CardRarity.RARE;
        cost = 2;
        baseGuard = 5;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        base.Use(p, e);

        if (p == null) return;

        AddEffect(p, EffectController.EffectId.Speed, 5f, 1, BuffStackType.StackValue);
        p.AdjustTimeLine(10f, true);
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
