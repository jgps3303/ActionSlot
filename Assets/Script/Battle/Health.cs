using System;
using UnityEngine;
using UnityEngine.UI;

public class Health : MonoBehaviour
{
    public int MaxHP { get; private set; }
    public int HP { get; private set; }
    public int Guard { get; private set; }

    /// <summary>HP 由 &gt;0 變成 0 的瞬間觸發一次。</summary>
    public event Action Died;

    private Slider hpBar;
    private EffectController _effects;
    // 延遲取得：EffectController 可能比 Health 晚被 AddComponent
    private EffectController effects => _effects != null ? _effects : (_effects = GetComponent<EffectController>());

    public void Init(int maxHp, Slider bar = null)
    {
        MaxHP = maxHp;
        HP = maxHp;
        Guard = 0;

        hpBar = bar;
        if (hpBar != null)
            hpBar.maxValue = MaxHP;
        RefreshBar();
    }

    /// <summary>受擊（受擊方修正：易傷、弱點、護甲，火焰護甲反灼傷攻擊者）。</summary>
    public void TakeDamage(int amount, GameObject attacker = null)
    {
        int finalDamage = amount;
        if (effects != null && effects.Has(EffectController.EffectId.Fragile))
            finalDamage = Mathf.RoundToInt(finalDamage * 1.25f);

        if (effects != null && effects.Has(EffectController.EffectId.WeakPoint))
        {
            int stacks = Mathf.RoundToInt(effects.Total(EffectController.EffectId.WeakPoint));
            finalDamage += stacks * 2;
        }

        if (Guard >= finalDamage) Guard -= finalDamage;
        else
        {
            int over = finalDamage - Guard;
            Guard = 0;
            SetHpInternal(HP - over);
        }

        if (attacker != null && effects != null && effects.Has(EffectController.EffectId.FireArmor))
        {
            var aec = attacker.GetComponent<EffectController>();
            if (aec != null)
            {
                int stack = Mathf.RoundToInt(effects.Total(EffectController.EffectId.FireArmor));
                aec.Apply(EffectController.EffectId.Burn, stack * 5, -1, BuffStackType.StackValue);
            }
        }
    }

    /// <summary>真實傷害（無視護甲與修正），如灼傷。</summary>
    public void TakeDotDamage(int amount)
    {
        if (amount <= 0) return;
        SetHpInternal(HP - amount);
    }

    public void GainGuard(int amount)
    {
        if (effects != null && effects.Has(EffectController.EffectId.ArmorBreak))
            amount = Mathf.RoundToInt(amount * 0.75f);

        Guard += amount;
    }

    public void Heal(int amount)
    {
        if (amount <= 0) return;
        SetHpInternal(HP + amount);
    }

    /// <summary>直接設定 HP（如復活）。</summary>
    public void SetHp(int amount) => SetHpInternal(amount);

    private void SetHpInternal(int value)
    {
        int before = HP;
        HP = Mathf.Clamp(value, 0, MaxHP);
        RefreshBar();
        if (before > 0 && HP == 0)
            Died?.Invoke();
    }

    private void RefreshBar()
    {
        if (hpBar != null) hpBar.value = HP;
    }
}
