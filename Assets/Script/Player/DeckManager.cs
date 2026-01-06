using System.Collections.Generic;
using UnityEngine;
using DG.Tweening;

public class DeckManager : MonoBehaviour
{
    public CardPrefabDB cardPrefabDB;
    public static DeckManager Instance;

    [SerializeField] public List<GameObject> MainDeck = new List<GameObject>();
    [SerializeField] public List<GameObject> InbattleMainDrawPile = new List<GameObject>();
    private DeckState mainDeck = new DeckState();
    public DeckState currentDeck;
    public List<GameObject> consumable = new List<GameObject>();
    private readonly List<CardData> _nextTurnCreateHand = new();
    [Header("Throw UI")]
    public GameObject throwUI;
    public GameObject confirmThrowButton;
    private List<GameObject> selectedToThrow = new List<GameObject>();
    private int requiredThrowCount = 0;

    public RectTransform spawnPoint;
    public RectTransform startPoint;
    public Transform parentObject;
    public float handWidth = 1000f;
    public float cardWidth = 190f;
    public int extraTurnDraw;
    public int extraDraw;
    public int extraTurnThrow;
    public int extraThrow;
    private const int HAND_LIMIT = 5;
    private bool _innateDealt = false;

    void Awake()
    {
        if (cardPrefabDB == null) cardPrefabDB = GetComponent<CardPrefabDB>();
        if (cardPrefabDB == null) cardPrefabDB = gameObject.AddComponent<CardPrefabDB>();
        cardPrefabDB.Build();
        Instance = this;
        InbattleMainDrawPile = new List<GameObject>(MainDeck);
        mainDeck.drawPile = new List<GameObject>(InbattleMainDrawPile);
        currentDeck = mainDeck;
    }

    void Start()
    {
        RefreshHand();
    }
    public void AddCard(int count)
    {
        for (int i = 0; i < count; i++)
        {
            if (currentDeck.forcedTop.Count == 0 && currentDeck.drawPile.Count == 0)
            {
                Shuffle();
                if (currentDeck.forcedTop.Count == 0 && currentDeck.drawPile.Count == 0) break;
            }

            GameObject cardPrefab = null;

            if (currentDeck.forcedTop.Count > 0)
            {
                int topIndex = currentDeck.forcedTop.Count - 1;
                cardPrefab = currentDeck.forcedTop[topIndex];
                currentDeck.forcedTop.RemoveAt(topIndex);
            }
            else
            {
                int randomIndex = Random.Range(0, currentDeck.drawPile.Count);
                cardPrefab = currentDeck.drawPile[randomIndex];
                currentDeck.drawPile.RemoveAt(randomIndex);
            }

            if (cardPrefab == null) continue;

            GameObject card = Instantiate(cardPrefab, startPoint.position, Quaternion.identity, transform);

            CardDisplay identity = card.GetComponent<CardDisplay>();
            CardAction action = card.GetComponent<CardAction>();
            if (identity != null && action != null)
            {
                CardData data = CardFactory.CreateCard(identity.cardName);
                action.SetCardData(data);
            }

            RectTransform cardRectTransform = card.GetComponent<RectTransform>();
            cardRectTransform.anchoredPosition = startPoint.anchoredPosition;

            ResetCardState(card);

            currentDeck.hand.Add(card);
        }

        RefreshHand();
    }

    /// <summary>
    /// 洗牌
    /// </summary>
    public void Shuffle()
    {
        if (currentDeck.throwPile.Count > 0)
        {
            currentDeck.drawPile.AddRange(currentDeck.throwPile);
            currentDeck.throwPile.Clear();
        }
        for (int i = 0; i < currentDeck.drawPile.Count; i++)
        {
            int swapIndex = Random.Range(i, currentDeck.drawPile.Count);
            (currentDeck.drawPile[i], currentDeck.drawPile[swapIndex]) =
                (currentDeck.drawPile[swapIndex], currentDeck.drawPile[i]);
        }
    }

    private void ResetCardState(GameObject card)
    {
        CanvasGroup canvasGroup = card.GetComponent<CanvasGroup>();
        if (canvasGroup != null)
        {
            canvasGroup.blocksRaycasts = true;
            canvasGroup.interactable = true;
        }
        CardAction action = card.GetComponent<CardAction>();
        if (action != null)
        {
            action.sortIndex = 0;
        }
    }

