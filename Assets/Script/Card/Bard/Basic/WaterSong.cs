using UnityEngine;

public class WaterSong : CardData
{
    public WaterSong()
    {
        cardName = "WaterSong";
        cardClass = CardClass.BARD;
    }

    // 升級後前奏：獲得1臨時行動槽（入槽型前奏）
    public override void InitialEffect(PlayerData p, EnemyManager e = null)
    {
        if (hasAppliedInitialEffect || !(upgraded || tempUpgraded)) return;
        if (p == null || p.actionBarManager == null) return;
        p.actionBarManager.turnExtraSlot += 1;
        hasAppliedInitialEffect = true;
    }
    public override void ResetInitialEffect(PlayerData p, EnemyManager e = null)
    {
        if (!hasAppliedInitialEffect) return;
        if (p == null || p.actionBarManager == null) return;
        p.actionBarManager.turnExtraSlot -= 1;
        hasAppliedInitialEffect = false;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        base.Use(p, e);
        GameObject cardObject = p.DM.currentDeck.hand.Find(card => card.GetComponent<CardDisplay>().cardName == cardName);
        p.Performing(baseDuration, "WaterSong", cardObject, SongType.WaterSong);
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
        
        GameObject prefab1 = Resources.Load<GameObject>("Prefab/Summons/WaterGuardian");
        if (prefab1 == null)
        {
            return;
        }
        GameObject summonObj1 = GameObject.Instantiate(prefab1, p.rectTransform);
        SummonData summon1 = summonObj1.GetComponent<SummonData>();
        summon1.owner = p;
        summon1.Initialize(summonObj1);
        p.AddSummon(summon1);
        if (summon1.timeLineManager == null)
        summon1.timeLineManager = UnityEngine.Object.FindAnyObjectByType<TimeLineManager>();
        summon1.timeLineManager.CreateSummonIcon(summon1);
    }
}