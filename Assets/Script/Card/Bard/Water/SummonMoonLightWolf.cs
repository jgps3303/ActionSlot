using UnityEngine;
using UnityEngine.UI;

public class SummonMoonLightWolf : CardData
{
    public SummonMoonLightWolf()
    {
        cardName = "SummonMoonLightWolf";
        cardDisplayName = "月光狼";
        cardDiscription = "召喚月光狼，若月光狼已存在使所有敵人獲得2回合易傷並推遲所有敵人行動10%";
        cardClass = CardClass.BARD;
        cardTarget = CardTarget.SELF;
        cardType = CardType.SKILL;
        cardRarity = CardRarity.RARE;
        cost = 3;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        base.Use(p, e);
        if (p == null) return;

        if (HasMoonLightWolf(p))
        {
            ApplyFragileAllEnemies(2, 2);
            DelayAllEnemies(10f);
        }

        GameObject prefab = Resources.Load<GameObject>("Prefab/Summons/MoonLightWolf");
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

    private bool HasMoonLightWolf(PlayerData p)
    {
        if (p == null || p.summons == null) return false;
        for (int i = 0; i < p.summons.Count; i++)
        {
            var s = p.summons[i];
            if (s == null) continue;
            if (s.GetComponent<MoonLightWolf>() != null) return true;
        }
        return false;
    }

    private void ApplyFragileAllEnemies(float value, int duration)
    {
        var enemies = CardAction.EnemySelector.GetAllEnemies();
        for (int i = 0; i < enemies.Count; i++)
        {
            var em = enemies[i];
            if (em == null) continue;
            AddEffect(em, EffectController.EffectId.Fragile, value, duration, BuffStackType.ExtendDuration);
        }
    }

    private void DelayAllEnemies(float delay)
    {
        var enemies = CardAction.EnemySelector.GetAllEnemies();
        for (int i = 0; i < enemies.Count; i++)
        {
            var em = enemies[i];
            if (em == null) continue;
            em.AdjustTimeLine(-delay, false);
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
