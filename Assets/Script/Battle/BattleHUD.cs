using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// 測試用戰鬥 HUD（執行時生成，不需在場景擺放）：
/// - 每個單位下方：HP / 格擋值 + buff 方塊（純色＋短名＋數值，滑鼠移上顯示全名）
/// - 左下/右下：抽牌堆、棄牌堆、消耗堆按鈕（顯示張數，點擊列出內容）
/// 顏色在 CardStyle.csv（effect.*），文字在 Text.csv（effect.*.short / .name、ui.*）。
/// </summary>
public class BattleHUD : MonoBehaviour
{
    public static BattleHUD Instance { get; private set; }

    RectTransform root;                       // 根畫布
    readonly Dictionary<Unit, StatusView> views = new Dictionary<Unit, StatusView>();
    Text drawBtnText, discardBtnText, exhaustBtnText;
    Text slotText;                            // 行動槽：已用 / 本回合總數 + 骰子
    ActionBarManager abm;
    DiceManager dice;
    GameObject pilePanel;
    Text pileTitle, pileEmpty;
    RectTransform pileContent, previewSlot;
    ScrollRect pileScroll;
    RectTransform tooltip;
    // 行動順序面板
    RectTransform orderPanel, orderRow;
    Text orderHeader;
    bool orderExpanded = true;
    string orderSig;
    readonly List<SlotItem> orderItems = new List<SlotItem>();
    // 提示訊息
    Text toastText;
    float toastUntil;
    Text tooltipText;

    /// <summary>建立 HUD（掛在指定物件所在的根畫布上）。重複呼叫只會有一個。</summary>
    public static void Ensure(Transform anyUnderCanvas)
    {
        if (Instance != null || anyUnderCanvas == null) return;
        var canvas = anyUnderCanvas.GetComponentInParent<Canvas>();
        if (canvas == null) return;
        var rootRt = (RectTransform)canvas.rootCanvas.transform;
        var go = new GameObject("BattleHUD", typeof(RectTransform));
        go.layer = rootRt.gameObject.layer;
        var rt = (RectTransform)go.transform;
        rt.SetParent(rootRt, false);
        Stretch(rt);
        Instance = go.AddComponent<BattleHUD>();
        Instance.root = rootRt;
        Instance.Build();
    }

    void Build()
    {
        drawBtnText = PileButton("DrawPile", new Vector2(0, 0), new Vector2(24, 24), () => ShowPile(PileKind.Draw));
        // 行動槽顯示（抽牌堆按鈕上方）
        var slot = Child("ActionSlots", (RectTransform)transform);
        slot.anchorMin = slot.anchorMax = slot.pivot = new Vector2(0, 0);
        slot.sizeDelta = new Vector2(360, 76);
        slot.anchoredPosition = new Vector2(24, 84);
        var slotBg = slot.gameObject.AddComponent<Image>();
        slotBg.color = new Color32(25, 25, 30, 220); slotBg.raycastTarget = false;
        slotText = Label(slot, 22, TextAnchor.MiddleLeft, FontStyle.Bold);
        slotText.supportRichText = true;
        Stretch(slotText.rectTransform, new Vector2(14, 4), new Vector2(-10, -4));
        discardBtnText = PileButton("DiscardPile", new Vector2(1, 0), new Vector2(-24, 24), () => ShowPile(PileKind.Discard));
        exhaustBtnText = PileButton("ExhaustPile", new Vector2(1, 0), new Vector2(-24, 84), () => ShowPile(PileKind.Exhaust));
        BuildPilePanel();
        BuildOrderPanel();
        BuildToast();
        BuildTooltip();
    }

