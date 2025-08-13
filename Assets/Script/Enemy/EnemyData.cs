using System.Collections.Generic;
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
    public TimeLineManager timeLineManager; // 保留作為參數，但不依賴 Inspector 綁定

    public Dictionary<string, (float value, int duration)> Effects = new Dictionary<string, (float, int)>();

    public void Initialize(GameObject owner)
    {
        if (Hpbar != null) return; // 防止重複生成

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

    public void ApplyBuff(string effectType, float value, int duration = -1)
    {
        if (Effects.ContainsKey(effectType))
        {
            float newValue = Effects[effectType].value + value;
            int newDuration = Effects[effectType].duration;
            if (duration >= 0) newDuration = Mathf.Max(newDuration, duration);
            Effects[effectType] = (newValue, newDuration);
        }
        else
        {
            Effects[effectType] = (value, duration);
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
        float totalValue = Effects.ContainsKey(buffType) ? Effects[buffType].value : 0;
        switch (buffType)
        {
            case "Speed":
                SpeedChange();
                break;
            case "Strength":
                break;
        }
    }

    private void SpeedChange()
    {
        float totalSpeed = speed + (Effects.ContainsKey("Speed") ? Effects["Speed"].value : 0);
        if (timeLineManager != null)
        {
            int index = timeLineManager.iconOwners.IndexOf(GetOwningGameObject());
            if (index != -1)
            {
                timeLineManager.speeds[index] = totalSpeed;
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
        if (Guard - amount >= 0)
        {
            Guard -= amount;
        }
        else if (Guard - amount < 0)
        {
            int overDamage = amount - Guard;
            Guard = 0;
            CurrentHP -= overDamage;
            if (CurrentHP < 0) CurrentHP = 0;
        }
        UpdateHpUi();
    }

    public void GainGuard(int amount)
    {
        Guard += amount;
    }

    public void EffectTurnCountDown()
    {
        var effectsToUpdate = new Dictionary<string, (float value, int duration)>();
        var effectsToRemove = new List<string>();

        foreach (var effect in Effects)
        {
            if (effect.Value.duration > 0)
            {
                int newDuration = effect.Value.duration - 1;
                if (newDuration <= 0)
                {
                    effectsToRemove.Add(effect.Key);
                }
                else
                {
                    effectsToUpdate[effect.Key] = (effect.Value.value, newDuration);
                }
            }
        }

        foreach (var kvp in effectsToUpdate)
        {
            Effects[kvp.Key] = kvp.Value;
        }

        foreach (var effectType in effectsToRemove)
        {
            RemoveBuff(effectType);
        }

        foreach (var effect in Effects)
        {
            ApplyBuffEffect(effect.Key);
        }
    }

    public void UpdateHpUi()
    {
        if (Hpbar != null)
        {
            Hpbar.value = CurrentHP;
        }
    }

    public float GetStrength()
    {
        return Effects.ContainsKey("Strength") ? Effects["Strength"].value : 0;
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