using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using DG.Tweening;
using System.Collections;

public class CardAction : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
{
    public int sortIndex;

    private CanvasGroup canvasGroup;
    public CardData cardData;
    public ActionBarManager actionBarManager;

    private bool isDragging;
    private bool isFirstSelectedCard = false;
    private bool hasPlay = false;
    public bool playTwice = false;
    private int cachedRealCost;

    void Awake()
    {
        actionBarManager = FindAnyObjectByType<ActionBarManager>();
    }

    void Start()
    {
        canvasGroup = GetComponent<CanvasGroup>();
    }

    public void Initialize()
    {
        canvasGroup.blocksRaycasts = true;
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (!isDragging)
        {
            transform.DOScale(1.5f, 0.05f);
            transform.SetAsLastSibling();
        }
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (!isDragging)
        {
            transform.DOScale(1.0f, 0f);
            transform.SetSiblingIndex(0);
        }
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        int realCost = actionBarManager.GetCardCost(cardData);
        if (actionBarManager.CurrentSlot + realCost > actionBarManager.TotalSlot)
        {
            Debug.Log("Action Bar Full");
            return;
        }
        cachedRealCost = realCost;
        canvasGroup.blocksRaycasts = false;

        // 第一張選擇的卡：如果不是指定敵人的卡，先做 InitialEffect
        if (actionBarManager.ActionSlot.Count == 0)
        {
            isFirstSelectedCard = true;

            if (cardData.cardTarget != CardTarget.ENEMY && cardData.cardTarget != CardTarget.ALL_ENEMY)
            {
                cardData.InitialEffect(actionBarManager.p, null);
            }
        }

        // 需要選敵
        if (cardData.cardTarget == CardTarget.ENEMY)
        {
            var enemies = EnemySelector.GetAllEnemies();
            if (enemies.Count == 1)
            {
                UseCard(enemies[0], realCost); // ✅ 直接用 EnemyManager
            }
            else if (enemies.Count > 1)
            {
                StartCoroutine(WaitForEnemySelection());
            }
        }
        else if (cardData.cardTarget == CardTarget.ALL_ENEMY)
        {
            UseCard(null, realCost);
        }
        else if (cardData.cardTarget == CardTarget.ALLY)
        {
            var summons = SummonSelector.GetAllSummons();
            if (summons.Count == 1)
            {
                UseCard(summons[0]);
            }
            else if (summons.Count > 1)
            {
                StartCoroutine(WaitForSummonSelection());
            }
        }
        else
        {
            actionBarManager.AddToActionSlot(this);
            actionBarManager.CurrentSlot += realCost;
        }
    }

    public void ResetInitialEffect()
    {
        cardData.ResetInitialEffect(actionBarManager.p, null);
    }

    public void SetCardData(CardData data)
    {
        cardData = data;
    }

    public void resetCanvasGroup()
    {
        canvasGroup.blocksRaycasts = true;
    }

    // ✅ 改：action 目標型別 EnemyManager
    public void action(PlayerData p, EnemyManager e)
    {
        cardData.Use(p, e);
    }

    public static class EnemySelector
    {
        public static List<EnemyManager> GetAllEnemies()
        {
            EnemyManager[] allEnemies = FindObjectsByType<EnemyManager>(FindObjectsSortMode.None);
            return new List<EnemyManager>(allEnemies);
        }
    }
    public static class SummonSelector
    {
        public static List<SummonData> GetAllSummons()
        {
            SummonData[] all = FindObjectsByType<SummonData>(FindObjectsSortMode.None);
            return new List<SummonData>(all);
        }
    }

