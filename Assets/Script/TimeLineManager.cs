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
    public ActionBarManager actionBarManager;
    public bool check = false;
    public PlayerData playerData;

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
        playerData = FindAnyObjectByType<PlayerData>();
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
            if (currentTurnActor == owner)
            {
                EndTurn();
            }

            Destroy(icons[index].gameObject);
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
                StartCoroutine(PlayerActionCoroutine());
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
            if (playerData.Effects.ContainsKey("PrimaryColor"))
            {
                int stacks = (int)playerData.Effects["PrimaryColor"].Sum(e => e.value);
                for (int i = 0; i < stacks; i++)
                    DM.AddRandomCardToHand();
            }

            if (playerData.Effects.ContainsKey("MasterOfBow"))
            {
                int stacks = (int)playerData.Effects["MasterOfBow"].Sum(e => e.value);
                for (int i = 0; i < stacks; i++)
                    DM.AddCardByNameContains("Shot");
            }
            DM.StartTurn();
            playerData.BurnDamageCount();


        }
        else if (actor.CompareTag("Enemy"))
        {
            StartCoroutine(EnemyActionCoroutine());
        }
        else if (actor.CompareTag("Summon"))
        {
            Debug.Log("summons get Turn");
            SummonData summonData = actor.GetComponent<SummonData>();
            if (summonData != null)
            {

                summonData.TurnStart();
            }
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
            em.enemyData.BurnDamageCount();
            if (em == null)
            {
                EndTurn();
                yield break;
            }

            if (em.enemyAI != null)
            {
                yield return em.enemyAI.Act(this, currentTurnIcon);
            }
            else
            {
                yield return new WaitForSeconds(0.5f);
            }
        }
    }

    void EndTurn()
    {
        if (currentTurnActor == null) return;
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
                accumulatedProgress[index] += percentage / 100f; // 正數提前，負數推遲
                accumulatedProgress[index] = Mathf.Clamp(accumulatedProgress[index], -1f, 1f); // 限制範圍 -100% 到 100%
                icons[index].anchoredPosition = new Vector2(
                    TimeLineLength * Mathf.Clamp01(accumulatedProgress[index]),
                    icons[index].anchoredPosition.y);
                Debug.Log($"Adjusted current progress for {iconOwners[index].name} to {accumulatedProgress[index]}");
            }
            icons[index].anchoredPosition = new Vector2(
            TimeLineLength * Mathf.Clamp01(accumulatedProgress[index]),
            icons[index].anchoredPosition.y);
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
    public void CreateSummonIcon(SummonData summon)
    {
        CreateIcon(summonIconPrefab, summon.speed, summon.gameObject);
    }
    private IEnumerator PlayerActionCoroutine()
    {
        // 等 ActionBarManager 播放所有卡片
        yield return StartCoroutine(actionBarManager.ExecuteActionsSequentially());

        // 等卡片播放完畢後再處理 Deck 與回合結束
        DM.EndTurn();
        EndTurn();
    }
}