    void LateUpdate()
    {
        // 單位狀態
        foreach (var u in Unit.All)
            if (u != null && !views.ContainsKey(u)) views[u] = StatusView.Create(this, u);
        foreach (var dead in views.Keys.Where(k => k == null || !Unit.All.Contains(k)).ToList())
        {
            if (views[dead] != null) Destroy(views[dead].gameObject);
            views.Remove(dead);
        }
        foreach (var kv in views) kv.Value.Refresh(root);

        // 行動槽：■ 已用、□ 可用；骰子點數
        if (abm == null) abm = FindAnyObjectByType<ActionBarManager>();
        if (dice == null) dice = FindAnyObjectByType<DiceManager>();
        if (abm != null)
        {
            int total = abm.TotalSlot, used = abm.CurrentSlot;
            string boxes = new string('■', Mathf.Clamp(used, 0, 20)) + new string('□', Mathf.Clamp(total - used, 0, 20));
            string extra = abm.ExtraSlot + abm.turnExtraSlot + abm.turnBonusSlot > 0 ? Loc.Format("ui.extraSlots", "（含額外 {n}）", ("n", abm.ExtraSlot + abm.turnExtraSlot + abm.turnBonusSlot)) : "";
            string roll = dice != null && dice.lastRollFaces.Count > 0
                ? $"\n<size=16>{T("ui.dice")} " + string.Join("+", dice.lastRollFaces.Select(f => f.point)) + $" = {dice.totalPoint}</size>" : "";
            slotText.text = $"{T("ui.slots")} <color=#FFD54F>{boxes}</color> {used}/{total}{extra}{roll}";
        }

        // 牌堆張數
        var dm = DeckManager.Instance;
        if (dm != null && dm.currentDeck != null)
        {
            drawBtnText.text = $"{T("ui.drawPile")}  {dm.currentDeck.drawPile.Count + dm.currentDeck.forcedTop.Count}";
            discardBtnText.text = $"{T("ui.discardPile")}  {dm.currentDeck.throwPile.Count}";
            exhaustBtnText.text = $"{T("ui.exhaustPile")}  {dm.exhaustPile.Count + dm.consumable.Count}";
        }
        if (pilePanel.activeSelf && (Input.GetKeyDown(KeyCode.Escape) || Input.GetMouseButtonDown(1))) pilePanel.SetActive(false);
        if (Input.GetKeyDown(KeyCode.F9)) Loc.Cycle();   // 開發用：切換語言
        DebugKeys();
        RefreshOrderPanel();
        RefreshTimelinePreview();
        RefreshSceneButtons();
        if (toastText.gameObject.activeSelf && Time.unscaledTime > toastUntil) toastText.transform.parent.gameObject.SetActive(false);
    }

    // ---------- 牌堆預覽 ----------
    enum PileKind { Draw, Discard, Exhaust }

    void ShowPile(PileKind kind)
    {
        var dm = DeckManager.Instance;
        if (dm == null) return;
        var cards = new List<CardData>();
        string title;
        switch (kind)
        {
            case PileKind.Draw:
                cards.AddRange(dm.currentDeck.forcedTop); cards.AddRange(dm.currentDeck.drawPile);
                title = T("ui.drawPile"); break;
            case PileKind.Discard:
                cards.AddRange(dm.currentDeck.throwPile); title = T("ui.discardPile"); break;
            default:
                cards.AddRange(dm.exhaustPile);
                cards.AddRange(dm.consumable.Select(DeckManager.DataOf).Where(d => d != null));
                title = T("ui.exhaustPile"); break;
        }
        pileTitle.text = $"{title}（{cards.Count}）";
        pileEmpty.gameObject.SetActive(cards.Count == 0);

        // 清掉上次的內容
        for (int i = pileContent.childCount - 1; i >= 0; i--) Destroy(pileContent.GetChild(i).gameObject);
        ClearPreview();

        // 抽牌順序本來就是隨機：同名（含是否升級）歸成一張，右上標數量，不洩漏順序
        var groups = cards.GroupBy(c => (c.cardName, c.upgraded))
                          .OrderBy(g => g.First().cardType).ThenBy(g => g.First().cost).ThenBy(g => g.First().DisplayName);
        foreach (var g in groups) AddPileCell(g.First(), g.Count());
        pileScroll.verticalNormalizedPosition = 1f;

        pilePanel.SetActive(true);
        pilePanel.transform.SetAsLastSibling();
    }

    const float CellScale = 0.75f;

    void AddPileCell(CardData data, int count)
    {
        var cell = Child("Cell", pileContent);
        var cellImg = cell.gameObject.AddComponent<Image>();
        cellImg.color = new Color(0, 0, 0, 0);          // 透明但可接收滑鼠
        var c = cell.gameObject.AddComponent<PileCell>();
        c.hud = this; c.data = data;
        var card = CardView.CreateDisplay(data, cell);
        var crt = (RectTransform)card.transform;
        crt.anchorMin = crt.anchorMax = crt.pivot = new Vector2(0.5f, 0.5f);
        crt.anchoredPosition = Vector2.zero;
        crt.localScale = Vector3.one * CellScale;
        foreach (var g in card.GetComponentsInChildren<Graphic>()) g.raycastTarget = false;   // 交給 cell 接收
        if (count > 1)
        {
            var badge = Child("Count", cell);
            badge.anchorMin = badge.anchorMax = badge.pivot = new Vector2(1, 1);
            badge.sizeDelta = new Vector2(48, 30);
            badge.anchoredPosition = new Vector2(4, 4);
            var bimg = badge.gameObject.AddComponent<Image>();
            bimg.color = new Color32(255, 213, 79, 255); bimg.raycastTarget = false;
            var t = Label(badge, 20, TextAnchor.MiddleCenter, FontStyle.Bold);
            Stretch(t.rectTransform);
            t.color = Color.black; t.text = "×" + count;
        }
    }

    /// <summary>右側放大預覽（滑鼠移上或點擊格子）。</summary>
    void ShowPreview(CardData data)
    {
        ClearPreview();
        var card = CardView.CreateDisplay(data, previewSlot);
        var crt = (RectTransform)card.transform;
        crt.anchorMin = crt.anchorMax = crt.pivot = new Vector2(0.5f, 0.5f);
        crt.anchoredPosition = Vector2.zero;
        crt.localScale = Vector3.one * 1.45f;
        foreach (var g in card.GetComponentsInChildren<Graphic>()) g.raycastTarget = false;
    }

