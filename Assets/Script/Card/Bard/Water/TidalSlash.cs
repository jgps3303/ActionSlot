using UnityEngine;

public class TidalSlash : CardData
{
    private float guardianAdvance = 20f;

    public TidalSlash()
    {
        cardName = "TidalSlash";
        cardDisplayName = "潮湧打擊";
        cardDiscription = "造成10點傷害，使碧水鬥士行動提前20%，若場上沒有碧水鬥士則此行動卡佔用格數-1";
        cardClass = CardClass.BARD;
        cardTarget = CardTarget.ENEMY;
        cardType = CardType.ATTACK;
        cardRarity = CardRarity.NORMAL;
        cost = 2;
        baseDamage = 10;
        baseAttackTime = 1;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        base.Use(p, e);

        if (p == null || p.summons == null) return;

        for (int i = 0; i < p.summons.Count; i++)
        {
            var s = p.summons[i];
            if (s == null) continue;

            if (s.GetComponent<WaterGuardian>() != null)
            {
                s.AdjustTimeLine(guardianAdvance, false);
            }
        }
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
