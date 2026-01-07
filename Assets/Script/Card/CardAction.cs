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
        if (actionBarManager.ActionSlot.Count == 0)
        {
            isFirstSelectedCard = true;

            if (cardData.cardTarget != CardTarget.ENEMY && cardData.cardTarget != CardTarget.ALL_ENEMY)
            {
                cardData.InitialEffect(actionBarManager.p, null);
            }
        }
        if (cardData.cardTarget == CardTarget.ENEMY)
        {
            var enemies = EnemySelector.GetAllEnemies();
            if (enemies.Count == 1)
            {
                UseCard(enemies[0], realCost);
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
                            selectedEnemy = enemyManager;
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
