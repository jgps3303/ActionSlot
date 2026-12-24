using System.Collections.Generic;
using UnityEngine;
using DG.Tweening;

public class DeckManager : MonoBehaviour
{
    public CardPrefabDB cardPrefabDB;
    public static DeckManager Instance;

    [SerializeField] public List<GameObject> MainDeck = new List<GameObject>();
    [Tooltip("用卡名配牌組（CardFactory 的 key，如 BasicShoot）。與 MainDeck 合併。")]
    public List<string> deckByName = new List<string>();
    [Header("測試")]
    [Tooltip("勾選：改用下方測試牌組（不使用 MainDeck / deckByName）")]
    public bool useTestDeck = false;
    [Tooltip("測試牌組（卡名）")]
    public List<string> testDeckByName = new List<string>();
    [Tooltip("測試牌組模式：每回合額外行動槽（冒險戰鬥不受影響）")]
    public int testExtraSlots = 3;
    [Tooltip("測試牌組模式：每回合額外抽牌（冒險戰鬥不受影響）")]
    public int testExtraDraw = 2;
    private DeckState mainDeck = new DeckState();
    public DeckState currentDeck;
    /// <summary>打出後消耗的手牌物件（已 SetActive(false)）。</summary>
    public List<GameObject> consumable = new List<GameObject>();
    /// <summary>本場戰鬥被消耗（移出牌組）的卡牌資料。</summary>
    public List<CardData> exhaustPile = new List<CardData>();
    private readonly List<CardData> _nextTurnCreateHand = new();
    [Header("Throw UI")]
    public GameObject throwUI;
    public GameObject confirmThrowButton;
    private List<GameObject> selectedToThrow = new List<GameObject>();
    private int requiredThrowCount = 0;
    /// <summary>正在選棄牌（期間手牌點擊＝選擇，不入槽）。</summary>
    public bool IsSelectingThrow { get; private set; }

