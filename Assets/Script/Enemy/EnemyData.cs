using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

[CreateAssetMenu(fileName = "EnemyData", menuName = "Scriptable Objects/EnemyData")]
public class EnemyData : ScriptableObject
{
    public int MaxHp = 20;
    public int CurrentHP = 20;
    public float speed = 100f;
    public int Guard;
    public Slider Hpbar;
    public TimeLineManager timeLineManager;

    public Dictionary<string, List<(float value, int duration, BuffStackType type)>> Effects = new Dictionary<string, List<(float value, int duration, BuffStackType type)>>();
    public void Initialize(GameObject owner)
    {
        if (Hpbar != null) return;

        CurrentHP = MaxHp;
        GameObject healthBarPrefab = Resources.Load<GameObject>("Prefab/HpBar");
        if (healthBarPrefab != null)
        {
            GameObject healthBarInstance = Instantiate(healthBarPrefab, FindAnyObjectByType<Canvas>().transform);
            Hpbar = healthBarInstance.GetComponentInChildren<Slider>();
            if (Hpbar != null)
            {
                Hpbar.maxValue = MaxHp;
                Hpbar.value = CurrentHP;
                UpdateHpBarPosition(owner.transform);
            }
        }
    }

    public void ApplyEffect(string effectType, float value, int duration = -1, BuffStackType stackType = BuffStackType.StackValue)
    {
        if (!Effects.ContainsKey(effectType))
            Effects[effectType] = new List<(float, int, BuffStackType)>();

        if (stackType == BuffStackType.ExtendDuration)
        {
            if (Effects[effectType].Count > 0)
            {
                // 延長第一層的時間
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
            // StackValue：永遠新建一層
            Effects[effectType].Add((value, duration, stackType));
        }

        ApplyEffect(effectType);
    }

    public void RemoveBuff(string buffType)
    {
        if (Effects.ContainsKey(buffType))
        {
            Effects.Remove(buffType);
            ApplyEffect(buffType);
        }
    }

    private void ApplyEffect(string buffType)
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
                SpeedChange(totalValue); // 會用 base speed + totalValue
                break;
            case "Strength":
                break;
            case "Burn":
                break;
            case "Ignite":
                break;
            //虛弱 造成傷害減少25%
            case "Weak":
                break;
            //易碎 受到傷害增加25%
            case "Fragile":
                break;
            //碎甲 獲得的格檔減少25%    
            case "ArmorBreak":
                break;
            //弱點 每層使受到傷害固定增加2    
            case "WeakPoint":
                break;            
        }
    }

    private void SpeedChange(float totalSpeed)
    {
        if (timeLineManager != null)
        {
            GameObject owner = GetOwningGameObject();
            if (owner != null)
            {
                int index = timeLineManager.iconOwners.IndexOf(owner);
                if (index != -1)
                {
                    timeLineManager.speeds[index] = speed + totalSpeed;
                }
            }
        }
    }

    private GameObject GetOwningGameObject()
    {
        EnemyManager[] managers = FindObjectsByType<EnemyManager>(FindObjectsSortMode.None);
        foreach (var manager in managers)
        {
            if (manager.enemyData == this)
            {
                return manager.gameObject;
            }
        }
        return null;
    }

    public void TakeDamage(int amount)
    {
        int finalDamage = amount;

        if (Effects.ContainsKey("Fragile"))
        {
            finalDamage = Mathf.RoundToInt(finalDamage * 1.25f);
        }

        if (Effects.ContainsKey("WeakPoint"))
        {
            int weakStacks = (int)Effects["WeakPoint"][0].value;
            finalDamage += weakStacks * 2;
        }
        if (Guard - finalDamage >= 0)
        {
            Guard -= finalDamage;
        }
        else
        {
            int overDamage = finalDamage - Guard;
            Guard = 0;
            CurrentHP -= overDamage;
            if (CurrentHP < 0) CurrentHP = 0;
        }

        updateHpUi();
    }

    public void GainGuard(int amount)
    {
        if (Effects.ContainsKey("ArmorBreak"))
        {
            int modNum = (int)MathF.Round(amount * 0.75f);
            Guard += modNum;
        }
        else
        {
            Guard += amount;
        }

    }

    public void BurnDamageCount()
    {
        if (!Effects.ContainsKey("Burn"))
        {
            return;
        }

        float burnDamage = Effects["Burn"].Sum(a => a.value);
        TakeDamage((int)burnDamage);

        if (Effects.ContainsKey("Ignite"))
        {
            Effects["Burn"][0] = (Effects["Burn"][0].value - 1, Effects["Burn"][0].duration, Effects["Burn"][0].type);
        }
        else
        {
            Effects.Remove("Burn");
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
            ApplyEffect(key);
    }

    public void updateHpUi()
    {
        if (Hpbar != null)
        {
            Hpbar.value = CurrentHP;
        }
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

    // 通用方法影響行動條
    public void AdjustTimeLine(float percentage, bool isNextTurn = false)
    {
        if (timeLineManager != null)
        {
            GameObject owner = GetOwningGameObject();
            if (owner != null)
            {
                int index = timeLineManager.iconOwners.IndexOf(owner);
                if (index != -1)
                {
                    timeLineManager.AdvanceIcon(timeLineManager.icons[index], percentage, isNextTurn);
                    Debug.Log($"Adjusted {owner.name}'s timeline by {percentage}%{(isNextTurn ? " for next turn" : " instantly")}");
                }
            }
        }
    }
}