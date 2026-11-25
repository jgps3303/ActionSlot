using UnityEngine;
using UnityEngine.UI;

public class SummonSeaDragon : CardData
{
    private float advance = 25f;

    public SummonSeaDragon()
    {
        cardName = "SummonSeaDragon";
        cardDisplayName = "海龍";
        cardDiscription = "召喚海龍，若海龍已存在使所有召喚物行動提前25%";
        cardClass = CardClass.BARD;
        cardTarget = CardTarget.SELF;
        cardType = CardType.SKILL;
        cardRarity = CardRarity.RARE;
        cost = 3;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        base.Use(p, e);

        if (HasSeaDragon(p))
        {
            AdvanceAllSummons(p, advance);
        }

        GameObject prefab = Resources.Load<GameObject>("Prefab/Summons/SeaDragon");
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

    private bool HasSeaDragon(PlayerData p)
    {
        if (p == null || p.summons == null) return false;
        for (int i = 0; i < p.summons.Count; i++)
        {
            var s = p.summons[i];
            if (s == null) continue;
            if (s.GetComponent<SeaDragon>() != null) return true;
        }
        return false;
    }

    private void AdvanceAllSummons(PlayerData p, float percent)
    {
        if (p == null || p.summons == null) return;
        for (int i = 0; i < p.summons.Count; i++)
        {
            var s = p.summons[i];
            if (s == null) continue;
            s.AdjustTimeLine(percent, true);
        }
    }

    public override void Upgrade()
    {
        base.Upgrade();
        UpgradeBaseCost(2); // upgrade -1 => cost 2
    }

    public override void TempUpgrade()
    {
        base.TempUpgrade();
        UpgradeBaseCost(2);
    }
}
