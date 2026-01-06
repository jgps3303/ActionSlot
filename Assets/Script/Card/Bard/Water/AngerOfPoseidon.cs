using System.Collections.Generic;
using UnityEngine;

public class AngerOfPoseidon : CardData
{
    public AngerOfPoseidon()
    {
        cardName = "AngerOfPoseidon";
        cardDisplayName = "海神之怒";
        cardDiscription = "對所有敵人造成20點傷害，觸發所有召喚物的遺言後將他們重新召喚";
        cardClass = CardClass.BARD;
        cardTarget = CardTarget.ALL_ENEMY;
        cardType = CardType.ATTACK;
        cardRarity = CardRarity.EPIC;
        cost = 3;
        baseDamage = 20;
        baseAttackTime = 1;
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

    public override void Upgrade()
    {
        base.Upgrade();
        UpgradeBaseCost(2);
    }

    public override void TempUpgrade()
    {
        base.TempUpgrade();
        UpgradeBaseCost(2);
    }
}