    public void RefreshHand()
    {
        List<RectTransform> activeCards = new List<RectTransform>();
        foreach (RectTransform child in transform)
        {
            if (child.gameObject.activeSelf)
            {
                activeCards.Add(child);
            }
        }

        activeCards.Sort((a, b) => a.GetComponent<CardAction>().sortIndex.CompareTo(b.GetComponent<CardAction>().sortIndex));
        int cardCount = activeCards.Count;
        if (cardCount == 0) return;

        float spacing = Mathf.Min(cardWidth, handWidth / cardCount);
        float startX = spawnPoint.anchoredPosition.x - (spacing * (cardCount - 1)) / 2;

        for (int i = 0; i < cardCount; i++)
        {
            RectTransform cardTransform = activeCards[i];
            Vector3 newPosition = new Vector3(startX + spacing * i, spawnPoint.anchoredPosition.y, 0);
            cardTransform.DOAnchorPos(newPosition, 0.5f).SetEase(Ease.OutQuad);
            cardTransform.GetComponent<CardAction>().sortIndex = i;
        }
    }

    public void StartTurn()
    {
        ResolveNextTurnCreateHand();
        DrawInnateCardsOnce();
        AddCard(HAND_LIMIT + extraTurnDraw + extraDraw);
        extraTurnDraw = 0;
        int throwCount = extraTurnThrow + extraThrow;
        if (throwCount > 0)
        {
            OpenThrowSelectUI(throwCount);
        }
    }

    public void EndTurn()
    {
        var cardsToMove = new List<GameObject>(currentDeck.hand);
        foreach (GameObject card in cardsToMove)
        {
            currentDeck.hand.Remove(card);
            CardDisplay display = card.GetComponent<CardDisplay>();
            if (display != null)
            {
                GameObject prefab = cardPrefabDB.Get(display.cardName);
                if (prefab != null)
                {
                    currentDeck.throwPile.Add(prefab);
                }
            }

            Destroy(card);
        }
    }
    public void CreateCardInstance(CardData data)
    {
        GameObject prefab = cardPrefabDB.Get(data.cardName);
        if (prefab == null)
        {
            Debug.LogError($"Prefab for {data.cardName} not found in CardPrefabDB (name mismatch?)");
            return;
        }
        GameObject cardInstance = GameObject.Instantiate(prefab, startPoint.position, Quaternion.identity, transform);
        CardAction action = cardInstance.GetComponent<CardAction>();
        if (action != null) action.SetCardData(data);

        currentDeck.hand.Add(cardInstance);
        RefreshHand();
    }

    public void AddRandomCardToHand()
    {
        var keys = new List<string>(CardFactory.GetAllCardIds());
        string randomKey = keys[Random.Range(0, keys.Count)];
        CardData newCard = CardFactory.CreateCard(randomKey);
        newCard.cost = 1;
        newCard.actionType = ActionType.NORMAL;
        Debug.Log("add" + newCard);
        CreateCardInstance(newCard);
    }

    public void AddCardByNameContains(string keyword, int? forcedCost = null)
    {
        var keys = new List<string>(CardFactory.GetAllCardIds());
        var matched = keys.FindAll(k => k.Contains(keyword));
        if (matched.Count == 0) return;
        string chosen = matched[Random.Range(0, matched.Count)];
        CardData newCard = CardFactory.CreateCard(chosen);
        if (forcedCost.HasValue)
            newCard.cost = forcedCost.Value;
        CreateCardInstance(newCard);
    }

    /// <summary>
    /// 開啟棄牌選擇介面
    /// </summary>
    public void OpenThrowSelectUI(int count)
    {
        if (throwUI != null)
            throwUI.SetActive(true);

        if (confirmThrowButton != null)
            confirmThrowButton.SetActive(false);

        requiredThrowCount = count;
        selectedToThrow.Clear();

        // 為手牌綁定點擊事件
        foreach (GameObject card in currentDeck.hand)
        {
            var button = card.GetComponent<UnityEngine.UI.Button>();
            if (button == null)
                button = card.AddComponent<UnityEngine.UI.Button>();

            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(() => ToggleSelectCard(card));
        }
    }