    private IEnumerator WaitForEnemySelection()
    {
        bool selected = false;
        EnemyManager selectedEnemy = null;

        while (!selected)
        {
            if (Input.GetMouseButtonDown(0))
            {
                PointerEventData pointerData = new PointerEventData(EventSystem.current)
                {
                    position = Input.mousePosition
                };

                List<RaycastResult> results = new List<RaycastResult>();
                EventSystem.current.RaycastAll(pointerData, results);

                foreach (var result in results)
                {
                    GameObject go = result.gameObject;
                    if (go.CompareTag("Enemy"))
                    {
                        EnemyManager enemyManager = go.GetComponent<EnemyManager>();
                        if (enemyManager != null)
                        {
                            selectedEnemy = enemyManager; // ✅ 直接存 EnemyManager
                            selected = true;
                            break;
                        }
                    }
                }
            }
            yield return null;
        }

        if (isFirstSelectedCard)
        {
            cardData.InitialEffect(actionBarManager.p, selectedEnemy);
        }

        UseCard(selectedEnemy, cachedRealCost);
    }
    private IEnumerator WaitForSummonSelection()
    {
        bool selected = false;
        SummonData selectedSummon = null;

        while (!selected)
        {
            if (Input.GetMouseButtonDown(0))
            {
                PointerEventData pointerData = new PointerEventData(EventSystem.current)
                {
                    position = Input.mousePosition
                };
                List<RaycastResult> results = new List<RaycastResult>();
                EventSystem.current.RaycastAll(pointerData, results);

                foreach (var result in results)
                {
                    GameObject go = result.gameObject;

                    // 你召喚物如果沒有 tag "Summon"，就改用 GetComponentInParent
                    // 建議你召喚物本體 tag = "Summon"
                    if (go.CompareTag("Summon"))
                    {
                        selectedSummon = go.GetComponentInParent<SummonData>();
                        if (selectedSummon != null)
                        {
                            selected = true;
                            break;
                        }
                    }
                }
            }
            yield return null;
        }
        if (isFirstSelectedCard)
        {
            cardData.InitialEffect(actionBarManager.p, null);
        }

        UseCard(selectedSummon);
    }


    // ✅ 改：UseCard 收 EnemyManager
    private void UseCard(EnemyManager enemy, int realCost)
    {
        actionBarManager.AddToActionSlot(this);
        actionBarManager.CurrentSlot += realCost;
        canvasGroup.blocksRaycasts = false;

        if (cardData.cardTarget == CardTarget.ENEMY)
        {
            actionBarManager.SetEnemyTarget(this, enemy);
        }
        else if (cardData.cardTarget == CardTarget.ALL_ENEMY)
        {
            actionBarManager.SetEnemyTarget(this, null);
        }
    }
    private void UseCard(SummonData summon)
    {
        actionBarManager.ActionSlot.Add(this);
        actionBarManager.CurrentSlot += cardData.cost;
        canvasGroup.blocksRaycasts = false;

        actionBarManager.SetSummonTarget(this, summon);
    }

    

    public IEnumerator PlayCard(PlayerData p, EnemyManager e, SummonData s)
    {
        if (hasPlay & !playTwice) yield break;
        hasPlay = true;
        if (cardData.cardType == CardType.ATTACK && cardData.baseAttackTime > 1)
        {
            if (cardData.cardTarget == CardTarget.ALL_ENEMY)
            {
                // ALL_ENEMY 交給 Use() 一次處理（Use 本身已吃 baseAttackTime）
                cardData.Use(p, null);
            }
            else
            {
                for (int i = 0; i < cardData.baseAttackTime; i++)
                {
                    cardData.ApplyEffects(p, e);
                    yield return new WaitForSeconds(0.2f);
                }
            }
        }
        else
        {
            if (cardData.cardTarget == CardTarget.ALLY)
                cardData.UseS(p, s);
            else
                cardData.Use(p, e);
        }
        cardData.ResetInitialEffect(p, e);
        if (cardData.actionType == ActionType.CONSUMABLE || cardData.cardType == CardType.POWER)
        {
            var dm = p?.DM;
            if (dm != null)
            {
                dm.currentDeck.hand.Remove(gameObject);
                dm.consumable.Add(gameObject);
            }
            gameObject.SetActive(false);
        }
        Debug.Log("animation End");
    }
}
