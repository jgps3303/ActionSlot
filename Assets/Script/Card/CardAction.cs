using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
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
        if (actionBarManager.CurrentSlot + cardData.cost > actionBarManager.TotalSlot)
        {
            Debug.Log("Action Bar Full");
            return;
        }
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
                UseCard(enemies[0].enemyData);
            }
            else if (enemies.Count > 1)
            {
                StartCoroutine(WaitForEnemySelection());
            }
        }
        else if (cardData.cardTarget == CardTarget.ALL_ENEMY)
        {
            UseCard(null);
        }
        else
        {
            actionBarManager.ActionSlot.Add(this);
            actionBarManager.CurrentSlot += cardData.cost;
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

    public void action(PlayerData p, EnemyData e)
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

    private IEnumerator WaitForEnemySelection()
    {
        bool selected = false;
        EnemyData selectedEnemy = null;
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
                            selectedEnemy = enemyManager.enemyData;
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
        UseCard(selectedEnemy);
    }

    private void UseCard(EnemyData enemy)
    {
        actionBarManager.ActionSlot.Add(this);
        actionBarManager.CurrentSlot += cardData.cost;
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

        public IEnumerator PlayCard(PlayerData p, EnemyData e)
    {
        if (hasPlay & !playTwice) yield break;
        hasPlay = true;

        if (cardData.cardType == CardType.ATTACK && cardData.baseAttackTime > 1)
        {
            for (int i = 0; i < cardData.baseAttackTime; i++)
            {
                cardData.ApplyEffects(p, e);
                yield return new WaitForSeconds(0.2f);
            }
        }
        else
        {
            cardData.Use(p, e);
        }
        cardData.ResetInitialEffect(p, e);
        if (cardData.actionType == ActionType.CONSUMABLE)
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
