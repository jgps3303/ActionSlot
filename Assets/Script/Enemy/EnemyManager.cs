using UnityEngine;

public class EnemyManager : MonoBehaviour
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
            enemyData = ScriptableObject.Instantiate(enemyData); // 創建獨立副本
            enemyData.Initialize(gameObject); // 傳遞自身以便定位
            enemyData.timeLineManager = timeLineManager; // 動態設置 TimeLineManager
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
        if (player != null)
        {
            player.TakeDamage(amount);
        }
    }

    public void EndTurn()
    {
        if (enemyData != null)
        {
            enemyData.EffectTurnCountDown();
        }
    }
}