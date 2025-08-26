using System;
using System.Collections.Generic;
using System.Linq;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.UI;

public abstract class SummonData : MonoBehaviour
{
    public string summonName;
    public float speed = 100f;
    public int MaxHp = 10;
    public int CurrentHp = 10;
    public int Guard;
    public PlayerData owner;
    public TimeLineManager timeLineManager;
    public Slider Hpbar;

    /// <summary>
    /// key 效果名 value 效果量 duration 持續回合 type 疊加類型
    /// </summary>
    public Dictionary<string, List<(float value, int duration, BuffStackType type)>> Effects =
        new Dictionary<string, List<(float value, int duration, BuffStackType type)>>();

    void Start()
    {
        timeLineManager = UnityEngine.Object.FindFirstObjectByType<TimeLineManager>();
        owner = UnityEngine.Object.FindFirstObjectByType<PlayerData>();
    }

    public void TakeDamage(int amount)
    {
        float multiplier = 0;
        if (Effects.ContainsKey("Fragile"))
        {
            multiplier = 1.25f;
        }
        else
        {
            multiplier = 1f;
        }
        amount = Mathf.RoundToInt(amount * multiplier);
        if (Guard - amount >= 0) Guard -= amount;
        else
        {
            int overDamage = amount - Guard;
            Guard = 0;
            CurrentHp -= overDamage;
            if (CurrentHp <= 0) Death();
        }

        UpdateHpUi();
    }

    public void Death()
    {
        OnDeathEffect();
        if (timeLineManager != null)
            timeLineManager.RemoveIcon(gameObject);
        if (owner != null)
            owner.RemoveSummon(this);
        Destroy(gameObject);
    }

    public void ApplyBuff(string effectType, float value, int duration = -1, BuffStackType stackType = BuffStackType.StackValue)
    {
        if (!Effects.ContainsKey(effectType))
            Effects[effectType] = new List<(float, int, BuffStackType)>();

        if (stackType == BuffStackType.ExtendDuration)
        {
            if (Effects[effectType].Count > 0)
            {
                var first = Effects[effectType][0];
                int newDuration = first.duration + duration;
                Effects[effectType][0] = (first.value, newDuration, first.type);
            }
            else
            {
                Effects[effectType].Add((value, duration, stackType));
            }
        }
        else
        {
            Effects[effectType].Add((value, duration, stackType));
        }

        ApplyBuffEffect(effectType);
    }

    public void RemoveBuff(string buffType)
    {
        if (Effects.ContainsKey(buffType))
        {
            Effects.Remove(buffType);
            ApplyBuffEffect(buffType);
        }
    }

    private void ApplyBuffEffect(string buffType)
    {
        float totalValue = 0f;
        if (Effects.TryGetValue(buffType, out var list))
        {
            for (int i = 0; i < list.Count; i++)
                totalValue += list[i].value;
        }

        switch (buffType)
        {
            case "Speed":
                SpeedChange(totalValue);
                break;
            case "Strength":
                break;
            case "Fragile":
                break;
            case "WeakPoint":
                break;
        }
    }

    private void SpeedChange(float totalSpeed)
    {
        if (timeLineManager != null)
        {
            int index = timeLineManager.iconOwners.IndexOf(gameObject);
            if (index != -1)
            {
                timeLineManager.speeds[index] = speed + totalSpeed;
            }
        }
    }
    public void EffectTurnCountDown()
    {
        var touchedKeys = new HashSet<string>(Effects.Keys);
        var keys = new List<string>(Effects.Keys);

        foreach (var key in keys)
        {
            var list = Effects[key];
            for (int i = list.Count - 1; i >= 0; i--)
            {
                var (value, duration, type) = list[i];
                if (duration < 0)
                    continue;

                duration--;
                if (duration <= 0)
                {
                    list.RemoveAt(i);
                    continue;
                }

                list[i] = (value, duration, type);
            }

            if (list.Count == 0)
                Effects.Remove(key);
        }

        foreach (var key in touchedKeys)
            ApplyBuffEffect(key);
    }

    // -------------------- UI 與其他 --------------------
    public abstract void TurnStart();
    public abstract void OnDeathEffect();

    public void Initialize(GameObject owner)
    {
        if (Hpbar != null) return;

        CurrentHp = MaxHp;
        GameObject healthBarPrefab = Resources.Load<GameObject>("Prefab/HpBar");
        if (healthBarPrefab != null)
        {
            GameObject healthBarInstance = Instantiate(healthBarPrefab, FindFirstObjectByType<Canvas>().transform);
            Hpbar = healthBarInstance.GetComponentInChildren<Slider>();
            if (Hpbar != null)
            {
                Hpbar.maxValue = MaxHp;
                Hpbar.value = CurrentHp;
                UpdateHpBarPosition(owner.transform);
            }
        }
    }

    public void UpdateHpUi()
    {
        if (Hpbar != null)
            Hpbar.value = CurrentHp;
    }

    public void UpdateHpBarPosition(Transform enemyTransform)
    {
        if (Hpbar != null)
        {
            RectTransform hpRect = Hpbar.GetComponent<RectTransform>();
            if (hpRect != null)
            {
                Vector3 viewportPos = Camera.main.WorldToViewportPoint(enemyTransform.position + Vector3.down * 1.5f);
                RectTransform canvasRect = Hpbar.transform.parent.GetComponent<RectTransform>();
                if (canvasRect != null)
                {
                    Vector2 canvasSize = canvasRect.sizeDelta;
                    Vector2 localPos = new Vector2(
                        (viewportPos.x * canvasSize.x) - (canvasSize.x * 0.5f),
                        (viewportPos.y * canvasSize.y) - (canvasSize.y * 0.5f) + 50f
                    );
                    hpRect.anchoredPosition = localPos;
                }
            }
        }
    }

    public void AdjustTimeLine(float percentage, bool isNextTurn = false)
    {
        if (timeLineManager != null)
        {
            int index = timeLineManager.iconOwners.IndexOf(gameObject);
            if (index != -1)
            {
                timeLineManager.AdvanceIcon(timeLineManager.icons[index], percentage, isNextTurn);
            }
        }
    }
}
