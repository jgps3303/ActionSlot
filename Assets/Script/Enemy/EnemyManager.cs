using UnityEngine;
using UnityEngine.UI;

public class EnemyManager : Unit
{
    public EnemyData enemyData;
    public BaseEnemyAI enemyAI;
    /// <summary>Enemies.csv 的 id（由 EncounterSpawner 設定；場景測試敵人為空）。</summary>
    public string enemyId;
    /// <summary>首領（首領遭遇生成的本體；召喚出來的小怪不算）：時間軸頭像較大、金框。</summary>
    public bool isBoss;
    public override string DisplayName =>
        !string.IsNullOrEmpty(enemyId) ? Loc.Get($"enemy.{enemyId}.name", enemyId) : CardView.EnemyLabel(this);

    public int CurrentHP => health != null ? health.HP : 0;
    public int Guard => health != null ? health.Guard : 0;

    protected override float BaseSpeed => enemyData != null ? enemyData.baseSpeed : 0f;

    protected override void Awake()
    {
        base.Awake();
        enemyAI = GetComponent<BaseEnemyAI>();
        health.Init(enemyData != null ? enemyData.MaxHp : 1);
    }

    void Start()
    {
        CreateHpBar();
        health.Init(enemyData != null ? enemyData.MaxHp : 1, Hpbar);
        UpdateHpBarPosition(transform);
    }

    private void CreateHpBar()
    {
        if (Hpbar != null) return;
        GameObject prefab = Resources.Load<GameObject>("Prefab/Battle/HpBar_Enemy");
        Canvas canvas = FindAnyObjectByType<Canvas>();
        if (prefab == null || canvas == null) return;
        GameObject bar = Instantiate(prefab, canvas.transform);
        Hpbar = bar.GetComponentInChildren<Slider>();
    }

    public void DealDamageToPlayer(int amount)
    {
        PlayerData player = FindAnyObjectByType<PlayerData>();
        if (player != null)
            player.TakeDamage(Combat.Outgoing(this, amount), gameObject);
    }

    protected override void OnDeath()
    {
        base.OnDeath();
        Destroy(gameObject);
    }
}
