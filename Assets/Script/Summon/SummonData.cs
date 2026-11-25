using UnityEngine;

public abstract class SummonData : Unit
{
    public string summonName;
    public float baseSpeed = 50f;
    public int MaxHp = 10;
    public PlayerData owner;

    public int CurrentHp => health != null ? health.HP : 0;
    public int Guard => health != null ? health.Guard : 0;
    public int CurrentMaxHp => health != null ? health.MaxHP : MaxHp;

    protected override float BaseSpeed => baseSpeed;
    public override string DisplayName => CardView.SummonLabel(this);
    protected override float HpBarYOffset => -100f;

    protected virtual void Start()
    {
        if (owner == null)
            owner = FindAnyObjectByType<PlayerData>();
    }

    public virtual void Initialize(GameObject self)
    {
        health.Init(MaxHp, Hpbar);
    }

    /// <summary>強制死亡（如召喚數滿被擠掉）；與 HP 歸零走同一流程（會觸發 Reborn）。</summary>
    public void Death() => OnZeroHp();

    protected override void OnZeroHp()
    {
        if (IsDead) return;
        if (effects.Has(EffectController.EffectId.Reborn))
        {
            health.SetHp(health.MaxHP / 2);
            effects.AdjustFirstValue(EffectController.EffectId.Reborn, -1);
            Debug.Log(gameObject + " revive");
            return;
        }

        // 遺言：基本觸發 1 次，玩家的 RiskingLife 每層 +1 次
        var ownerEc = owner != null ? owner.effects : null;
        int extra = ownerEc != null ? Mathf.RoundToInt(ownerEc.Total(EffectController.EffectId.RiskingLife)) : 0;
        for (int i = 0; i < 1 + extra; i++)
            OnDeathEffect();
        Die();
    }

    protected override void OnDeath()
    {
        base.OnDeath();
        if (owner != null) owner.RemoveSummon(this);
        Destroy(gameObject);
    }

    public abstract void TurnStart();
    public abstract void OnDeathEffect();
}
