using UnityEngine;

public class WaterShoot : CardData
{
    private float summonAdvance = 15f;

    public WaterShoot()
    {
        cardName = "WaterShoot";
        cardDisplayName = "水花射擊";
        cardDiscription = "造成6點傷害，使隨機召喚物行動提前15%";
        cardClass = CardClass.BARD;
        cardTarget = CardTarget.ENEMY;
        cardType = CardType.ATTACK;
        cardRarity = CardRarity.BASIC;
        cost = 1;
        baseDamage = 6;
        baseAttackTime = 1;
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
        UpgradeDamage(3);
    }

    public override void TempUpgrade()
    {
        base.TempUpgrade();
        UpgradeDamage(3);
    }
}