    void ClearPreview()
    {
        for (int i = previewSlot.childCount - 1; i >= 0; i--) Destroy(previewSlot.GetChild(i).gameObject);
    }

    class PileCell : MonoBehaviour, IPointerEnterHandler, IPointerClickHandler
    {
        public BattleHUD hud; public CardData data;
        public void OnPointerEnter(PointerEventData e) => hud.ShowPreview(data);
        public void OnPointerClick(PointerEventData e) => hud.ShowPreview(data);
    }

    static Color TypeColor(CardType t) =>
        CardDatabase.TryStyle("type." + t, out var st) && st.hasColor ? Color.Lerp(st.color, Color.white, 0.35f) : Color.white;

    void BuildPilePanel()
    {
        var dim = Child("PilePanel", (RectTransform)transform);
        Stretch(dim);
        var dimImg = dim.gameObject.AddComponent<Image>();
        dimImg.color = new Color(0, 0, 0, 0.6f);
        dim.gameObject.AddComponent<Button>().onClick.AddListener(() => pilePanel.SetActive(false));

        var box = Child("Box", dim);
        box.sizeDelta = new Vector2(1560, 900);
        box.gameObject.AddComponent<Image>().color = new Color32(30, 30, 36, 245);
        box.gameObject.AddComponent<Button>().transition = Selectable.Transition.None;   // 點盒子內不關閉

        pileTitle = Label(box, 32, TextAnchor.UpperLeft, FontStyle.Bold);
        Stretch(pileTitle.rectTransform, new Vector2(28, 0), new Vector2(-28, -18));
        var hint = Label(box, 16, TextAnchor.UpperRight);
        Stretch(hint.rectTransform, new Vector2(28, 0), new Vector2(-28, -26));
        hint.color = new Color(1, 1, 1, 0.5f);
        hint.text = T("ui.closeHint");

        // 左：可捲動的卡牌格
        var view = Child("Viewport", box);
        view.anchorMin = new Vector2(0, 0); view.anchorMax = new Vector2(0, 1); view.pivot = new Vector2(0, 0.5f);
        view.offsetMin = new Vector2(24, 24); view.offsetMax = new Vector2(24 + 1100, -72);
        view.gameObject.AddComponent<Image>().color = new Color(1, 1, 1, 0.03f);
        view.gameObject.AddComponent<RectMask2D>();
        pileContent = Child("Content", view);
        pileContent.anchorMin = new Vector2(0, 1); pileContent.anchorMax = new Vector2(1, 1); pileContent.pivot = new Vector2(0.5f, 1);
        pileContent.sizeDelta = Vector2.zero;
        var grid = pileContent.gameObject.AddComponent<GridLayoutGroup>();
        grid.cellSize = new Vector2(CardView.Width * CellScale + 8, CardView.Height * CellScale + 8);
        grid.spacing = new Vector2(12, 14);
        grid.padding = new RectOffset(12, 12, 12, 12);
        grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        grid.constraintCount = 6;
        pileContent.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        pileScroll = view.gameObject.AddComponent<ScrollRect>();
        pileScroll.content = pileContent; pileScroll.viewport = view;
        pileScroll.horizontal = false; pileScroll.scrollSensitivity = 40f;
        pileScroll.movementType = ScrollRect.MovementType.Clamped;

        pileEmpty = Label(view, 26, TextAnchor.MiddleCenter);
        Stretch(pileEmpty.rectTransform);
        pileEmpty.color = new Color(1, 1, 1, 0.5f);
        pileEmpty.text = T("ui.empty");

        // 右：放大預覽
        previewSlot = Child("Preview", box);
        previewSlot.anchorMin = new Vector2(1, 0); previewSlot.anchorMax = new Vector2(1, 1); previewSlot.pivot = new Vector2(1, 0.5f);
        previewSlot.offsetMin = new Vector2(-24 - 400, 24); previewSlot.offsetMax = new Vector2(-24, -72);
        var pvBg = previewSlot.gameObject.AddComponent<Image>();
        pvBg.color = new Color(1, 1, 1, 0.03f); pvBg.raycastTarget = false;

        pilePanel = dim.gameObject;
        pilePanel.SetActive(false);
    }

    Text PileButton(string name, Vector2 corner, Vector2 offset, UnityEngine.Events.UnityAction onClick)
    {
        var rt = Child(name, (RectTransform)transform);
        rt.anchorMin = rt.anchorMax = rt.pivot = corner;
        rt.sizeDelta = new Vector2(170, 48);
        rt.anchoredPosition = offset;
        rt.gameObject.AddComponent<Image>().color = new Color32(25, 25, 30, 220);
        rt.gameObject.AddComponent<Button>().onClick.AddListener(onClick);
        var t = Label(rt, 20, TextAnchor.MiddleCenter, FontStyle.Bold);
        Stretch(t.rectTransform);
        return t;
    }

