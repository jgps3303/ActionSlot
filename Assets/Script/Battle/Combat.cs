using UnityEngine;

/// <summary>
/// 傷害計算的唯一入口。
/// 攻擊方修正（力量、虛弱）在 Outgoing；受擊方修正（易傷、弱點、護甲、火焰護甲）在 Health.TakeDamage。
/// </summary>
public static class Combat
{
    public const float WeakMultiplier = 0.75f;

    /// <summary>攻擊方輸出傷害：基礎值 + 力量，虛弱時 ×0.75。</summary>
    public static int Outgoing(Component attacker, int baseDamage)
    {
        if (attacker == null) return baseDamage;
        var ec = attacker.GetComponent<EffectController>();
        if (ec == null) return baseDamage;

        int dmg = baseDamage + Mathf.RoundToInt(ec.Total(EffectController.EffectId.Strength));
        if (ec.Has(EffectController.EffectId.Weak))
            dmg = Mathf.RoundToInt(dmg * WeakMultiplier);
        return Mathf.Max(0, dmg);
    }
}
