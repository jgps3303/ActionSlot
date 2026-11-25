using UnityEngine;

public class Warming : CardData
{
    private int guardAmount = 10;

    public Warming()
    {
        cardName = "Warming";
        cardDisplayName = "警戒";
        cardDiscription = "所有召喚物獲得10點格擋值，下回合額外抽取1張行動卡";
        cardClass = CardClass.BARD;
        cardTarget = CardTarget.ALL_ALLY;
        cardType = CardType.SKILL;
        cardRarity = CardRarity.RARE;
        cost = 1;
        baseMagicNumber = guardAmount;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        if (p != null && p.DM != null)
            p.DM.extraTurnDraw += 1;

        if (p == null || p.summons == null) return;

        for (int i = 0; i < p.summons.Count; i++)
        {
            var s = p.summons[i];
            if (s == null) continue;
            s.GainGuard(baseMagicNumber);
        }
    }

    public override void Upgrade()
    {
        base.Upgrade();
        UpgradeMagicNumber(5);
    }

    public override void TempUpgrade()
    {
        base.TempUpgrade();
        UpgradeMagicNumber(5);
    }
}