    public RectTransform spawnPoint;
    public RectTransform startPoint;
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
        // 牌堆存「卡牌資料」（同一張卡的升級、佔用格數修改會跟著它在牌堆間移動），手牌才是 GameObject
        mainDeck.drawPile = new List<CardData>();
        if (RunManager.Active)
        {
            // 冒險中：牌組來自冒險存檔（每張都是新複本，本場戰鬥的升級不會寫回）
            mainDeck.drawPile = RunManager.Instance.State.BuildBattleDeck();
        }
        else if (useTestDeck)
        {
            AddByNames(testDeckByName, "testDeckByName");
            // 測試方便：多給行動槽與抽牌（只有測試牌組模式）
            if (!TryGetComponent<ActionBarManager>(out var abm)) abm = FindAnyObjectByType<ActionBarManager>();
            if (abm != null) abm.ExtraSlot += testExtraSlots;
            extraDraw += testExtraDraw;
            Debug.Log($"[DeckManager] 使用測試牌組（{mainDeck.drawPile.Count} 張，行動槽 +{testExtraSlots}、抽牌 +{testExtraDraw}）");
        }
        else
        {
            foreach (var prefab in MainDeck)
            {
                var display = prefab != null ? prefab.GetComponent<CardDisplay>() : null;
                var data = display != null ? CardFactory.CreateCard(display.cardName) : null;
                if (data != null) mainDeck.drawPile.Add(data);
                else Debug.LogError($"MainDeck 內的 {prefab?.name} 無法建立卡牌資料（CardDisplay.cardName 未在 CardFactory 註冊？）");
            }
            AddByNames(deckByName, "deckByName");
        }
        currentDeck = mainDeck;
    }

    private void AddByNames(List<string> names, string listName)
    {
        foreach (var id in names)
        {
            if (string.IsNullOrWhiteSpace(id)) continue;
            var data = CardFactory.CreateCard(id.Trim());
            if (data != null) mainDeck.drawPile.Add(data);
            else Debug.LogError($"{listName}：找不到卡牌「{id}」（請用 CardFactory 註冊的英文 key）");
        }
    }

    void Start()
    {
        RefreshHand();
    }
    public void AddCard(int count)
    {
        foreach (var data in TakeFromDeck(count)) SpawnToHand(data);
        RefreshHand();
    }

    /// <summary>從牌庫取出 count 張卡牌資料（規則同抽牌：先拿強制置頂，牌庫空了洗棄牌堆），不生成手牌。</summary>
    public List<CardData> TakeFromDeck(int count)
    {
        var list = new List<CardData>();
        for (int i = 0; i < count; i++)
        {
            if (currentDeck.forcedTop.Count == 0 && currentDeck.drawPile.Count == 0)
            {
                Shuffle();
                if (currentDeck.forcedTop.Count == 0 && currentDeck.drawPile.Count == 0) break;
            }

            CardData data;
            if (currentDeck.forcedTop.Count > 0)
            {
                int topIndex = currentDeck.forcedTop.Count - 1;
                data = currentDeck.forcedTop[topIndex];
                currentDeck.forcedTop.RemoveAt(topIndex);
            }
            else
            {
                int randomIndex = Random.Range(0, currentDeck.drawPile.Count);
                data = currentDeck.drawPile[randomIndex];
                currentDeck.drawPile.RemoveAt(randomIndex);
            }
            list.Add(data);
        }
        return list;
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

        // 手牌區＝畫布實際寬度扣掉左側 HUD、右側按鈕（不寫死 1920，換解析度/比例也排得下；放不下就重疊）
        GetHandZone(out float zoneMin, out float zoneMax, out float handY);
        float usable = Mathf.Min(handWidth, zoneMax - zoneMin) - CardView.Width;   // 第一張到最後一張中心的距離上限
        float spacing = cardCount > 1 ? Mathf.Min(cardWidth, Mathf.Max(0f, usable) / (cardCount - 1)) : 0f;
        float startX = (zoneMin + zoneMax) / 2f - (spacing * (cardCount - 1)) / 2;

        for (int i = 0; i < cardCount; i++)
        {
            RectTransform cardTransform = activeCards[i];
            var ca = cardTransform.GetComponent<CardAction>();
            float y = handY + (ca.IsHovered ? CardAction.HoverLift(handY, HandCanvasHeight) : 0f);
            ca.handX = startX + spacing * i;
            ca.moveTween?.Kill();
            ca.moveTween = cardTransform.DOAnchorPos(new Vector2(ca.handX, y), 0.5f).SetEase(Ease.OutQuad);
            ca.sortIndex = i;
        }
    }

    [Header("手牌區（自適應）")]
    [Tooltip("左側保留寬度（行動槽面板、抽牌堆）")] public float handLeftReserve = 420f;
    [Tooltip("右側保留寬度（清空/確認按鈕、棄牌堆）")] public float handRightReserve = 420f;   // 跟左邊一樣 → 手牌與行動槽都在畫面正中
    [Tooltip("手牌底邊離畫面底部的距離")] public float handBottomMargin = 31f;

    /// <summary>根畫布的高度（手牌座標以畫布中心為原點）。</summary>
    public float HandCanvasHeight
    {
        get
        {
            var c = GetComponentInParent<Canvas>();
            return c != null ? ((RectTransform)c.rootCanvas.transform).rect.height : 1080f;
        }
    }

    /// <summary>手牌可用的水平範圍與卡片中心高度（畫布中心為原點）。</summary>
    public void GetHandZone(out float zoneMin, out float zoneMax, out float handY)
    {
        var c = GetComponentInParent<Canvas>();
        var size = c != null ? ((RectTransform)c.rootCanvas.transform).rect.size : new Vector2(1920, 1080);
        zoneMin = -size.x / 2f + handLeftReserve;
        zoneMax = size.x / 2f - handRightReserve;
        handY = -size.y / 2f + handBottomMargin + CardView.Height / 2f;
    }

    public void StartTurn()
    {
        ResolveNextTurnCreateHand();
        DrawInnateCardsOnce();
        AddCard(HAND_LIMIT + extraTurnDraw + extraDraw + Relics.Stat("draw"));   // 遺物：每回合多抽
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
            var data = DataOf(card);
            // [虛無]：回合結束仍在手牌 → 消失；其餘進棄牌堆
            if (data != null && !data.HasTag(CardTag.Ethereal))
                Discard(data);
            Destroy(card);
        }
    }

    /// <summary>手牌物件上的卡牌資料。</summary>
    public static CardData DataOf(GameObject card)
    {
        var action = card != null ? card.GetComponent<CardAction>() : null;
        return action != null ? action.cardData : null;
    }

    /// <summary>卡牌資料進棄牌堆（清掉只屬於本回合的狀態，如鍛造的臨時升級）。</summary>
    public void Discard(CardData data)
    {
        if (data == null) return;
        data.ResetTempUpgrade();
        data.costMod = 0;
        currentDeck.throwPile.Add(data);
    }

    /// <summary>依卡牌資料生成手牌物件（prefab 只決定外觀，資料用傳入的這份）。</summary>
    private GameObject SpawnToHand(CardData data, bool refresh = false)
    {
        if (data == null) return null;
        // 目前所有卡都用暫代卡面（純色+文字）。有正式美術後改成「通用 prefab + 依卡名載入卡圖」。
        GameObject card = CardView.Create(data, transform);
        card.transform.position = startPoint.position;
        CardAction action = card.GetComponent<CardAction>();
        if (action != null) action.SetCardData(data);
        RectTransform rt = card.GetComponent<RectTransform>();
        if (rt != null) rt.anchoredPosition = startPoint.anchoredPosition;
        ResetCardState(card);
        currentDeck.hand.Add(card);
        if (refresh) RefreshHand();
        return card;
    }

    public void CreateCardInstance(CardData data) => SpawnToHand(data, refresh: true);

    /// <summary>可產生的卡牌 ID（沒有 prefab 的卡會用暫代卡面，所以全部都可以）。</summary>
    private List<string> PlayableCardIds() => new List<string>(CardFactory.GetAllCardIds());

    public void AddRandomCardToHand()
    {
        var keys = PlayableCardIds();
        if (keys.Count == 0) return;
        string randomKey = keys[Random.Range(0, keys.Count)];
        CardData newCard = CardFactory.CreateCard(randomKey);
        // PrimaryColor：佔用格數為1並擁有[消耗]
        newCard.cost = 1;
        newCard.actionType = ActionType.CONSUMABLE;
        Debug.Log("add" + newCard);
        CreateCardInstance(newCard);
    }

    /// <summary>從卡名以 suffix 結尾的卡中隨機加 1 張到手牌（"Song" → 三首歌；"Shoot" → 射擊卡）。</summary>
    public void AddCardByNameSuffix(string suffix, int? forcedCost = null)
    {
        var matched = PlayableCardIds().FindAll(k => k.EndsWith(suffix));
        if (matched.Count == 0) return;
        string chosen = matched[Random.Range(0, matched.Count)];
        CardData newCard = CardFactory.CreateCard(chosen);
        if (forcedCost.HasValue)
            newCard.cost = forcedCost.Value;
        CreateCardInstance(newCard);
    }

    /// <summary>
    /// 棄牌介面
    /// </summary>
    public void OpenThrowSelectUI(int count)
    {
        if (throwUI != null)
            throwUI.SetActive(true);
        if (confirmThrowButton != null)
            confirmThrowButton.SetActive(false);
        // 手牌不足時只要求棄掉全部手牌，避免確認鈕永遠不出現
        requiredThrowCount = Mathf.Min(count, currentDeck.hand.Count);
        selectedToThrow.Clear();
        if (requiredThrowCount <= 0)
        {
            CloseThrowSelect();
            return;
        }
        IsSelectingThrow = true;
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
                return;
            }
            selectedToThrow.Add(card);
            card.transform.localScale = Vector3.one * 1.1f;
        }
        if (confirmThrowButton != null)
            confirmThrowButton.SetActive(selectedToThrow.Count == requiredThrowCount);
    }
    /// <summary>
    /// 確認棄牌按鈕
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
            Discard(DataOf(card));
            Destroy(card);
        }
        CloseThrowSelect();
        StartCoroutine(RefreshHandNextFrame());
    }

    /// <summary>結束選棄牌：清狀態、關 UI、拔掉手牌上的選擇監聽（否則之後點卡仍會觸發選擇）。</summary>
    private void CloseThrowSelect()
    {
        foreach (GameObject card in currentDeck.hand)
        {
            if (card == null) continue;
            var button = card.GetComponent<UnityEngine.UI.Button>();
            if (button != null) button.onClick.RemoveAllListeners();
            card.transform.localScale = Vector3.one;
        }
        IsSelectingThrow = false;
        extraTurnThrow = 0;
        requiredThrowCount = 0;
        selectedToThrow.Clear();
        if (throwUI != null)
            throwUI.SetActive(false);
        if (confirmThrowButton != null)
            confirmThrowButton.SetActive(false);
    }
    private System.Collections.IEnumerator RefreshHandNextFrame()
    {
        yield return null;
        RefreshHand();
    }
    /// <summary>
    /// 回彈
    /// </summary>
    public void Bounce(GameObject usedCard)
    {
        if (usedCard == null) return;
        currentDeck.hand.Remove(usedCard);
        var data = DataOf(usedCard);
        if (data != null)
        {
            data.ResetTempUpgrade();
            data.costMod = 0;
            currentDeck.forcedTop.Add(data);
        }
        Destroy(usedCard);
    }
    public void DrawInnateCardsOnce()
    {
        if (_innateDealt) return;
        _innateDealt = true;
        var innate = currentDeck.drawPile.FindAll(d => d != null && d.HasTag(CardTag.Innate));
        foreach (var data in innate)
        {
            currentDeck.drawPile.Remove(data);
            SpawnToHand(data);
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
            CreateCardInstance(_nextTurnCreateHand[i]);
        }
        _nextTurnCreateHand.Clear();
    }

}

[System.Serializable]
public class DeckState
{
    public List<CardData> drawPile = new List<CardData>();    // 卡牌資料
    public List<CardData> throwPile = new List<CardData>();   // 卡牌資料
    public List<GameObject> hand = new List<GameObject>();    // 手牌物件
    public List<CardData> forcedTop = new List<CardData>();   // 強制置頂（最後加入者先抽）
}