    /// <summary>
    /// 切換卡牌選擇狀態
    /// </summary>
    private void ToggleSelectCard(GameObject card)
    {
        if (selectedToThrow.Contains(card))
        {
            selectedToThrow.Remove(card);
            card.transform.localScale = Vector3.one;
        }
        else
        {
            if (selectedToThrow.Count >= requiredThrowCount)
            {
                Debug.Log("已達上限，不能再選。");
                return;
            }
            selectedToThrow.Add(card);
            card.transform.localScale = Vector3.one * 1.1f;
        }

        if (confirmThrowButton != null)
            confirmThrowButton.SetActive(selectedToThrow.Count == requiredThrowCount);
    }
    /// <summary>
    /// 按下確認棄牌按鈕
    /// </summary>
    public void ConfirmThrowSelection()
    {
        if (selectedToThrow.Count < requiredThrowCount)
        {
            return;
        }

        ActionBarManager ABM = FindAnyObjectByType<ActionBarManager>();
        if (ABM != null)
            ABM.reset();

        foreach (GameObject card in selectedToThrow)
        {
            currentDeck.hand.Remove(card);
            CardDisplay display = card.GetComponent<CardDisplay>();

            if (display != null)
            {
                GameObject prefab = cardPrefabDB.Get(display.cardName);
                if (prefab != null)
                    currentDeck.throwPile.Add(prefab);
            }

            Destroy(card);
        }

        extraTurnThrow = 0;
        requiredThrowCount = 0;
        selectedToThrow.Clear();

        if (throwUI != null)
            throwUI.SetActive(false);

        if (confirmThrowButton != null)
            confirmThrowButton.SetActive(false);

        StartCoroutine(RefreshHandNextFrame());
    }
    private System.Collections.IEnumerator RefreshHandNextFrame()
    {
        yield return null;
        RefreshHand();
    }
    /// <summary>
    /// 回彈效果
    /// </summary>
    public void Bounce(GameObject usedCard)
    {
        if (usedCard == null) return;
        currentDeck.hand.Remove(usedCard);
        var display = usedCard.GetComponent<CardDisplay>();
        if (display == null)
        {
            Destroy(usedCard);
            return;
        }

        GameObject prefab = cardPrefabDB.Get(display.cardName);
        if (prefab != null)
        {
            currentDeck.forcedTop.Add(prefab);
        }
        Destroy(usedCard);
    }
    public void DrawInnateCardsOnce()
    {
        if (_innateDealt) return;
        _innateDealt = true;

        var innatePrefabs = new List<GameObject>();


        for (int i = 0; i < currentDeck.drawPile.Count; i++)
        {
            var prefab = currentDeck.drawPile[i];
            var display = prefab.GetComponent<CardDisplay>();
            var data = CardFactory.CreateCard(display.cardName);
            if (data != null && data.HasTag(CardTag.Innate))
                innatePrefabs.Add(prefab);
        }

        for (int i = 0; i < innatePrefabs.Count; i++)
        {
            var prefab = innatePrefabs[i];
            currentDeck.drawPile.Remove(prefab);
            GameObject card = Instantiate(prefab, startPoint.position, Quaternion.identity, transform);

            CardDisplay identity = card.GetComponent<CardDisplay>();
            CardAction action = card.GetComponent<CardAction>();
            if (identity != null && action != null)
            {
                CardData data = CardFactory.CreateCard(identity.cardName);
                action.SetCardData(data);
            }

            RectTransform rt = card.GetComponent<RectTransform>();
            if (rt != null) rt.anchoredPosition = startPoint.anchoredPosition;

            ResetCardState(card);
            currentDeck.hand.Add(card);

        }

        RefreshHand();
    }
    public void QueueCreateCardToHandNextTurn(CardData data)
    {
        if (data == null) return;
        _nextTurnCreateHand.Add(data);
    }
    private void ResolveNextTurnCreateHand()
    {
        if (_nextTurnCreateHand.Count == 0) return;

        for (int i = 0; i < _nextTurnCreateHand.Count; i++)
        {
            CreateCardInstance(_nextTurnCreateHand[i]); // 你現成就有：直接生成一張卡到手牌
        }

        _nextTurnCreateHand.Clear();
    }

}

[System.Serializable]
public class DeckState
{
    public List<GameObject> drawPile = new List<GameObject>();
    public List<GameObject> throwPile = new List<GameObject>();
    public List<GameObject> hand = new List<GameObject>();
    public List<GameObject> forcedTop = new List<GameObject>();
}