    // ---------- 行動順序面板（手牌上方）----------
    const float OrderScale = 0.5f;

    void BuildOrderPanel()
    {
        orderPanel = Child("ActionOrder", (RectTransform)transform);
        orderPanel.anchorMin = orderPanel.anchorMax = orderPanel.pivot = new Vector2(0.5f, 0);
        orderPanel.sizeDelta = new Vector2(1100, 44);
        orderPanel.anchoredPosition = new Vector2(0, 360);

        // 標題列（點擊展開/收合）
        var header = Child("Header", orderPanel);
        header.anchorMin = header.anchorMax = header.pivot = new Vector2(0.5f, 0);
        header.sizeDelta = new Vector2(520, 40);
        header.anchoredPosition = Vector2.zero;
        header.gameObject.AddComponent<Image>().color = new Color32(25, 25, 30, 220);
        header.gameObject.AddComponent<Button>().onClick.AddListener(() => { orderExpanded = !orderExpanded; orderSig = null; });
        orderHeader = Label(header, 20, TextAnchor.MiddleCenter, FontStyle.Bold);
        orderHeader.supportRichText = true;
        Stretch(orderHeader.rectTransform);

        // 卡牌列
        orderRow = Child("Row", orderPanel);
        orderRow.anchorMin = orderRow.anchorMax = orderRow.pivot = new Vector2(0.5f, 0);
        orderRow.sizeDelta = new Vector2(1100, CardView.Height * OrderScale);
        orderRow.anchoredPosition = new Vector2(0, 48);
    }

    /// <summary>行動槽內容/順序/超支狀態有變才重建。</summary>
    void RefreshOrderPanel()
    {
        if (abm == null) return;
        var slot = abm.ActionSlot;
        bool interactive = !abm.IsExecuting && !abm.IsTargeting;
        var sb = new System.Text.StringBuilder();
        sb.Append(orderExpanded).Append(interactive).Append(abm.TotalSlot).Append(Loc.Version).Append('|');
        foreach (var a in slot) sb.Append(a != null ? a.GetInstanceID() : 0).Append(a != null && abm.IsOverBudgetCard(a) ? "!" : "").Append(',');
        string sig = sb.ToString();
        if (sig == orderSig) return;
        orderSig = sig;

        orderPanel.gameObject.SetActive(slot.Count > 0);
        string arrow = orderExpanded ? "▼" : "▲";
        string over = abm.IsOverBudget ? $"  <color=#FF6060>{T("ui.overBudgetShort", "超支")}</color>" : "";
        orderHeader.text = $"{T("ui.actionOrder", "行動順序")} {arrow}  {slot.Count}{T("ui.cards", "張")} · {abm.CurrentSlot}/{abm.TotalSlot}{over}";

        foreach (var it in orderItems) if (it != null) Destroy(it.gameObject);
        orderItems.Clear();
        orderRow.gameObject.SetActive(orderExpanded);
        if (!orderExpanded) return;

        for (int i = 0; i < slot.Count; i++)
        {
            if (slot[i] == null) continue;
            var item = SlotItem.Create(this, slot[i], i, abm.IsOverBudgetCard(slot[i]), interactive);
            orderItems.Add(item);
        }
        LayoutOrderItems(null);
    }

    float OrderSlotX(int i, int n) => (i - (n - 1) / 2f) * (CardView.Width * OrderScale + 14f);

    void LayoutOrderItems(SlotItem dragging)
    {
        for (int i = 0; i < orderItems.Count; i++)
            if (orderItems[i] != dragging)
                ((RectTransform)orderItems[i].transform).anchoredPosition = new Vector2(OrderSlotX(i, orderItems.Count), 0);
    }

    /// <summary>拖曳結束：依放開的位置決定新順序。</summary>
    void DropOrderItem(SlotItem item)
    {
        float x = ((RectTransform)item.transform).anchoredPosition.x;
        int newIndex = orderItems.Count(o => o != item && ((RectTransform)o.transform).anchoredPosition.x < x);
        abm.MoveInSlot(item.card, newIndex);
        orderSig = null;   // 重建
    }

    class SlotItem : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler, IPointerClickHandler
    {
        public CardAction card;
        BattleHUD hud; bool interactive;

        public static SlotItem Create(BattleHUD hud, CardAction card, int index, bool over, bool interactive)
        {
            var rt = Child("Slot" + (index + 1), hud.orderRow);
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0);
            rt.sizeDelta = new Vector2(CardView.Width * OrderScale, CardView.Height * OrderScale);
            var hit = rt.gameObject.AddComponent<Image>();
            hit.color = new Color(0, 0, 0, 0);
            var item = rt.gameObject.AddComponent<SlotItem>();
            item.card = card; item.hud = hud; item.interactive = interactive;
            rt.gameObject.AddComponent<CanvasGroup>();

