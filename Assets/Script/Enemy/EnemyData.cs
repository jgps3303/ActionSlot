using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

[CreateAssetMenu(fileName = "EnemyData", menuName = "Scriptable Objects/EnemyData")]
public class EnemyData : ScriptableObject
{
    public int MaxHp = 20;
    public int CurrentHP = 20;
    public float baseSpeed = 0.15f; // ✅ 建議用 progress/s（跟你的 timeline 0~1 對齊）
    public int Guard;

    public Slider Hpbar;
    public TimeLineManager timeLineManager;

    public void Initialize(GameObject owner)
    {
        if (Hpbar != null) return;

        CurrentHP = MaxHp;

        GameObject HPpBarPrefab = Resources.Load<GameObject>("Prefab/Battle/HpBar_Enemy");
        if (HPpBarPrefab != null)
        {
            GameObject healthBarInstance = Instantiate(
                HPpBarPrefab, FindAnyObjectByType<Canvas>().transform);

            Hpbar = healthBarInstance.GetComponentInChildren<Slider>();
            if (Hpbar != null)
            {
                Hpbar.maxValue = MaxHp;
                Hpbar.value = CurrentHP;
                UpdateHpBarPosition(owner.transform);
            }
        }
    }

    // ✅ 給 timeline 取速度用（若你敵人用 EnemyManager/SpeedStat 也可不用）
    public float GetSpeed(GameObject owner)
    {
        float bonus = 0f;
        var ec = owner.GetComponent<EffectController>();
        if (ec != null) bonus = ec.Total(EffectController.EffectId.Speed);

        return baseSpeed + bonus;
    }

    public void TakeDamage(GameObject owner, int amount)
    {
        int finalDamage = amount;

        var ec = owner.GetComponent<EffectController>();
        if (ec != null)
        {
            if (ec.Has(EffectController.EffectId.Fragile))
                finalDamage = Mathf.RoundToInt(finalDamage * 1.25f);

            if (ec.Has(EffectController.EffectId.WeakPoint))
            {
                int stacks = Mathf.RoundToInt(ec.Total(EffectController.EffectId.WeakPoint));
                finalDamage += stacks * 2;
            }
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

    public void GainGuard(GameObject owner, int amount)
    {
        var ec = owner.GetComponent<EffectController>();
        if (ec != null && ec.Has(EffectController.EffectId.ArmorBreak))
        {
            amount = (int)MathF.Round(amount * 0.75f);
        }

        Guard += amount;
        updateHpUi();
    }

    // ✅ Burn/Ignite：照你原本規則
    public void ApplyBurn(GameObject owner)
    {
        var ec = owner.GetComponent<EffectController>();
        if (ec == null) return;

        if (!ec.Has(EffectController.EffectId.Burn))
            return;
        int burnDamage = Mathf.RoundToInt(ec.Total(EffectController.EffectId.Burn));
        if (burnDamage > 0)
        {
            CurrentHP -= burnDamage;
            if (CurrentHP < 0) CurrentHP = 0;
            updateHpUi();
        }
        if (ec.Has(EffectController.EffectId.Ignite))
        {
            ec.AdjustFirstValue(EffectController.EffectId.Burn, -1);
        }
        else
        {
            ec.Remove(EffectController.EffectId.Burn);
        }
    }


    public void TickEffects(GameObject owner)
    {
        owner.GetComponent<EffectController>()?.TickTurn();
    }

    public void updateHpUi()
    {
        if (Hpbar != null)
            Hpbar.value = CurrentHP;
    }

    public void UpdateHpBarPosition(Transform enemyTransform)
    {
        if (Hpbar == null) return;

        RectTransform hpRect = Hpbar.GetComponent<RectTransform>();
        if (hpRect == null) return;

        Vector3 viewportPos = Camera.main.WorldToViewportPoint(enemyTransform.position + Vector3.down * 1.5f);
        RectTransform canvasRect = Hpbar.transform.parent.GetComponent<RectTransform>();
        if (canvasRect == null) return;

        Vector2 canvasSize = canvasRect.sizeDelta;
        Vector2 localPos = new Vector2(
            (viewportPos.x * canvasSize.x) - (canvasSize.x * 0.5f),
            (viewportPos.y * canvasSize.y) - (canvasSize.y * 0.5f) + 50f
        );
        hpRect.anchoredPosition = localPos;
    }

    // 通用方法影響行動條（保留）
    public void AdjustTimeLine(GameObject owner, float percentage, bool isNextTurn = false)
    {
        if (timeLineManager == null) return;

        int index = timeLineManager.iconOwners.IndexOf(owner);
        if (index != -1)
            timeLineManager.AdvanceIcon(timeLineManager.icons[index], percentage, isNextTurn);
    }
}
