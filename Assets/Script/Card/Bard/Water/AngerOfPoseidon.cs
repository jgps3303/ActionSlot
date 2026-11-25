using System.Collections.Generic;
using UnityEngine;

public class AngerOfPoseidon : CardData
{
    public AngerOfPoseidon()
    {
        cardName = "AngerOfPoseidon";
        cardClass = CardClass.BARD;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        base.Use(p, e);
        List<System.Type> summonTypes = new List<System.Type>();
        if (p.summons.Count > 0)
        {
            foreach (var summon in p.summons.ToArray())
            {
                if (summon != null)
                {
                    summonTypes.Add(summon.GetType());
                    summon.Death();
                }
            }
            p.summons.Clear();

            foreach (var type in summonTypes)
            {
                string prefabPath = $"Prefab/Summons/{type.Name}";
                GameObject prefab = Resources.Load<GameObject>(prefabPath);
                if (prefab == null)
                {
                    Debug.LogWarning($"cant find {prefabPath}");
                    continue;
                }

                GameObject summonObj = GameObject.Instantiate(prefab, p.rectTransform);
                SummonData newSummon = summonObj.GetComponent<SummonData>();

                if (newSummon != null)
                {
                    newSummon.owner = p;
                    newSummon.Initialize(summonObj);
                    p.AddSummon(newSummon);
                    if (newSummon.timeLineManager == null)
                        newSummon.timeLineManager = UnityEngine.Object.FindAnyObjectByType<TimeLineManager>();
                    newSummon.timeLineManager.CreateSummonIcon(newSummon);
                }
            }
        }
        else
        {
            Debug.Log("no summons");
        }
    }
}
