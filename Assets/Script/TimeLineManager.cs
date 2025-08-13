using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public class TimeLineManager : MonoBehaviour
{
    public RectTransform TimeLineRect;
    public GameObject playerIconPrefab;
    public GameObject enemyIconPrefab;
    public DeckManager DM; // 恢復 DeckManager 引用
    public ActionBarManager actionBarManager; // 恢復 ActionBarManager 引用
    public bool check = false;

    public List<RectTransform> icons = new List<RectTransform>();
    public List<float> speeds = new List<float>();
    public List<GameObject> iconOwners = new List<GameObject>();
    public List<float> accumulatedProgress = new List<float>();
    private List<float> nextProgressOffset = new List<float>(); // 儲存下次行動的進度偏移

    private float TimeLineLength;
    private bool isPaused = false;
    private GameObject currentTurnActor = null;
    private RectTransform currentTurnIcon = null;
    private bool hasReachedEnd = false;

    void Start()
    {
        TimeLineLength = TimeLineRect.rect.width;
        DM = FindAnyObjectByType<DeckManager>(); // 初始化 DeckManager
        actionBarManager = FindAnyObjectByType<ActionBarManager>(); // 初始化 ActionBarManager
        InitializeCharacters();
    }

    void InitializeCharacters()
    {
        // 初始化玩家
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player != null)
        {
            PlayerData playerData = player.GetComponent<PlayerData>();
            if (playerData != null)
            {
                CreateIcon(playerIconPrefab, playerData.speed, player);
            }
        }

        // 初始化所有敵人
        GameObject[] enemies = GameObject.FindGameObjectsWithTag("Enemy");
        foreach (GameObject enemy in enemies)
        {
            EnemyManager EM = enemy.GetComponent<EnemyManager>();
            if (EM != null && EM.enemyData != null)
            {
                CreateIcon(enemyIconPrefab, EM.enemyData.speed, enemy); // 先創建 ICON
                EM.enemyData.Initialize(enemy); // 然後生成血條
            }
        }
    }

    void CreateIcon(GameObject prefab, float speed, GameObject owner)
    {
        GameObject iconObj = Instantiate(prefab, TimeLineRect);
        RectTransform iconRect = iconObj.GetComponent<RectTransform>();
        iconRect.anchoredPosition = new Vector2(0, iconRect.anchoredPosition.y);

        icons.Add(iconRect);
        speeds.Add(speed);
        iconOwners.Add(owner);
        accumulatedProgress.Add(0f);
        nextProgressOffset.Add(0f); // 初始化下次進度偏移
    }

    public void RemoveIcon(GameObject owner)
    {
        int index = iconOwners.IndexOf(owner);
        if (index != -1)
        {
            Destroy(icons[index].gameObject); // 銷毀 ICON 遊戲對象
            icons.RemoveAt(index);
            speeds.RemoveAt(index);
            iconOwners.RemoveAt(index);
            accumulatedProgress.RemoveAt(index);
            nextProgressOffset.RemoveAt(index);
            Debug.Log("Removed ICON for: " + owner.name);
        }
    }

    void Update()
    {
        if (isPaused)
        {
            ActionStart();
            return;
        }

        UpdateIconsProgress();
    }

    public void Accept()
    {
        check = true;
    }

    public void ActionStart()
    {
        if (currentTurnActor != null && currentTurnActor.CompareTag("Player"))
        {
            if (check)
            {
                actionBarManager.action(); // 使用 ActionBarManager
                DM.EndTurn(); // 使用 DeckManager
                EndTurn();
            }
        }
    }

    void UpdateIconsProgress()
    {
        for (int i = 0; i < icons.Count; i++)
        {
            if (hasReachedEnd) return;

            if (iconOwners[i] == currentTurnActor) continue;

            float progress = speeds[i] * Time.deltaTime;
            accumulatedProgress[i] += progress;
            icons[i].anchoredPosition = new Vector2(
                TimeLineLength * Mathf.Clamp01(accumulatedProgress[i]),
                icons[i].anchoredPosition.y);
            if (accumulatedProgress[i] >= 1f && !hasReachedEnd)
            {
                hasReachedEnd = true;
                StartTurn(iconOwners[i], icons[i]);
                break;
            }
        }
    }

    void StartTurn(GameObject actor, RectTransform icon)
    {
        currentTurnActor = actor;
        currentTurnIcon = icon;
        isPaused = true;

        if (actor.CompareTag("Player"))
        {
            DM.StartTurn();
        }
        else if (actor.CompareTag("Enemy"))
        {
            Debug.Log("敵人回合開始，執行行動中...");
            StartCoroutine(EnemyActionCoroutine());
        }
    }

    IEnumerator EnemyActionCoroutine()
    {
        yield return StartCoroutine(ExecuteEnemyAction());
        EndTurn();
    }

    IEnumerator ExecuteEnemyAction()
    {
        EnemyManager em = currentTurnActor.GetComponent<EnemyManager>();
        if (em != null && em.enemyAI != null)
        {
            yield return em.enemyAI.Act(this, currentTurnIcon);
        }
        else
        {
            Debug.LogWarning("找不到 EnemyManager 或 AI，執行預設等待...");
            yield return new WaitForSeconds(0.5f);
        }
    }

    void EndTurn()
    {
        Debug.Log(currentTurnActor.name + " 回合結束！");

        int index = iconOwners.IndexOf(currentTurnActor);
        if (index != -1)
        {
            accumulatedProgress[index] -= 1f;
            accumulatedProgress[index] += nextProgressOffset[index]; // 應用下次進度偏移
            nextProgressOffset[index] = 0f; // 重置偏移
            icons[index].anchoredPosition = new Vector2(
                TimeLineLength * Mathf.Clamp01(accumulatedProgress[index]),
                icons[index].anchoredPosition.y);
        }

        // 回合結束時計算冷卻
        if (currentTurnActor.CompareTag("Player"))
        {
            PlayerData playerData = currentTurnActor.GetComponent<PlayerData>();
            if (playerData != null)
            {
                playerData.EffectTurnCountDown();
            }
        }
        else if (currentTurnActor.CompareTag("Enemy"))
        {
            EnemyManager em = currentTurnActor.GetComponent<EnemyManager>();
            if (em != null && em.enemyData != null)
            {
                em.enemyData.EffectTurnCountDown();
            }
        }

        currentTurnActor = null;
        currentTurnIcon = null;
        isPaused = false;
        hasReachedEnd = false;
        check = false;
    }

    public void AdvanceIcon(RectTransform icon, float percentage, bool isNextTurn = false)
    {
        int index = icons.IndexOf(icon);
        if (index != -1)
        {
            if (isNextTurn)
            {
                // 影響下次行動的起點
                nextProgressOffset[index] += percentage / 100f; // 正數提前，負數推遲
                nextProgressOffset[index] = Mathf.Clamp(nextProgressOffset[index], -1f, 1f); // 限制範圍 -100% 到 100%
                Debug.Log($"Set next turn offset for {iconOwners[index].name} to {nextProgressOffset[index]}");
            }
            else
            {
                // 即時調整當前進度
                accumulatedProgress[index] += percentage / 100f; // 正數提前，負數推遲
                accumulatedProgress[index] = Mathf.Clamp(accumulatedProgress[index], -1f, 1f); // 限制範圍 -100% 到 100%
                icons[index].anchoredPosition = new Vector2(
                    TimeLineLength * Mathf.Clamp01(accumulatedProgress[index]),
                    icons[index].anchoredPosition.y);
                Debug.Log($"Adjusted current progress for {iconOwners[index].name} to {accumulatedProgress[index]}");
            }
        }
    }

    public float GetProgress(GameObject owner)
    {
        int index = iconOwners.IndexOf(owner);
        return index != -1 ? accumulatedProgress[index] : 0f;
    }

    public void SetProgress(GameObject owner, float progress)
    {
        int index = iconOwners.IndexOf(owner);
        if (index != -1)
        {
            accumulatedProgress[index] = Mathf.Clamp(progress, -1f, 1f);
            icons[index].anchoredPosition = new Vector2(
                TimeLineLength * Mathf.Clamp01(accumulatedProgress[index]),
                icons[index].anchoredPosition.y);
        }
    }

    public bool IsActorInTurn(GameObject actor)
    {
        return currentTurnActor == actor;
    }
}