            var view = CardView.CreateDisplay(card.cardData, rt);
            var crt = (RectTransform)view.transform;
            crt.anchorMin = crt.anchorMax = crt.pivot = new Vector2(0.5f, 0.5f);
            crt.anchoredPosition = Vector2.zero;
            crt.localScale = Vector3.one * OrderScale;
            view.GetComponent<CardView>().costWarning = over;
            foreach (var g in view.GetComponentsInChildren<Graphic>()) g.raycastTarget = false;

            // 順序編號（左上）＋超支紅框
            var num = Child("Order", rt);
            num.anchorMin = num.anchorMax = num.pivot = new Vector2(0, 1);
            num.sizeDelta = new Vector2(34, 34);
            num.anchoredPosition = new Vector2(-8, 8);
            var nimg = num.gameObject.AddComponent<Image>();
            nimg.color = over ? new Color32(220, 50, 50, 255) : new Color32(255, 213, 79, 255);
            nimg.raycastTarget = false;
            var t = Label(num, 20, TextAnchor.MiddleCenter, FontStyle.Bold);
            Stretch(t.rectTransform);
            t.color = Color.black; t.text = (index + 1).ToString();
            if (over)
            {
                var ol = view.AddComponent<Outline>();
                ol.effectColor = new Color(1, 0.2f, 0.2f); ol.effectDistance = new Vector2(6, 6);
            }
            return item;
        }

        public void OnBeginDrag(PointerEventData e)
        {
            if (!interactive) return;
            GetComponent<CanvasGroup>().blocksRaycasts = false;
            transform.SetAsLastSibling();
            transform.localScale = Vector3.one * 1.1f;
        }

