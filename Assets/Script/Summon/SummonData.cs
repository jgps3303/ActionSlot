using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public abstract class SummonData : MonoBehaviour
{
    public string summonName;
    public float baseSpeed = 0.5f;
    public int MaxHp = 10;
    public PlayerData owner;
    public TimeLineManager timeLineManager;
    public Slider Hpbar;
    private Health _health;
    private EffectController _effects;
    public int CurrentHp => _health != null ? _health.HP : 0;
    public int Guard => _health != null ? _health.Guard : 0;
    public int CurrentMaxHp => _health != null ? _health.MaxHP : MaxHp;

    protected virtual void Awake()
    {
        _health = GetComponent<Health>();
        if (_health == null) _health = gameObject.AddComponent<Health>();

        _effects = GetComponent<EffectController>();
        if (_effects == null) _effects = gameObject.AddComponent<EffectController>();
    }

    protected virtual void Start()
    {
        if (timeLineManager == null)
            timeLineManager = FindAnyObjectByType<TimeLineManager>();

        if (owner == null)
            owner = FindAnyObjectByType<PlayerData>();
    }

    public virtual void Initialize(GameObject self)
    {
        _health.Init(MaxHp, Hpbar);
    }

    public void TakeDamage(int amount, GameObject attacker = null)
    {
        _health.TakeDamage(amount, attacker);

        if (_health.HP <= 0)
            Death();
    }

    public void GainGuard(int amount)
    {
        _health.GainGuard(amount);
    }

    public void Heal(int amount)
    {
        _health.Heal(amount);
    }

    public void TakeDotDamage(int amount)
    {
        _health.TakeDotDamage(amount);
        if (_health.HP <= 0) Death();
    }

    public void Death()
    {
        var sec = GetComponent<EffectController>();
        if (sec.Has(EffectController.EffectId.Reborn))
        {
            _health.SetHp(_health.MaxHP / 2);
            sec.AdjustFirstValue(EffectController.EffectId.Reborn, -1);
            Debug.Log(gameObject + "revive");
            return;
        }
        var ec = owner.GetComponent<EffectController>();
        if (ec.Has(EffectController.EffectId.RiskingLife))
        {
            int triggerTimes = Mathf.RoundToInt(ec.Total(EffectController.EffectId.RiskingLife));
            for (int i = 0; i < triggerTimes + 1; i++)
            {
                OnDeathEffect();
            }
        }
        if (timeLineManager != null)
            timeLineManager.RemoveIcon(gameObject);
        if (owner != null)
            owner.RemoveSummon(this);
        Destroy(gameObject);
    }
    
    public abstract void TurnStart();
    public abstract void OnDeathEffect();

    public float GetSpeed()
    {
        float bonus = 0f;
        if (_effects != null)
            bonus = _effects.Total(EffectController.EffectId.Speed);

        return baseSpeed + bonus;
    }

    public void UpdateHpBarPosition(Transform t)
    {
        if (Hpbar == null) return;

        RectTransform hpRect = Hpbar.GetComponent<RectTransform>();
        if (hpRect == null) return;

        Vector3 viewportPos = Camera.main.WorldToViewportPoint(t.position + Vector3.down * 1.5f);
        RectTransform canvasRect = Hpbar.transform.parent.GetComponent<RectTransform>();
        if (canvasRect == null) return;

        Vector2 canvasSize = canvasRect.sizeDelta;
        Vector2 localPos = new Vector2(
            (viewportPos.x * canvasSize.x) - (canvasSize.x * 0.5f),
            (viewportPos.y * canvasSize.y) - (canvasSize.y * 0.5f) + -100f
        );
        hpRect.anchoredPosition = localPos;
    }

    public void AdjustTimeLine(float percentage, bool isNextTurn = false)
    {
        if (timeLineManager == null) return;

        int index = timeLineManager.iconOwners.IndexOf(gameObject);
        if (index != -1)
            timeLineManager.AdvanceIcon(timeLineManager.icons[index], percentage, isNextTurn);
    }
}
