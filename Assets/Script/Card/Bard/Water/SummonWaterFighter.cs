using System;
using UnityEngine;

public class SummonWaterFighter : CardData
{
    public SummonWaterFighter()
    {
        cardName = "SummonWaterFighter";
        cardDisplayName = "碧水鬥士";
        cardDiscription = "召喚碧水鬥士，若場上已存在碧水鬥士則使我方全體單位獲得1臨時力量";
        cardClass = CardClass.BARD;
        cardTarget = CardTarget.SELF;
        cardType = CardType.SKILL;
        cost = 1;
    }
    public override void Use(PlayerData p, EnemyData e)
    {
        base.Use(p, e);
        GameObject prefab = Resources.Load<GameObject>("Prefab/Summons/WaterFighter");
        if (prefab == null)
        {
            return;
        }
        GameObject summonObj = GameObject.Instantiate(prefab, p.rectTransform);
        SummonData summon = summonObj.GetComponent<SummonData>();
        summon.owner = p;
        summon.Initialize(summonObj);
        p.AddSummon(summon);
        if (summon.timeLineManager == null)
        summon.timeLineManager = UnityEngine.Object.FindAnyObjectByType<TimeLineManager>();
        summon.timeLineManager.CreateSummonIcon(summon);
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
