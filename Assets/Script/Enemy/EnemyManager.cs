using UnityEngine;

public class EnemyManager : MonoBehaviour, ITurnHooks
{
    public EnemyData enemyData;
    public BaseEnemyAI enemyAI;
    public TimeLineManager timeLineManager; // 移動到 EnemyManager，Inspector 綁定

    void Awake()
    {
        enemyAI = GetComponent<BaseEnemyAI>();
    }

    void Start()
    {
        if (enemyData != null)
        {
            enemyData = Instantiate(enemyData); // 創建獨立副本
            enemyData.Initialize(gameObject); // 傳遞自身以便定位
            enemyData.timeLineManager = timeLineManager; // 動態設置 TimeLineManager

            var sp = GetComponent<SpeedStat>();
            if (sp != null) sp.baseSpeed = enemyData.baseSpeed;
        }
    }

    void Update()
    {
        if (enemyData != null && enemyData.CurrentHP <= 0)
        {
            RemoveFromTimeLine();
            Destroy(enemyData.Hpbar.gameObject); // 銷毀血條
            Destroy(gameObject); // 銷毀敵人
        }
    }

    private void RemoveFromTimeLine()
    {
        TimeLineManager timeLine = FindAnyObjectByType<TimeLineManager>();
        if (timeLine != null)
        {
            timeLine.RemoveIcon(gameObject); // 調用 TimeLineManager 的方法移除 ICON
        }
    }

    public void DealDamageToPlayer(int amount)
    {
        PlayerData player = GameObject.FindWithTag("Player")?.GetComponent<PlayerData>();
        int finalDamage = amount;
        var ec = GetComponent<EffectController>();
        if (ec.Has(EffectController.EffectId.Strength))
        {
            finalDamage += Mathf.RoundToInt(ec.Total(EffectController.EffectId.Strength));
        }
        if(ec.Has(EffectController.EffectId.Weak))
        {
            finalDamage = Mathf.RoundToInt(finalDamage * 0.75f);
        }
        if (player != null)
        {
            player.TakeDamage(finalDamage,gameObject);
        }
    }

    public void EndTurn()
    {
        if (enemyData != null)
        {
            enemyData?.TickEffects(gameObject);
        }
    }
    public void TakeDamage(int amount)
    {
        if (enemyData != null)
            enemyData.TakeDamage(gameObject, amount);
    }

    public void GainGuard(int amount)
    {
        if (enemyData != null)
            enemyData.GainGuard(gameObject, amount);
    }
    public void AdjustTimeLine(float percentage, bool isNextTurn = false)
    {
        if (enemyData != null)
            enemyData.AdjustTimeLine(gameObject, percentage, isNextTurn);
    }

    public void OnTurnStart()
    {
        enemyData?.ApplyBurn(gameObject);
    }

    public void OnTurnEnd()
    {
        enemyData?.TickEffects(gameObject);
    }
}