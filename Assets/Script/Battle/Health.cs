using UnityEngine;
using UnityEngine.UI;

public class Health : MonoBehaviour
{
    public int MaxHP { get; private set; }
    public int HP { get; private set; }
    public int Guard { get; private set; }

    private Slider hpBar;
    private EffectController effects;

    void Awake()
    {
        effects = GetComponent<EffectController>();
    }

    public void Init(int maxHp, Slider bar = null)
    {
        MaxHP = maxHp;
        HP = maxHp;
        Guard = 0;

        hpBar = bar;
        if (hpBar != null)
        {
            hpBar.maxValue = MaxHP;
            hpBar.value = HP;
        }
    }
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
            HP = Mathf.Max(0, HP - over);
        }
        if (hpBar != null)
            hpBar.value = HP;
        if (effects.Has(EffectController.EffectId.FireArmor))
        {
            var aec = attacker.GetComponent<EffectController>();
            int stack = Mathf.RoundToInt(effects.Total(EffectController.EffectId.FireArmor));
            aec.Apply(EffectController.EffectId.Burn, stack*5, -1, BuffStackType.StackValue);
        }
    }
    public void TakeDotDamage(int amount)
    {
        if (amount <= 0) return;
        HP = Mathf.Max(0, HP - amount);
        if (hpBar != null) hpBar.value = HP;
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

        HP = Mathf.Min(MaxHP, HP + amount);

        if (hpBar != null)
            hpBar.value = HP;
    }
    public void SetHp(int amount)
    {
        if (hpBar != null)
            hpBar.value = amount;
    }
}
