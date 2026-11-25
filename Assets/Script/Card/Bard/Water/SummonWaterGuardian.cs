using UnityEngine;
using UnityEngine.UI;

public class SummonWaterGuardian : CardData
{
    private int guardAmount = 6;

    public SummonWaterGuardian()
    {
        cardName = "SummonWaterGuardian";
        cardDisplayName = "碧水守衛";
        cardDiscription = "召喚碧水守衛，若場上已存在碧水守衛則使所有召喚物獲得6點格擋值";
        cardClass = CardClass.BARD;
        cardTarget = CardTarget.SELF;
        cardType = CardType.SKILL;
        cardRarity = CardRarity.NORMAL;
        cost = 1;

        baseMagicNumber = guardAmount;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        base.Use(p, e);
        if (p == null) return;

        if (HasWaterGuardian(p))
        {
            GiveAllSummonsGuard(p, baseMagicNumber);
        }

        GameObject prefab = Resources.Load<GameObject>("Prefab/Summons/WaterGuardian");
        if (prefab == null) return;

        GameObject summonObj = GameObject.Instantiate(prefab, p.rectTransform);
        var summon = summonObj.GetComponent<SummonData>();
        if (summon == null) return;

        summon.owner = p;

        GameObject hpBarPrefab = Resources.Load<GameObject>("Prefab/Battle/HpBar_Summons");
        if (hpBarPrefab != null)
        {
            GameObject healthBarInstance = GameObject.Instantiate(hpBarPrefab, summon.transform);

            summon.Hpbar = healthBarInstance.GetComponentInChildren<Slider>();
            if (summon.Hpbar != null)
            {
                summon.Hpbar.maxValue = summon.MaxHp;
                summon.Hpbar.value = summon.MaxHp;
                summon.UpdateHpBarPosition(summon.transform);
            }
        }

        summon.Initialize(summonObj);
        p.AddSummon(summon);

        if (summon.timeLineManager == null)
            summon.timeLineManager = Object.FindAnyObjectByType<TimeLineManager>();

        if (summon.timeLineManager != null)
            summon.timeLineManager.CreateSummonIcon(summon);
    }

    private bool HasWaterGuardian(PlayerData p)
    {
        if (p == null || p.summons == null) return false;
        for (int i = 0; i < p.summons.Count; i++)
        {
            var s = p.summons[i];
            if (s == null) continue;
            if (s.GetComponent<WaterGuardian>() != null) return true;
        }
        return false;
    }

    private void GiveAllSummonsGuard(PlayerData p, int amount)
    {
        if (p == null || p.summons == null) return;

        for (int i = 0; i < p.summons.Count; i++)
        {
            var s = p.summons[i];
            if (s == null) continue;
            s.GainGuard(amount);
        }
    }

    public override void Upgrade()
    {
        base.Upgrade();
        UpgradeMagicNumber(3);
    }

    public override void TempUpgrade()
    {
        base.TempUpgrade();
        UpgradeMagicNumber(3);
    }
}