        public void OnDrag(PointerEventData e)
        {
            if (!interactive) return;
            var row = hud.orderRow;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(row, e.position, e.pressEventCamera, out var local))
            {
                var rt = (RectTransform)transform;
                rt.anchoredPosition = new Vector2(local.x, 0);
            }
        }

        public void OnEndDrag(PointerEventData e)
        {
            if (!interactive) return;
            transform.localScale = Vector3.one;
            GetComponent<CanvasGroup>().blocksRaycasts = true;
            hud.DropOrderItem(this);
        }

        /// <summary>點擊（非拖曳）＝移出行動槽。</summary>
        public void OnPointerClick(PointerEventData e)
        {
            if (!interactive || e.dragging) return;
            hud.abm.RemoveFromSlot(card);
            hud.orderSig = null;
        }
    }

    // ---------- 場景按鈕（Reset / Accept）----------
    Text resetText, acceptText;
    Button acceptButton;
    bool buttonsFound;

    /// <summary>文字走多語言；確認出牌只在「玩家回合、行動槽有卡、格數不超支、非結算/選目標中」可按。</summary>
    void RefreshSceneButtons()
    {
        if (!buttonsFound)
        {
            buttonsFound = true;
            foreach (var b in FindObjectsByType<Button>(FindObjectsSortMode.None))
            {
                if (b.name == "Reset") resetText = b.GetComponentInChildren<Text>();
                else if (b.name == "Accept") { acceptButton = b; acceptText = b.GetComponentInChildren<Text>(); }
            }
        }
        if (resetText != null) resetText.text = T("ui.reset", "清空行動槽");
        if (acceptText != null) acceptText.text = T("ui.accept", "確認出牌");
        if (acceptButton != null && abm != null && timeline != null)
        {
            var actor = timeline.CurrentActor;
            bool playerTurn = actor != null && actor.CompareTag("Player");
            acceptButton.interactable = playerTurn && abm.ActionSlot.Count > 0 && !abm.IsOverBudget && !abm.IsExecuting && !abm.IsTargeting;
        }
    }

    // ---------- 時間軸預覽 ----------
    TimeLineManager timeline;
    string previewSig;
    readonly List<CardData.TimelineShift> previewShifts = new List<CardData.TimelineShift>();

    /// <summary>行動槽的卡（依出牌順序）＋滑鼠停留中的手牌，會怎麼推/拉時間軸 → 顯示虛影。</summary>
    void RefreshTimelinePreview()
    {
        if (timeline == null) timeline = FindAnyObjectByType<TimeLineManager>();
        if (timeline == null || abm == null) return;
        previewShifts.Clear();
        if (!abm.IsExecuting)
        {
            var p = FindAnyObjectByType<PlayerData>();
            foreach (var a in abm.ActionSlot)
                if (a != null) a.cardData.PreviewTimeline(p, abm.GetEnemyTarget(a), previewShifts);
            var h = CardAction.Hovered;
            if (h != null && !abm.ActionSlot.Contains(h))
            {
                // 尚未選目標：只有一隻敵人時就是它；多隻時無法預覽單體效果
                EnemyManager target = null;
                if (h.cardData.cardTarget == CardTarget.ENEMY)
                {
                    var live = CardAction.EnemySelector.GetAllEnemies().Where(x => x != null && !x.IsDead).ToList();
                    if (live.Count == 1) target = live[0];
                }
                h.cardData.PreviewTimeline(p, target, previewShifts);
            }
        }
        var sb = new System.Text.StringBuilder();
        foreach (var s in previewShifts) sb.Append(s.unit != null ? s.unit.GetInstanceID() : 0).Append(':').Append(s.percent).Append(s.nextTurn).Append(s.resetAll).Append(';');
        string sig = sb.ToString();
        if (sig == previewSig) return;
        previewSig = sig;
        timeline.ShowPreview(previewShifts);
    }

    // ---------- 測試快捷鍵（F5 勝利、F6 戰敗、F7 玩家 HP -10）----------
    void DebugKeys()
    {
        if (Input.GetKeyDown(KeyCode.F5))
        {
            foreach (var u in Unit.All.ToList())
                if (u is EnemyManager && !u.IsDead && u.health != null) u.health.SetHp(0);
            Toast("[測試] F5：擊殺所有敵人");
        }
        if (Input.GetKeyDown(KeyCode.F6))
        {
            var p = FindAnyObjectByType<PlayerData>();
            if (p != null && p.health != null) p.health.SetHp(0);
        }
        if (Input.GetKeyDown(KeyCode.F7))
        {
            var p = FindAnyObjectByType<PlayerData>();
            if (p != null && p.health != null) { p.health.SetHp(p.health.HP - 10); Toast($"[測試] F7：玩家 HP → {p.health.HP}"); }
        }
    }

    // ---------- 提示訊息 ----------
    void BuildToast()
    {
        var box = Child("Toast", (RectTransform)transform);
        box.anchorMin = box.anchorMax = box.pivot = new Vector2(0.5f, 1);
        box.sizeDelta = new Vector2(640, 54);
        box.anchoredPosition = new Vector2(0, -110);
        var bg = box.gameObject.AddComponent<Image>();
        bg.color = new Color32(160, 30, 30, 235); bg.raycastTarget = false;
        toastText = Label(box, 24, TextAnchor.MiddleCenter, FontStyle.Bold);
        Stretch(toastText.rectTransform);
        box.gameObject.SetActive(false);
    }

    /// <summary>畫面上方短暫提示（約 2 秒）。</summary>
    public static void Toast(string message)
    {
        if (Instance == null) { Debug.Log(message); return; }
        Instance.toastText.text = message;
        Instance.toastText.transform.parent.gameObject.SetActive(true);
        Instance.toastText.transform.parent.SetAsLastSibling();
        Instance.toastUntil = Time.unscaledTime + 2f;
    }

    // ---------- 提示框 ----------
    void BuildTooltip()
    {
        tooltip = Child("Tooltip", (RectTransform)transform);
        tooltip.pivot = new Vector2(0, 0);
        tooltip.sizeDelta = new Vector2(220, 64);
        var bg = tooltip.gameObject.AddComponent<Image>();
        bg.color = new Color32(15, 15, 20, 235);
        bg.raycastTarget = false;
        tooltipText = Label(tooltip, 16, TextAnchor.MiddleLeft);
        Stretch(tooltipText.rectTransform, new Vector2(10, 6), new Vector2(-10, -6));
        tooltip.gameObject.SetActive(false);
    }

    public void ShowTooltip(string text, Vector2 screenPos)
    {
        tooltipText.text = text;
        tooltip.gameObject.SetActive(true);
        tooltip.SetAsLastSibling();
        if (UIPos.TryScreenToCanvas(screenPos + new Vector2(14, 14), root, out var local))
            tooltip.position = root.TransformPoint(local);
    }

    public void HideTooltip() => tooltip.gameObject.SetActive(false);

    /// <summary>目前開著提示框的物件（它被隱藏/刪除時要一併收起，否則收不到滑鼠移出事件）。</summary>
    public Object TooltipOwner { get; set; }
    public void HideTooltipIfOwner(Object owner)
    {
        if (TooltipOwner == owner) { TooltipOwner = null; HideTooltip(); }
    }

    // ---------- 單位狀態列 ----------
    class StatusView : MonoBehaviour
    {
        Unit unit;
        Text hpText;
        RectTransform iconRow, hpFill, guardFill;
        readonly List<BuffIcon> icons = new List<BuffIcon>();
        BattleHUD hud;

        public static StatusView Create(BattleHUD hud, Unit u)
        {
            var rt = Child("Status_" + u.name, (RectTransform)hud.transform);
            rt.sizeDelta = new Vector2(220, 60);
            rt.pivot = new Vector2(0.5f, 1f);
            var v = rt.gameObject.AddComponent<StatusView>();
            v.unit = u; v.hud = hud;
            var bar = Child("HP", rt);
            bar.anchorMin = new Vector2(0, 1); bar.anchorMax = new Vector2(1, 1); bar.pivot = new Vector2(0.5f, 1);
            bar.sizeDelta = new Vector2(0, 26);
            var bg = bar.gameObject.AddComponent<Image>();
            bg.color = new Color(0.08f, 0.08f, 0.1f, 0.85f); bg.raycastTarget = false;
            // 紅色 HP 填充（左對齊，寬度＝HP 比例）
            v.hpFill = Child("Fill", bar);
            v.hpFill.anchorMin = new Vector2(0, 0); v.hpFill.anchorMax = new Vector2(1, 1);
            v.hpFill.offsetMin = new Vector2(2, 2); v.hpFill.offsetMax = new Vector2(-2, -2);
            var fill = v.hpFill.gameObject.AddComponent<Image>(); fill.color = new Color32(200, 55, 55, 255); fill.raycastTarget = false;
            // 格擋值：上方細藍條
            v.guardFill = Child("Guard", bar);
            v.guardFill.anchorMin = new Vector2(0, 1); v.guardFill.anchorMax = new Vector2(1, 1); v.guardFill.pivot = new Vector2(0, 1);
            v.guardFill.offsetMin = new Vector2(2, -7); v.guardFill.offsetMax = new Vector2(-2, -2);
            var gimg = v.guardFill.gameObject.AddComponent<Image>(); gimg.color = new Color32(110, 190, 255, 255); gimg.raycastTarget = false;
            v.hpText = Label(bar, 18, TextAnchor.MiddleCenter, FontStyle.Bold);
            v.hpText.gameObject.AddComponent<Outline>().effectColor = Color.black;
            v.hpText.supportRichText = true;
            Stretch(v.hpText.rectTransform);
            v.iconRow = Child("Buffs", rt);
            v.iconRow.anchorMin = new Vector2(0, 1); v.iconRow.anchorMax = new Vector2(1, 1); v.iconRow.pivot = new Vector2(0.5f, 1);
            v.iconRow.sizeDelta = new Vector2(0, 30);
            v.iconRow.anchoredPosition = new Vector2(0, -30);
            HideLegacyHpBar(u);
            return v;
        }

        /// <summary>單位原本的血條（Slider prefab）改由 HUD 顯示 → 隱藏，避免兩套疊在一起互相遮住。</summary>
        static void HideLegacyHpBar(Unit u)
        {
            if (u.Hpbar == null) return;
            Transform t = u.Hpbar.transform;
            // 往上找到「血條 prefab 的根」：父物件是單位本身，或父物件掛著 Canvas
            while (t.parent != null && t.parent != u.transform && t.parent.GetComponent<Canvas>() == null) t = t.parent;
            t.gameObject.SetActive(false);
        }

        public void Refresh(RectTransform canvasRt)
        {
            if (unit == null) return;
            // 跟著單位（畫面上的正下方）
            if (UIPos.TryCanvasLocal(unit.transform, canvasRt, out var local))
                transform.position = canvasRt.TransformPoint(local + new Vector2(0, -10));

            var h = unit.health;
            if (h != null)
            {
                float ratio = h.MaxHP > 0 ? Mathf.Clamp01((float)h.HP / h.MaxHP) : 0f;
                hpFill.anchorMax = new Vector2(ratio, 1);
                guardFill.gameObject.SetActive(h.Guard > 0);
                guardFill.anchorMax = new Vector2(h.MaxHP > 0 ? Mathf.Clamp01((float)h.Guard / h.MaxHP) : 0f, 1);
                hpText.text = $"{h.HP}/{h.MaxHP}" + (h.Guard > 0 ? $"  <color=#8FD3FF>◆{h.Guard}</color>" : "");
            }

            // buff 方塊
            var ids = unit.effects != null ? unit.effects.ActiveIds() : new List<EffectController.EffectId>();
            while (icons.Count < ids.Count) icons.Add(BuffIcon.Create(iconRow, hud));
            for (int i = 0; i < icons.Count; i++)
            {
                bool on = i < ids.Count;
                icons[i].gameObject.SetActive(on);
                if (!on) continue;
                ((RectTransform)icons[i].transform).anchoredPosition = new Vector2((i - (ids.Count - 1) / 2f) * 32f, 0);
                icons[i].Set(unit.effects, ids[i]);
            }
        }
    }

    class BuffIcon : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        Image bg; Text shortText, valueText;
        BattleHUD hud; string tip;
        EffectController.EffectId shown = (EffectController.EffectId)(-1);

        public static BuffIcon Create(RectTransform row, BattleHUD hud)
        {
            var rt = Child("Buff", row);
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1); rt.pivot = new Vector2(0.5f, 1);
            rt.sizeDelta = new Vector2(28, 28);
            var b = rt.gameObject.AddComponent<BuffIcon>();
            b.hud = hud;
            b.bg = rt.gameObject.AddComponent<Image>();
            b.shortText = Label(rt, 15, TextAnchor.MiddleCenter, FontStyle.Bold);
            Stretch(b.shortText.rectTransform);
            b.valueText = Label(rt, 12, TextAnchor.LowerRight, FontStyle.Bold);
            Stretch(b.valueText.rectTransform, new Vector2(0, -2), new Vector2(1, 0));
            var ol = b.valueText.gameObject.AddComponent<Outline>();
            ol.effectColor = Color.black;
            return b;
        }

        public void Set(EffectController ec, EffectController.EffectId id)
        {
            var def = EffectDefs.Get(id);
            if (shown != id)
            {
                shown = id;
                var sp = CardDatabase.TryStyle("effect." + id, out var st) ? CardDatabase.LoadSprite(st.image, "CardStyle") : null;
                bg.sprite = sp;
                bg.color = sp != null ? Color.white : (st.hasColor ? st.color : Color.gray);
                shortText.text = sp != null ? "" : T($"effect.{id}.short", id.ToString().Substring(0, 1));
            }
            string value;
            int dur = ec.Duration(id);
            if (def.kind == EffectKind.Duration) value = dur < 0 ? "∞" : dur.ToString();
            else
            {
                float total = ec.Total(id);
                value = id == EffectController.EffectId.Speed && total > 0 ? "+" + Mathf.RoundToInt(total) : Mathf.RoundToInt(total).ToString();
            }
            valueText.text = value;
            string name = T($"effect.{id}.name", id.ToString());
            string left = dur < 0 ? Loc.Get("ui.permanent", "永久") : Loc.Format("ui.turnsLeft", "剩餘 {n} 回合", ("n", dur));
            tip = def.kind == EffectKind.Duration ? $"{name}\n{left}"
                : $"{name} {value}" + (dur > 0 ? "\n" + Loc.Format("ui.someExpire", "（其中有效果 {n} 回合後到期）", ("n", dur)) : "");
        }

        public void OnPointerEnter(PointerEventData e) { hud.TooltipOwner = this; hud.ShowTooltip(tip, e.position); }
        public void OnPointerExit(PointerEventData e) => hud.HideTooltipIfOwner(this);
        // 效果結束時方塊被隱藏、單位死亡時被刪除：滑鼠還停在上面也不會有移出事件 → 主動收起提示框
        void OnDisable() { if (hud != null) hud.HideTooltipIfOwner(this); }
        void OnDestroy() { if (hud != null) hud.HideTooltipIfOwner(this); }
    }

    // ---------- 小工具 ----------
    static string T(string key, string fallback = null) => CardDatabase.Text(key, fallback ?? key);

    static RectTransform Child(string name, RectTransform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.layer = parent.gameObject.layer;
        var rt = (RectTransform)go.transform;
        rt.SetParent(parent, false);
        return rt;
    }

    static void Stretch(RectTransform rt, Vector2 min = default, Vector2 max = default)
    {
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = min; rt.offsetMax = max;
    }

    static Text Label(RectTransform parent, int size, TextAnchor align, FontStyle style = FontStyle.Normal)
    {
        var rt = Child("Text", parent);
        var t = rt.gameObject.AddComponent<Text>();
        t.font = CardView.UIFont;
        t.fontSize = size; t.alignment = align; t.fontStyle = style;
        t.color = Color.white; t.raycastTarget = false;
        t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Overflow;
        return t;
    }
}

