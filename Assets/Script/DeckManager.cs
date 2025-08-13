using System.Collections.Generic;
using UnityEngine;
using DG.Tweening;

public class DeckManager : MonoBehaviour
{
    public static DeckManager Instance;

    [SerializeField] private List<GameObject> mainDrawPile = new List<GameObject>();
    private DeckState mainDeck = new DeckState();

    [SerializeField] private List<SpecialDeckConfig> specialDeckConfigs = new List<SpecialDeckConfig>();

    private Dictionary<string, DeckState> specialDecks = new Dictionary<string, DeckState>();
    private Dictionary<string, List<GameObject>> specialDeckTemplates = new Dictionary<string, List<GameObject>>();

    public DeckState currentDeck;
    private string currentDeckType = "Main";

    public List<GameObject> consumable = new List<GameObject>();

    public RectTransform spawnPoint;
    public RectTransform startPoint;
    public Transform parentObject;
    public float handWidth = 1000f;
    public float cardWidth = 190f;
    public int extraTurnDraw;
    public int extraDraw;
    private const int HAND_LIMIT = 5;

    void Awake()
    {
        Instance = this;
        mainDeck.drawPile = new List<GameObject>(mainDrawPile);
        currentDeck = mainDeck;

        foreach (var config in specialDeckConfigs)
        {
            InitializeSpecialDeck(config.deckType, config.drawPile);
        }
    }

    void Start()
    {
        RefreshHand();
    }

    public void InitializeSpecialDeck(string deckType, List<GameObject> drawPile)
    {
        if (!specialDecks.ContainsKey(deckType))
        {
            specialDecks[deckType] = new DeckState { drawPile = new List<GameObject>(drawPile) };
            specialDeckTemplates[deckType] = new List<GameObject>(drawPile);
        }
    }

    public void AddCard(int count)
    {
        for (int i = 0; i < count; i++)
        {
            if (currentDeck.drawPile.Count == 0)
            {
                ResetDrawPile();
                if (currentDeck.drawPile.Count == 0) break;
            }
            if (currentDeck.drawPile.Count > 0)
            {
                int randomIndex = Random.Range(0, currentDeck.drawPile.Count);
                GameObject cardPrefab = currentDeck.drawPile[randomIndex];
                currentDeck.drawPile.RemoveAt(randomIndex);

                GameObject cardInstance = Instantiate(cardPrefab, startPoint.position, Quaternion.identity);
                cardInstance.SetActive(true);
                cardInstance.transform.SetParent(transform, false);

                CardDisplay identity = cardInstance.GetComponent<CardDisplay>();
                CardAction action = cardInstance.GetComponent<CardAction>();
                if (identity != null && action != null)
                {
                    CardData data = CardFactory.CreateCard(identity.cardName);
                    action.SetCardData(data);
                }

                RectTransform cardRectTransform = cardInstance.GetComponent<RectTransform>();
                cardRectTransform.anchoredPosition = startPoint.anchoredPosition;

                ResetCardState(cardInstance);

                currentDeck.hand.Add(cardInstance);
            }
        }
        RefreshHand();
    }

    private void ResetDrawPile()
    {
        if (currentDeckType == "Main")
        {
            currentDeck.drawPile = new List<GameObject>(mainDrawPile);
        }
        else
        {
            if (specialDeckTemplates.ContainsKey(currentDeckType))
            {
                currentDeck.drawPile = new List<GameObject>(specialDeckTemplates[currentDeckType]);
            }
        }
        currentDeck.throwPile.Clear();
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
        PlayerData playerData = FindAnyObjectByType<PlayerData>();
        if (playerData != null && playerData.shouldExitSpecialDeck)
        {
            ExitSpecialDeck(); // 切換回主牌組
            playerData.shouldExitSpecialDeck = false; // 重置旗標
        }

        AddCard(HAND_LIMIT + extraTurnDraw + extraDraw);
        extraTurnDraw = 0;
    }

    public void EndTurn()
    {
        foreach (Transform card in transform)
        {
            if (card.gameObject.activeSelf)
            {
                currentDeck.throwPile.Add(card.gameObject);
                Destroy(card.gameObject);
            }
        }
        currentDeck.hand.Clear();
    }

    public void EnterSpecialDeck(string deckType, GameObject usedCard)
    {
        if (currentDeckType == deckType || !specialDecks.ContainsKey(deckType)) return;

        if (usedCard != null)
        {
            currentDeck.throwPile.Add(usedCard);
            usedCard.SetActive(false);
            currentDeck.hand.Remove(usedCard);
            ResetCardState(usedCard);
            Destroy(usedCard);
        }

        var cardsToRemove = new List<GameObject>();
        foreach (GameObject card in currentDeck.hand)
        {
            if (card != null && card != usedCard)
            {
                cardsToRemove.Add(card);
            }
        }
        foreach (GameObject card in cardsToRemove)
        {
            card.SetActive(false);
            Destroy(card);
            currentDeck.hand.Remove(card);
        }

        specialDecks[deckType].drawPile = new List<GameObject>(specialDeckTemplates[deckType]);
        specialDecks[deckType].throwPile.Clear();
        specialDecks[deckType].hand.Clear();
        specialDecks[deckType].consumable.Clear();

        currentDeck = specialDecks[deckType];
        currentDeckType = deckType;

        AddCard(HAND_LIMIT);
    }

    public void ExitSpecialDeck()
    {
        if (currentDeckType == "Main") return;

        var cardsToRemove = new List<GameObject>();
        foreach (GameObject card in currentDeck.hand)
        {
            if (card != null)
            {
                cardsToRemove.Add(card);
            }
        }
        foreach (GameObject card in cardsToRemove)
        {
            card.SetActive(false);
            Destroy(card);
            currentDeck.hand.Remove(card);
        }

        mainDeck.drawPile = new List<GameObject>(mainDrawPile);
        mainDeck.throwPile.Clear();
        consumable = new List<GameObject>();
        currentDeck = mainDeck;
        currentDeckType = "Main";

        // 抽牌邏輯移到 StartTurn
    }
}
[System.Serializable]
public class DeckState
{
    public List<GameObject> drawPile = new List<GameObject>();
    public List<GameObject> throwPile = new List<GameObject>();
    public List<GameObject> hand = new List<GameObject>();
    public List<GameObject> consumable = new List<GameObject>();
}

[System.Serializable]
public class SpecialDeckConfig
{
    public string deckType;
    public List<GameObject> drawPile;
}