using UnityEngine;

public class WaterGuard : CardData
{
    private float summonAdvance = 15f;

    public WaterGuard()
    {
        cardName = "WaterGuard";
        cardDisplayName = "水花防禦";
        cardDiscription = "獲得4點格擋值，使隨機召喚物行動提前15%";
        cardClass = CardClass.BARD;
        cardTarget = CardTarget.SELF;
        cardType = CardType.SKILL;
        cardRarity = CardRarity.BASIC;
        cost = 1;
        baseGuard = 4;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        base.Use(p, e);

        var summons = CardAction.SummonSelector.GetAllSummons();
        if (summons == null || summons.Count == 0) return;

        int idx = Random.Range(0, summons.Count);
        var s = summons[idx];
        if (s != null)
            s.AdjustTimeLine(summonAdvance, false);
    }

    public override void Upgrade()
    {
        base.Upgrade();
        UpgradeGuard(3);
    }

    public override void TempUpgrade()
    {
        base.TempUpgrade();
        UpgradeGuard(3);
    }
}
