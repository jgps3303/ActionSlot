using UnityEngine;
using UnityEngine.UI;

public class SummonWaterFighter : CardData
{
    public SummonWaterFighter()
    {
        cardName = "SummonWaterFighter";
        cardDisplayName = "碧水鬥士";
        cardDiscription = "召喚碧水鬥士，若場上已存在碧水鬥士則使我方全體單位獲得1力量";
        cardClass = CardClass.BARD;
        cardTarget = CardTarget.SELF;
        cardType = CardType.SKILL;
        cost = 1;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        base.Use(p, e);
        if (p == null) return;

        if (HasWaterFighter(p))
        {
            AddEffect(p, EffectController.EffectId.Strength, 1, -1, BuffStackType.StackValue);

            if (p.summons != null)
            {
                for (int i = 0; i < p.summons.Count; i++)
                {
                    var s = p.summons[i];
                    if (s == null) continue;
                    AddEffect(s, EffectController.EffectId.Strength, 1, -1, BuffStackType.StackValue);
                }
            }
        }

        GameObject prefab = Resources.Load<GameObject>("Prefab/Summons/WaterFighter");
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

    private bool HasWaterFighter(PlayerData p)
    {
        if (p == null || p.summons == null) return false;
        for (int i = 0; i < p.summons.Count; i++)
        {
            var s = p.summons[i];
            if (s == null) continue;
            if (s.GetComponent<WaterFighter>() != null) return true;
        }
        return false;
    }

    public override void Upgrade()
    {
        base.Upgrade();
        UpgradeBaseCost(0);
    }

    public override void TempUpgrade()
    {
        base.TempUpgrade();
        UpgradeBaseCost(0);
    }
}
