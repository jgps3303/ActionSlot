using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using System.Linq;

public class TimeLineManager : MonoBehaviour
{
    public RectTransform TimeLineRect;
    public GameObject playerIconPrefab;
    public GameObject enemyIconPrefab;
    public GameObject summonIconPrefab;

    public DeckManager DM;
    public DiceManager diceManager;
    public ActionBarManager actionBarManager;
    public bool check = false;

    public List<RectTransform> icons = new List<RectTransform>();
    public List<GameObject> iconOwners = new List<GameObject>();
    public List<float> accumulatedProgress = new List<float>();
    public List<float> nextProgressOffset = new List<float>();

    private float TimeLineLength;
    private bool isPaused = false;
    private GameObject currentTurnActor = null;
    private RectTransform currentTurnIcon = null;
    private bool hasReachedEnd = false;

    void Start()
    {
        TimeLineLength = TimeLineRect.rect.width;
        DM = FindAnyObjectByType<DeckManager>();
        actionBarManager = FindAnyObjectByType<ActionBarManager>();
        InitializeCharacters();
    }

    void InitializeCharacters()
    {
        // 玩家
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player != null)
        {
            CreateIcon(playerIconPrefab, player);
        }

        // 敵人
        GameObject[] enemies = GameObject.FindGameObjectsWithTag("Enemy");
        foreach (GameObject enemy in enemies)
        {
            EnemyManager EM = enemy.GetComponent<EnemyManager>();
            if (EM != null && EM.enemyData != null)
            {
                CreateIcon(enemyIconPrefab, enemy);
                EM.enemyData.Initialize(enemy); // 你目前的敵人血條初始化仍保留
            }
        }
    }

    void CreateIcon(GameObject prefab, GameObject owner)
    {
        GameObject iconObj = Instantiate(prefab, TimeLineRect);
        RectTransform iconRect = iconObj.GetComponent<RectTransform>();
        iconRect.anchoredPosition = new Vector2(0, iconRect.anchoredPosition.y);

        icons.Add(iconRect);
        iconOwners.Add(owner);
        accumulatedProgress.Add(0f);
        nextProgressOffset.Add(0f);
    }

    public void RemoveIcon(GameObject owner)
    {
        int index = iconOwners.IndexOf(owner);
        if (index != -1)
        {
            if (currentTurnActor == owner)
                EndTurn();

            Destroy(icons[index].gameObject);
            icons.RemoveAt(index);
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

    public void Accept() => check = true;

    public void ActionStart()
    {
        if (currentTurnActor != null && currentTurnActor.CompareTag("Player"))
        {
            if (check)
                StartCoroutine(PlayerActionCoroutine());
        }
    }

    float GetOwnerSpeed(GameObject owner)
    {
        // ✅ 新：從 owner 上的 ISpeedProvider 取速度（玩家用 PlayerData.GetSpeed / 或 SpeedStat）
        var sp = owner.GetComponent<ISpeedProvider>();
        if (sp != null) return sp.GetSpeed();

        // ✅ fallback：避免你還沒完全掛好元件就整個不動（之後可以移除）
        var pd = owner.GetComponent<PlayerData>();
        if (pd != null) return pd.baseSpeed; // 你新 PlayerData 是 baseSpeed

        var em = owner.GetComponent<EnemyManager>();
        if (em != null && em.enemyData != null) return em.enemyData.baseSpeed;

        var summon = owner.GetComponent<SummonData>();
        if (summon != null) return summon.baseSpeed;

        return 0f;
    }

    void UpdateIconsProgress()
    {
        for (int i = 0; i < icons.Count; i++)
        {
            if (hasReachedEnd) return;
            if (iconOwners[i] == currentTurnActor) continue;

            float speed = GetOwnerSpeed(iconOwners[i]);      // progress/s
            float progress = speed * Time.deltaTime;         // 本幀增加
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

        
        actor.GetComponent<ITurnHooks>()?.OnTurnStart();

        if (actor.CompareTag("Player"))
        {
            DM?.StartTurn();
            diceManager.Roll();
        }
        else if (actor.CompareTag("Enemy"))
        {
            StartCoroutine(EnemyActionCoroutine());
        }
        else if (actor.CompareTag("Summon"))
        {
            var summon = actor.GetComponent<SummonData>();
            summon?.TurnStart(); 
            EndTurn();
        }
    }

    IEnumerator EnemyActionCoroutine()
    {
        if (currentTurnActor == null)
        {
            EndTurn();
            yield break;
        }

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
            yield return new WaitForSeconds(0.5f);
        }
    }

    void EndTurn()
    {
        if (currentTurnActor == null) return;

        int index = iconOwners.IndexOf(currentTurnActor);
        if (index != -1)
        {
            accumulatedProgress[index] -= 1f;
            accumulatedProgress[index] += nextProgressOffset[index];
            nextProgressOffset[index] = 0f;

            icons[index].anchoredPosition = new Vector2(
                TimeLineLength * Mathf.Clamp01(accumulatedProgress[index]),
                icons[index].anchoredPosition.y);
        }

        // ✅ 新：回合結束一律交給 actor 自己做（倒數、performing、效果結束等）
        currentTurnActor.GetComponent<ITurnHooks>()?.OnTurnEnd();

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
                nextProgressOffset[index] += percentage / 100f;
                nextProgressOffset[index] = Mathf.Clamp(nextProgressOffset[index], -1f, 1f);
            }
            else
            {
                accumulatedProgress[index] += percentage / 100f;
                accumulatedProgress[index] = Mathf.Clamp(accumulatedProgress[index], -1f, 1f);
            }

            icons[index].anchoredPosition = new Vector2(
                TimeLineLength * Mathf.Clamp01(accumulatedProgress[index]),
                icons[index].anchoredPosition.y);
        }
    }
    public void ResetAllProgress(bool offsetCurrentTurnActor = false)
    {
        int count = Mathf.Min(icons.Count, accumulatedProgress.Count);
        for (int i = 0; i < count; i++)
        {
            accumulatedProgress[i] = 0f;
            if (i < nextProgressOffset.Count)
                nextProgressOffset[i] = 0f;

            var icon = icons[i];
            if (icon != null)
            {
                icon.anchoredPosition = new Vector2(0f, icon.anchoredPosition.y);
            }
        }

        if (offsetCurrentTurnActor && currentTurnActor != null)
        {
            int index = iconOwners.IndexOf(currentTurnActor);
            if (index != -1)
            {
                accumulatedProgress[index] = 1f;
                if (index < icons.Count && icons[index] != null)
                {
                    icons[index].anchoredPosition = new Vector2(
                        TimeLineLength * Mathf.Clamp01(accumulatedProgress[index]),
                        icons[index].anchoredPosition.y);
                }
            }
        }
    }


    public void CreateSummonIcon(SummonData summon)
    {
        CreateIcon(summonIconPrefab, summon.gameObject);
    }

    private IEnumerator PlayerActionCoroutine()
    {
        yield return StartCoroutine(actionBarManager.ExecuteActionsSequentially());
        DM?.EndTurn();
        EndTurn();
    }
}