/// <summary>畫布座標換算（同時支援 UI 物件與世界座標的 Sprite，Overlay / Camera 畫布皆可）。</summary>
public static class UIPos
{
    /// <summary>物件「底部中央」的螢幕座標：UI 物件用所屬畫布的攝影機，Sprite 等世界物件用主攝影機。</summary>
    public static Vector2 ScreenBottomCenter(Transform t)
    {
        if (t is RectTransform rt)
        {
            var c = new Vector3[4];
            rt.GetWorldCorners(c);
            var canvas = rt.GetComponentInParent<Canvas>();
            return RectTransformUtility.WorldToScreenPoint(CanvasCamera(canvas != null ? canvas.rootCanvas : null), (c[0] + c[3]) * 0.5f);
        }
        var sr = t.GetComponentInChildren<SpriteRenderer>();
        Vector3 world = sr != null ? new Vector3(sr.bounds.center.x, sr.bounds.min.y, sr.bounds.center.z) : t.position;
        return RectTransformUtility.WorldToScreenPoint(Camera.main, world);
    }

    /// <summary>物件底部中央 → 根畫布本地座標。</summary>
    public static bool TryCanvasLocal(Transform t, RectTransform canvasRt, out Vector2 local)
        => TryScreenToCanvas(ScreenBottomCenter(t), canvasRt, out local);

    /// <summary>畫布用來換算的攝影機（Overlay 畫布為 null）。</summary>
    public static Camera CanvasCamera(Canvas canvas)
    {
        if (canvas == null || canvas.renderMode == RenderMode.ScreenSpaceOverlay) return null;
        return canvas.worldCamera != null ? canvas.worldCamera : Camera.main;
    }

    public static bool TryScreenToCanvas(Vector2 screen, RectTransform canvasRt, out Vector2 local)
    {
        return RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRt, screen, CanvasCamera(canvasRt.GetComponent<Canvas>()), out local);
    }
}
