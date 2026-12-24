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
    Text pileTitle, pileEmpty, pileHint;
    /// <summary>選牌模式（回溯、水銀鏡）：非 null 時點格子＝選這張，不能關閉面板。</summary>
    System.Action<CardData> pickCallback;
    RectTransform pileContent, previewSlot;
    ScrollRect pileScroll;
    RectTransform tooltip;
    // 行動順序面板
    RectTransform orderPanel, orderRow;
    Text orderHeader;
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
        PaperUI.Panel(slotBg, PaperUI.Paper); slotBg.raycastTarget = false;
        slotText = Label(slot, 22, TextAnchor.MiddleLeft, FontStyle.Bold);
        slotText.supportRichText = true; PaperUI.InkText(slotText);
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
            int bonus = abm.ExtraSlot + abm.turnExtraSlot + abm.turnBonusSlot;
            string extra = bonus > 0 ? Loc.Format("ui.extraSlots", "（含額外 {n}）", ("n", bonus))
                         : bonus < 0 ? Loc.Format("ui.lessSlots", "（被減少 {n}）", ("n", -bonus)) : "";   // 敵人的 slot_down
            string roll = dice != null && dice.lastRollFaces.Count > 0
                ? $"\n<size=16>{T("ui.dice")} " + string.Join("+", dice.lastRollFaces.Select(f => f.point)) + $" = {dice.totalPoint}</size>" : "";
            // 格子改在手牌上方的行動槽列顯示；這裡只留本回合總數與骰子
            slotText.text = $"{T("ui.slots")} {total}{extra}{roll}";
        }

        // 牌堆張數
        var dm = DeckManager.Instance;
        if (dm != null && dm.currentDeck != null)
        {
            drawBtnText.text = $"{T("ui.drawPile")}  {dm.currentDeck.drawPile.Count + dm.currentDeck.forcedTop.Count}";
            discardBtnText.text = $"{T("ui.discardPile")}  {dm.currentDeck.throwPile.Count}";
            exhaustBtnText.text = $"{T("ui.exhaustPile")}  {dm.exhaustPile.Count + dm.consumable.Count}";
        }
        if (pilePanel.activeSelf && pickCallback == null && (Input.GetKeyDown(KeyCode.Escape) || Input.GetMouseButtonDown(1))) pilePanel.SetActive(false);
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
        if (dm == null || pickCallback != null) return;
        pileHint.text = T("ui.closeHint");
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

    // ---------- 選牌（卡牌效果要玩家選一張：回溯、水銀鏡） ----------
    public static bool IsPicking => Instance != null && Instance.pickCallback != null;
    /// <summary>牌堆／選牌面板開著（其他覆蓋式面板如練成素材要讓開）。</summary>
    public static bool PileOpen => Instance != null && Instance.pilePanel != null && Instance.pilePanel.activeSelf;

    /// <summary>打開選牌面板（每張分開列出，不歸併）。沒有可選的牌回傳 false（不會呼叫 onPick）。
    /// 出牌結算會等到選完（ActionBarManager 看 IsPicking）。</summary>
    public static bool PickCard(List<CardData> cards, string title, System.Action<CardData> onPick)
    {
        cards = cards?.Where(c => c != null).ToList();
        if (Instance == null || onPick == null || cards == null || cards.Count == 0) return false;
        var h = Instance;
        h.pileTitle.text = title;
        h.pileHint.text = Loc.Get("ui.pickHint", "點選一張行動卡");
        h.pileEmpty.gameObject.SetActive(false);
        for (int i = h.pileContent.childCount - 1; i >= 0; i--) Destroy(h.pileContent.GetChild(i).gameObject);
        h.ClearPreview();
        foreach (var c in cards) h.AddPileCell(c, 1);
        h.pileScroll.verticalNormalizedPosition = 1f;
        h.pickCallback = onPick;
        h.pilePanel.SetActive(true);
        h.pilePanel.transform.SetAsLastSibling();
        return true;
    }

    /// <summary>選定（格子點擊；測試時也可直接呼叫）。</summary>
    public static void Pick(CardData data)
    {
        if (Instance == null || Instance.pickCallback == null) return;
        var cb = Instance.pickCallback;
        Instance.pickCallback = null;
        Instance.pilePanel.SetActive(false);
        cb(data);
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
            PaperUI.Panel(bimg, PaperUI.Gold); bimg.raycastTarget = false;
            var t = Label(badge, 20, TextAnchor.MiddleCenter, FontStyle.Bold);
            Stretch(t.rectTransform);
            PaperUI.InkText(t); t.text = "×" + count;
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
        public void OnPointerClick(PointerEventData e)
        {
            if (hud.pickCallback != null) Pick(data);
            else hud.ShowPreview(data);
        }
    }

    static Color TypeColor(CardType t) =>
        CardDatabase.TryStyle("type." + t, out var st) && st.hasColor ? Color.Lerp(st.color, Color.white, 0.35f) : Color.white;

    void BuildPilePanel()
    {
        var dim = Child("PilePanel", (RectTransform)transform);
        Stretch(dim);
        var dimImg = dim.gameObject.AddComponent<Image>();
        dimImg.color = new Color(0, 0, 0, 0.6f);
        dim.gameObject.AddComponent<Button>().onClick.AddListener(() => { if (pickCallback == null) pilePanel.SetActive(false); });

        var box = Child("Box", dim);
        box.sizeDelta = new Vector2(1560, 900);
        PaperUI.Panel(box.gameObject.AddComponent<Image>(), PaperUI.Paper);
        box.gameObject.AddComponent<Button>().transition = Selectable.Transition.None;   // 點盒子內不關閉

        pileTitle = Label(box, 32, TextAnchor.UpperLeft, FontStyle.Bold);
        Stretch(pileTitle.rectTransform, new Vector2(28, 0), new Vector2(-28, -18)); PaperUI.InkText(pileTitle);
        var hint = pileHint = Label(box, 16, TextAnchor.UpperRight);
        Stretch(hint.rectTransform, new Vector2(28, 0), new Vector2(-28, -26));
        PaperUI.InkText(hint, PaperUI.InkSoft);
        hint.text = T("ui.closeHint");

        // 左：可捲動的卡牌格
        var view = Child("Viewport", box);
        view.anchorMin = new Vector2(0, 0); view.anchorMax = new Vector2(0, 1); view.pivot = new Vector2(0, 0.5f);
        view.offsetMin = new Vector2(24, 24); view.offsetMax = new Vector2(24 + 1100, -72);
        PaperUI.Panel(view.gameObject.AddComponent<Image>(), new Color(0.7f, 0.6f, 0.45f, 0.18f), shadow: false, border: false);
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
        PaperUI.InkText(pileEmpty, PaperUI.InkSoft);
        pileEmpty.text = T("ui.empty");

        // 右：放大預覽
        previewSlot = Child("Preview", box);
        previewSlot.anchorMin = new Vector2(1, 0); previewSlot.anchorMax = new Vector2(1, 1); previewSlot.pivot = new Vector2(1, 0.5f);
        previewSlot.offsetMin = new Vector2(-24 - 400, 24); previewSlot.offsetMax = new Vector2(-24, -72);
        var pvBg = previewSlot.gameObject.AddComponent<Image>();
        PaperUI.Panel(pvBg, new Color(0.7f, 0.6f, 0.45f, 0.18f), shadow: false, border: false); pvBg.raycastTarget = false;

        pilePanel = dim.gameObject;
        pilePanel.SetActive(false);
    }

    Text PileButton(string name, Vector2 corner, Vector2 offset, UnityEngine.Events.UnityAction onClick)
    {
        var rt = Child(name, (RectTransform)transform);
        rt.anchorMin = rt.anchorMax = rt.pivot = corner;
        rt.sizeDelta = new Vector2(170, 48);
        rt.anchoredPosition = offset;
        rt.gameObject.AddComponent<Image>();
        var btn = rt.gameObject.AddComponent<Button>();
        btn.onClick.AddListener(onClick);
        PaperUI.Button(btn, PaperUI.Paper);
        var t = Label(rt, 20, TextAnchor.MiddleCenter, FontStyle.Bold);
        Stretch(t.rectTransform); PaperUI.InkText(t);
        return t;
    }

    // ---------- 行動槽（手牌正上方置中）----------
    // 一格＝1 行動槽；放入的行動卡依佔用格數佔掉幾格（0 格的卡是窄條），沒用到的格子是空槽。
    // 拖曳換順序、點擊移回手牌、滑鼠移上顯示完整卡面。
    const float CellW = 78f, CellH = 52f, CellGap = 6f, ZeroW = 46f, TrayPad = 10f, TrayLabelW = 104f;
    static readonly Color32 Paper = new Color32(246, 238, 216, 240), Ink = new Color32(46, 36, 22, 255);

    void BuildOrderPanel()
    {
        orderPanel = Child("ActionSlotTray", (RectTransform)transform);
        orderPanel.anchorMin = orderPanel.anchorMax = orderPanel.pivot = new Vector2(0.5f, 0);
        var bg = orderPanel.gameObject.AddComponent<Image>();
        PaperUI.Panel(bg, Paper); bg.raycastTarget = false;

        // 左側：「行動槽」＋ 已用/總數
        var label = Child("Label", orderPanel);
        label.anchorMin = new Vector2(0, 0); label.anchorMax = new Vector2(0, 1); label.pivot = new Vector2(0, 0.5f);
        label.sizeDelta = new Vector2(TrayLabelW, 0); label.anchoredPosition = new Vector2(TrayPad, 0);
        orderHeader = Label(label, 18, TextAnchor.MiddleCenter, FontStyle.Bold);
        orderHeader.supportRichText = true; orderHeader.color = Ink;
        Stretch(orderHeader.rectTransform);

        // 格子列
        orderRow = Child("Cells", orderPanel);
        orderRow.anchorMin = new Vector2(0, 0.5f); orderRow.anchorMax = new Vector2(0, 0.5f); orderRow.pivot = new Vector2(0, 0.5f);
        orderRow.anchoredPosition = new Vector2(TrayPad + TrayLabelW + CellGap, 0);
        orderRow.sizeDelta = new Vector2(0, CellH);
    }

    float TrayY()
    {
        var dm = DeckManager.Instance;
        return (dm != null ? dm.handBottomMargin : 31f) + CardView.Height + 12f;   // 手牌上緣再往上一點
    }

    readonly List<GameObject> emptyCells = new List<GameObject>();

    /// <summary>行動槽內容/順序/超支狀態有變才重建。</summary>
    void RefreshOrderPanel()
    {
        if (abm == null) return;
        var slot = abm.ActionSlot;
        bool interactive = !abm.IsExecuting && !abm.IsTargeting;
        var sb = new System.Text.StringBuilder();
        sb.Append(interactive).Append(abm.TotalSlot).Append('/').Append(abm.CurrentSlot).Append(Loc.Version).Append('|');
        foreach (var a in slot) sb.Append(a != null ? a.GetInstanceID() : 0).Append(a != null && abm.IsOverBudgetCard(a) ? "!" : "").Append(',');
        string sig = sb.ToString();
        if (sig == orderSig) return;
        orderSig = sig;

        orderPanel.gameObject.SetActive(abm.TotalSlot > 0 || slot.Count > 0);
        orderPanel.anchoredPosition = new Vector2(0, TrayY());
        string count = $"{abm.CurrentSlot} / {abm.TotalSlot}";
        if (abm.IsOverBudget) count = $"<color=#C62828>{count}</color>";
        orderHeader.text = $"<size=16>{T("ui.slots", "行動槽")}</size>\n<size=26>{count}</size>";

        foreach (var it in orderItems) if (it != null) Destroy(it.gameObject);
        orderItems.Clear();
        foreach (var c in emptyCells) if (c != null) Destroy(c);
        emptyCells.Clear();
        HideSlotPreview();

        // 依序排：卡（佔 cost 格）→ 剩下的空格
        float x = 0f;
        for (int i = 0; i < slot.Count; i++)
        {
            if (slot[i] == null) continue;
            int cost = Mathf.Max(0, abm.GetCardCost(slot[i].cardData));
            float w = cost == 0 ? ZeroW : cost * CellW + (cost - 1) * CellGap;
            var item = SlotItem.Create(this, slot[i], i, abm.IsOverBudgetCard(slot[i]), interactive, w);
            item.width = w;
            ((RectTransform)item.transform).anchoredPosition = new Vector2(x + w / 2f, 0);
            orderItems.Add(item);
            x += w + CellGap;
        }
        int free = Mathf.Max(0, abm.TotalSlot - abm.CurrentSlot);
        for (int i = 0; i < free; i++)
        {
            var cell = Child("Empty", orderRow);
            cell.anchorMin = cell.anchorMax = new Vector2(0, 0.5f); cell.pivot = new Vector2(0.5f, 0.5f);
            cell.sizeDelta = new Vector2(CellW, CellH);
            cell.anchoredPosition = new Vector2(x + CellW / 2f, 0);
            var img = cell.gameObject.AddComponent<Image>();
            PaperUI.Panel(img, new Color32(178, 150, 108, 90), shadow: false, border: false); img.raycastTarget = false;
            emptyCells.Add(cell.gameObject);
            x += CellW + CellGap;
        }
        float rowW = Mathf.Max(0f, x - CellGap);
        orderRow.sizeDelta = new Vector2(rowW, CellH);
        orderPanel.sizeDelta = new Vector2(TrayPad + TrayLabelW + CellGap + rowW + TrayPad, CellH + TrayPad * 2);
    }

    /// <summary>拖曳中：其他卡依順序重排（被拖的那張跟著滑鼠）。</summary>
    void LayoutOrderItems(SlotItem dragging)
    {
        float x = 0f;
        foreach (var it in orderItems)
        {
            if (it != dragging) ((RectTransform)it.transform).anchoredPosition = new Vector2(x + it.width / 2f, 0);
            x += it.width + CellGap;
        }
    }

    /// <summary>拖曳結束：依放開的位置決定新順序。</summary>
    void DropOrderItem(SlotItem item)
    {
        float x = ((RectTransform)item.transform).anchoredPosition.x;
        int newIndex = orderItems.Count(o => o != item && ((RectTransform)o.transform).anchoredPosition.x < x);
        abm.MoveInSlot(item.card, newIndex);
        orderSig = null;   // 重建
    }

    // 滑鼠移到格子上：在上方顯示完整卡面
    GameObject slotPreview;
    void ShowSlotPreview(SlotItem item)
    {
        HideSlotPreview();
        if (item == null || item.card == null) return;
        slotPreview = CardView.CreateDisplay(item.card.cardData, (RectTransform)transform);
        var rt = (RectTransform)slotPreview.transform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f); rt.pivot = new Vector2(0.5f, 0f);
        foreach (var g in slotPreview.GetComponentsInChildren<Graphic>()) g.raycastTarget = false;
        // 卡面底邊貼在行動槽上緣
        var itemRt = (RectTransform)item.transform;
        Vector3 top = itemRt.TransformPoint(new Vector3(0, itemRt.rect.yMax + TrayPad + 8f, 0));
        rt.position = top;
        var lp = rt.anchoredPosition;
        var self = (RectTransform)transform;
        float half = CardView.Width / 2f, limit = self.rect.width / 2f - half - 8f;
        rt.anchoredPosition = new Vector2(Mathf.Clamp(lp.x, -limit, limit), lp.y);
    }
    void HideSlotPreview() { if (slotPreview != null) Destroy(slotPreview); slotPreview = null; }

    class SlotItem : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler, IPointerClickHandler, IPointerEnterHandler, IPointerExitHandler
    {
        public CardAction card;
        public float width;
        BattleHUD hud; bool interactive; bool dragging;

        public static SlotItem Create(BattleHUD hud, CardAction card, int index, bool over, bool interactive, float width)
        {
            var data = card.cardData;
            var rt = Child("Slot" + (index + 1), hud.orderRow);
            rt.anchorMin = rt.anchorMax = new Vector2(0, 0.5f); rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(width, CellH);
            var bg = rt.gameObject.AddComponent<Image>();
            PaperUI.Panel(bg, over ? new Color32(255, 200, 190, 255) : new Color32(255, 252, 242, 255));
            if (over) { var ol = rt.gameObject.AddComponent<Outline>(); ol.effectColor = PaperUI.Red; ol.effectDistance = new Vector2(3, -3); }
            var item = rt.gameObject.AddComponent<SlotItem>();
            item.card = card; item.hud = hud; item.interactive = interactive;
            rt.gameObject.AddComponent<CanvasGroup>();

            // 頂端色條＝卡牌類型色
            var stripe = Child("Type", rt);
            stripe.anchorMin = new Vector2(0, 1); stripe.anchorMax = new Vector2(1, 1); stripe.pivot = new Vector2(0.5f, 1);
            stripe.sizeDelta = new Vector2(-8, 6); stripe.anchoredPosition = new Vector2(0, -4);
            var simg = stripe.gameObject.AddComponent<Image>();
            PaperUI.Panel(simg, TypeColor(data.cardType) * new Color(0.8f, 0.8f, 0.8f, 1f), shadow: false, border: false); simg.raycastTarget = false;

            // 順序編號（左上角小方塊）
            var num = Child("Order", rt);
            num.anchorMin = num.anchorMax = num.pivot = new Vector2(0, 1);
            num.sizeDelta = new Vector2(22, 22);
            num.anchoredPosition = new Vector2(-6, 6);
            var nimg = num.gameObject.AddComponent<Image>();
            PaperUI.Disc(nimg, over ? PaperUI.Red : PaperUI.Gold, shadow: false);
            nimg.raycastTarget = false;
            var nt = Label(num, 15, TextAnchor.MiddleCenter, FontStyle.Bold);
            Stretch(nt.rectTransform);
            nt.color = over ? Color.white : (Color)Ink; nt.text = (index + 1).ToString();

            // 卡名（放不下就縮字）
            var nameText = Label(rt, 17, TextAnchor.MiddleCenter, FontStyle.Bold);
            Stretch(nameText.rectTransform, new Vector2(4, 2), new Vector2(-4, -8));
            nameText.color = Ink;
            nameText.horizontalOverflow = HorizontalWrapMode.Overflow;
            nameText.text = width <= ZeroW ? data.DisplayName.Substring(0, Mathf.Min(1, data.DisplayName.Length)) : data.DisplayName;
            float room = width - 8f;
            for (int s = 17; s > 11 && nameText.preferredWidth > room; s--) nameText.fontSize = s - 1;
            return item;
        }

        public void OnPointerEnter(PointerEventData e) { if (!dragging) hud.ShowSlotPreview(this); }
        public void OnPointerExit(PointerEventData e) => hud.HideSlotPreview();

        public void OnBeginDrag(PointerEventData e)
        {
            if (!interactive) return;
            dragging = true;
            hud.HideSlotPreview();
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
                rt.anchoredPosition = new Vector2(local.x - row.rect.xMin, 0);   // 錨點在列的左緣
            }
        }

        public void OnEndDrag(PointerEventData e)
        {
            if (!interactive) return;
            dragging = false;
            transform.localScale = Vector3.one;
            GetComponent<CanvasGroup>().blocksRaycasts = true;
            hud.DropOrderItem(this);
        }

        /// <summary>點擊（非拖曳）＝移出行動槽。</summary>
        public void OnPointerClick(PointerEventData e)
        {
            if (!interactive || e.dragging) return;
            hud.HideSlotPreview();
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
                if (b.name == "Reset") { resetText = b.GetComponentInChildren<Text>(); StyleSceneButton(b, resetText, false); }
                else if (b.name == "Accept") { acceptButton = b; acceptText = b.GetComponentInChildren<Text>(); StyleSceneButton(b, acceptText, true); }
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

    /// <summary>場景裡的按鈕改成紙片風格：確認出牌＝綠底白字（主要動作），清空＝紙底墨字。</summary>
    static void StyleSceneButton(Button b, Text t, bool primary)
    {
        PaperUI.Button(b, primary ? PaperUI.Green : PaperUI.Paper);
        if (t == null) return;
        if (primary) PaperUI.LightText(t); else PaperUI.InkText(t);
        t.font = CardView.UIFont; t.fontStyle = FontStyle.Bold;
        t.resizeTextForBestFit = false;
        t.fontSize = 34;
        t.alignment = TextAnchor.MiddleCenter;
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
        PaperUI.Panel(bg, PaperUI.Red); bg.raycastTarget = false;
        toastText = Label(box, 24, TextAnchor.MiddleCenter, FontStyle.Bold);
        Stretch(toastText.rectTransform); PaperUI.LightText(toastText);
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
        PaperUI.Panel(bg, PaperUI.Paper);
        bg.raycastTarget = false;
        tooltipText = Label(tooltip, 16, TextAnchor.MiddleLeft);
        Stretch(tooltipText.rectTransform, new Vector2(12, 6), new Vector2(-12, -6)); PaperUI.InkText(tooltipText);
        tooltip.gameObject.SetActive(false);
    }

    public void ShowTooltip(string text, Vector2 screenPos)
    {
        tooltipText.text = text;
        // 依內容調整大小（敵人意圖說明可能有好幾行）
        tooltip.sizeDelta = new Vector2(Mathf.Clamp(tooltipText.preferredWidth + 26f, 220f, 460f), 64f);
        tooltip.sizeDelta = new Vector2(tooltip.sizeDelta.x, Mathf.Max(64f, tooltipText.preferredHeight + 14f));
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
            PaperUI.Panel(bg, PaperUI.PaperDim); bg.raycastTarget = false;
            // 紅色 HP 填充（左對齊，寬度＝HP 比例）
            v.hpFill = Child("Fill", bar);
            v.hpFill.anchorMin = new Vector2(0, 0); v.hpFill.anchorMax = new Vector2(1, 1);
            v.hpFill.offsetMin = new Vector2(4, 4); v.hpFill.offsetMax = new Vector2(-4, -4);
            var fill = v.hpFill.gameObject.AddComponent<Image>(); PaperUI.Panel(fill, PaperUI.Red, shadow: false, border: false); fill.raycastTarget = false;
            // 格擋值：上方細藍條
            v.guardFill = Child("Guard", bar);
            v.guardFill.anchorMin = new Vector2(0, 1); v.guardFill.anchorMax = new Vector2(1, 1); v.guardFill.pivot = new Vector2(0, 1);
            v.guardFill.offsetMin = new Vector2(4, -10); v.guardFill.offsetMax = new Vector2(-4, -4);
            var gimg = v.guardFill.gameObject.AddComponent<Image>(); PaperUI.Panel(gimg, PaperUI.Blue, shadow: false, border: false); gimg.raycastTarget = false;
            v.hpText = Label(bar, 18, TextAnchor.MiddleCenter, FontStyle.Bold);
            PaperUI.LightText(v.hpText);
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
            // 戰鬥中才召喚的敵人：EnemyManager.Start（建立舊血條）比這個狀態列晚，補藏一次
            if (unit.Hpbar != null && unit.Hpbar.gameObject.activeInHierarchy) HideLegacyHpBar(unit);
            // 跟著單位（畫面上的正下方）
            if (UIPos.TryCanvasLocal(unit.transform, canvasRt, out var local))
                transform.position = canvasRt.TransformPoint(local + new Vector2(0, -24));   // 留空間給腳下陰影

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
            string desc = T($"effect.{id}.desc", "");   // 能力卡等效果的說明（Text.csv effect.<Id>.desc，{n}＝數值）
            if (desc != "") tip += "\n" + desc.Replace("{n}", value);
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
