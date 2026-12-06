using System;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 玩家 / 敵人 / 召喚物的共用基底：HP（Health）、效果（EffectController）、速度、
/// 時間軸調整、灼傷結算、死亡事件都只寫在這裡一份。
/// </summary>
public abstract class Unit : MonoBehaviour, ISpeedProvider, ITurnHooks
{
    /// <summary>任何單位死亡時觸發（TimeLineManager 據此移除頭像、判定勝負）。</summary>
    public static event Action<Unit> AnyDied;

    /// <summary>場上所有單位（BattleHUD 用來顯示 HP / 格擋值 / buff）。</summary>
    public static readonly System.Collections.Generic.List<Unit> All = new System.Collections.Generic.List<Unit>();
    protected virtual void OnEnable() { if (!All.Contains(this)) All.Add(this); }
    protected virtual void OnDisable() { All.Remove(this); }

    public Slider Hpbar;
    public TimeLineManager timeLineManager;

    public Health health { get; private set; }
    public EffectController effects { get; private set; }
    public bool IsDead { get; private set; }

    protected abstract float BaseSpeed { get; }

    /// <summary>顯示名稱（時間軸提示等）。</summary>
    public virtual string DisplayName => name;
    /// <summary>血條相對單位的 Y 偏移（畫布座標）。</summary>
    protected virtual float HpBarYOffset => 50f;

    protected virtual void Awake()
    {
        // 先確保 EffectController 存在，Health.Awake 才抓得到它
        effects = GetComponent<EffectController>();
        if (effects == null) effects = gameObject.AddComponent<EffectController>();
        health = GetComponent<Health>();
        if (health == null) health = gameObject.AddComponent<Health>();
        health.Died += OnZeroHp;
    }

    protected TimeLineManager TL
    {
        get
        {
            if (timeLineManager == null) timeLineManager = FindAnyObjectByType<TimeLineManager>();
            return timeLineManager;
        }
    }

    // ---------- 速度 ----------
    /// <summary>速度下限：減速再多也不會停住或倒退。</summary>
    public const float MinSpeed = 1f;   // 速度尺度：玩家基準 100

    public virtual float GetSpeed()
    {
        float bonus = effects != null ? effects.Total(EffectController.EffectId.Speed) : 0f;
        return UnityEngine.Mathf.Max(MinSpeed, BaseSpeed + bonus);
    }

    // ---------- HP ----------
    public virtual void TakeDamage(int amount, GameObject attacker = null) => health.TakeDamage(amount, attacker);
    public void TakeDotDamage(int amount) => health.TakeDotDamage(amount);
    public void GainGuard(int amount) => health.GainGuard(amount);
    public void Heal(int amount) => health.Heal(amount);

    // ---------- 回合鉤子 ----------
    // 回合開始順序：灼傷結算 → 回合開始類期限倒數（速度）
    public virtual void OnTurnStart()
    {
        TickBurn();
        effects?.Tick(EffectDecay.TurnStart);
    }
    // 回合結束：回合結束類期限倒數
    public virtual void OnTurnEnd() => effects?.Tick(EffectDecay.TurnEnd);

    /// <summary>灼傷結算：造成等同層數的真實傷害；有 Ignite 只退 1 層，否則清空。</summary>
    public void TickBurn()
    {
        if (effects == null || !effects.Has(EffectController.EffectId.Burn)) return;
        int burnDamage = Mathf.RoundToInt(effects.Total(EffectController.EffectId.Burn));
        if (burnDamage > 0 && CompareTag("Enemy")) burnDamage += Relics.Stat("burn_bonus");   // 遺物：敵人灼傷加傷
        if (burnDamage > 0) health.TakeDotDamage(burnDamage);

        if (effects.Has(EffectController.EffectId.Ignite))
            effects.AdjustFirstValue(EffectController.EffectId.Burn, -1);
        else
            effects.Remove(EffectController.EffectId.Burn);
    }

    // ---------- 時間軸 ----------
    public void AdjustTimeLine(float percentage, bool isNextTurn = false)
    {
        var tl = TL;
        if (tl != null) tl.AdvanceOwner(gameObject, percentage, isNextTurn);
    }

    // ---------- 死亡 ----------
    /// <summary>HP 歸零時呼叫；子類別可覆寫（如召喚物的 Reborn）。</summary>
    protected virtual void OnZeroHp() => Die();

    public void Die()
    {
        if (IsDead) return;
        IsDead = true;
        AnyDied?.Invoke(this);
        OnDeath();
    }

    /// <summary>死亡後的清理（預設刪血條）。</summary>
    protected virtual void OnDeath()
    {
        if (Hpbar != null) Destroy(Hpbar.gameObject);
    }

    // ---------- 血條定位 ----------
    public void UpdateHpBarPosition(Transform t)
    {
        if (Hpbar == null || Camera.main == null) return;
        RectTransform hpRect = Hpbar.GetComponent<RectTransform>();
        RectTransform canvasRect = Hpbar.transform.parent != null ? Hpbar.transform.parent.GetComponent<RectTransform>() : null;
        if (hpRect == null || canvasRect == null) return;

        Vector3 viewportPos = Camera.main.WorldToViewportPoint(t.position + Vector3.down * 1.5f);
        Vector2 canvasSize = canvasRect.sizeDelta;
        hpRect.anchoredPosition = new Vector2(
            (viewportPos.x * canvasSize.x) - (canvasSize.x * 0.5f),
            (viewportPos.y * canvasSize.y) - (canvasSize.y * 0.5f) + HpBarYOffset);
    }
}
