using UnityEngine;

public class EveryBodyGO : CardData
{
    public EveryBodyGO()
    {
        cardName = "EveryBodyGO";
        cardDisplayName = "大家上！！";
        cardDiscription = "推遲自身下次行動50%，所有召喚物獲得3臨時力量，行動提前100%";
        cardClass = CardClass.BARD;
        cardTarget = CardTarget.SELF;
        cardType = CardType.SKILL;
        cardRarity = CardRarity.EPIC;
        cost = 2;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        if (p == null) return;
        p.AdjustTimeLine(-50f, true);

        if (p.summons == null || p.summons.Count == 0) return;

        for (int i = 0; i < p.summons.Count; i++)
        {
            var summon = p.summons[i];
            if (summon == null) continue;

            var ec = summon.GetComponent<EffectController>();
            if (ec != null)
                ec.Apply(EffectController.EffectId.Strength, 3, 1, BuffStackType.StackValue);
            summon.AdjustTimeLine(100f, false);
        }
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
