using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 暫代卡面：沒有美術素材時，用「純色底 + 文字」在執行時直接生成卡牌，不需要 prefab。
/// - 底色＝卡牌類型（攻擊/技能/能力/素材），外框＝稀有度。
/// - 顯示：佔用格數、卡名、類型、說明；卡牌資料（升級、佔用格數修改）變動時自動更新。
/// 有美術後可整支拿掉，或改成通用 prefab 的版型。
/// </summary>
public class CardView : MonoBehaviour
{
    public const float Width = 210f;
    public const float Height = 300f;

    private CardAction action;               // 手牌才有；牌堆預覽等純顯示用的卡為 null
    private CardData displayData;            // 純顯示用的卡牌資料
    CardData Data => action != null ? action.cardData : displayData;
    private ActionBarManager abm;
    private Text costText, nameText, typeText, descText;
    // 已入槽：壓暗 + 順序 + 目標
    private GameObject slotOverlay;
    private Text slotOrderText, slotTargetText;
    private string shownSlot;

    // 上次顯示的內容（有變才重畫）
    private string shownName, shownDesc;
    private bool shownOver;
    private int shownLang = -1;
    private Text elementText;
    /// <summary>純顯示卡（行動順序面板）由外部指定是否超支。</summary>
    public bool costWarning;
    private bool abmSearched;   // 地圖場景沒有行動槽：只找一次，不要每幀找
    private int shownCost = int.MinValue;

    private static Font _font;
    /// <summary>系統中文字型（微軟正黑體 → 微軟雅黑 → Arial）。內建字型沒有中文字形。</summary>
    public static Font UIFont
    {
        get
        {
            if (_font == null)
                _font = Font.CreateDynamicFontFromOSFont(
                    new[] { "Microsoft JhengHei", "Microsoft JhengHei UI", "Microsoft YaHei", "PingFang TC", "Arial" }, 16);
            return _font;
        }
    }

    // ---------- 外觀 ----------
    // 決定順序：單張卡覆寫素材（Cards.csv frame/background）→ 共用樣式素材（CardStyle.csv image）
    //          → 共用樣式顏色（CardStyle.csv color）→ 內建預設色
    static void Paint(Image img, string cardOverride, string styleKey, Color fallback)
    {
        Sprite sp = CardDatabase.LoadSprite(cardOverride, "CardStyle");
        bool hasStyle = CardDatabase.TryStyle(styleKey, out var st);
        if (sp == null && hasStyle) sp = CardDatabase.LoadSprite(st.image, "CardStyle");
        if (sp != null) { img.sprite = sp; img.color = Color.white; img.type = Image.Type.Sliced; return; }
        img.color = hasStyle && st.hasColor ? st.color : fallback;
    }

    static Color TypeColor(CardType t) => t switch
    {
        CardType.ATTACK => new Color32(150, 45, 45, 255),
        CardType.SKILL => new Color32(40, 80, 150, 255),
        CardType.POWER => new Color32(105, 55, 140, 255),
        _ => new Color32(85, 85, 85, 255),
    };

    static Color RarityColor(CardRarity r) => r switch
    {
        CardRarity.BASIC => new Color32(150, 150, 150, 255),
        CardRarity.NORMAL => new Color32(235, 235, 235, 255),
        CardRarity.RARE => new Color32(80, 170, 255, 255),
        CardRarity.EPIC => new Color32(255, 200, 60, 255),
        _ => Color.white,
    };

    static string TypeLabel(CardType t) => CardDatabase.Text("type." + t, t.ToString());

    // ---------- 紙雕卡框（Resources/CardFrames/frame_<稀有度>.bytes，PNG 改副檔名；卡圖窗已挖空） ----------
    // 有卡框：卡框疊在卡圖之上、文字之下，文字改深色墨水；沒有卡框：維持純色暫代卡面。
    static readonly Dictionary<CardRarity, Texture2D> frameCache = new Dictionary<CardRarity, Texture2D>();
    static readonly Color Ink = new Color32(46, 36, 22, 255);
    bool paper;

    static Texture2D PaperFrame(CardRarity r)
    {
        if (frameCache.TryGetValue(r, out var cached)) return cached;
        var ta = Resources.Load<TextAsset>("CardFrames/frame_" + r.ToString().ToLower());
        if (ta == null) ta = Resources.Load<TextAsset>("CardFrames/frame_normal");   // 其他稀有度還沒做：先共用普通框
        Texture2D tex = null;
        if (ta != null)
        {
            tex = new Texture2D(2, 2, TextureFormat.RGBA32, true);
            if (!tex.LoadImage(ta.bytes)) tex = null;
        }
        frameCache[r] = tex;
        return tex;
    }

    /// <summary>卡面外觀（外框、底、屬性、佔用格數、卡名、類型、卡圖、說明）。不含任何互動元件。</summary>
    static Text elementTextPending;

    static CardView BuildVisual(CardData data, Transform parent)
    {
        var go = new GameObject(data.cardName, typeof(RectTransform));
        go.layer = parent != null ? parent.gameObject.layer : 5;
        var rt = (RectTransform)go.transform;
        rt.SetParent(parent, false);
        rt.sizeDelta = new Vector2(Width, Height);

        // 外框（稀有度）——唯一接收滑鼠的圖層
        var frame = go.AddComponent<Image>();
        frame.raycastTarget = true;
        var paperTex = PaperFrame(data.cardRarity);
        Sprite artSprite = null;
        if (paperTex != null)
        {
            frame.color = new Color(1, 1, 1, 0);       // 透明但照常接收滑鼠
            // 卡圖窗：有卡圖放卡圖，沒有就填類型色（攻擊/技能/能力仍一眼可分）
            var win = Child("Window", rt, new Vector2(0, 0.42f), new Vector2(1, 1), new Vector2(10, 0), new Vector2(-10, -88));
            var winImg = win.gameObject.AddComponent<Image>();
            winImg.color = TypeColor(data.cardType);
            winImg.raycastTarget = false;
            artSprite = LoadArt(data);
            if (artSprite != null)
            {
                var art = Child("Art", win, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                var artImg = art.gameObject.AddComponent<Image>();
                artImg.sprite = artSprite; artImg.preserveAspect = true; artImg.raycastTarget = false;
            }
            var paperRt = Child("PaperFrame", rt, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var paperImg = paperRt.gameObject.AddComponent<RawImage>();
            paperImg.texture = paperTex;
            paperImg.raycastTarget = false;
        }
        else
        {
            Paint(frame, data.frameKey, "rarity." + data.cardRarity, RarityColor(data.cardRarity));
            // 底（類型）
            var body = Child("Body", rt, Vector2.zero, Vector2.one, new Vector2(5, 5), new Vector2(-5, -5));
            var bodyImg = body.gameObject.AddComponent<Image>();
            Paint(bodyImg, data.backgroundKey, "type." + data.cardType, TypeColor(data.cardType));
            bodyImg.raycastTarget = false;
        }

        // 屬性標記（右上）
        if (!string.IsNullOrEmpty(data.element) && paperTex == null)   // 紙框不顯示屬性（2026-12-22 使用者決定：一張牌可能有多個元素，右上先不設計）
        {
            var badge = Child("Element", rt, new Vector2(1, 1), new Vector2(1, 1), Vector2.zero, Vector2.zero);
            badge.sizeDelta = new Vector2(34, 34);
            badge.anchoredPosition = new Vector2(-22, -22);
            var badgeImg = badge.gameObject.AddComponent<Image>();
            Paint(badgeImg, null, "element." + data.element, new Color(0.5f, 0.5f, 0.5f));
            badgeImg.raycastTarget = false;
            if (badgeImg.sprite == null)
                elementTextPending = Label("Text", badge, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, 20, FontStyle.Bold, TextAnchor.MiddleCenter);
        }

        // 佔用格數（左上）
        var costBg = Child("CostBg", rt, new Vector2(0, 1), new Vector2(0, 1), Vector2.zero, Vector2.zero);
        costBg.sizeDelta = new Vector2(48, 48);
        costBg.anchoredPosition = new Vector2(28, -28);
        var costImg = costBg.gameObject.AddComponent<Image>();
        if (paperTex != null) costImg.color = new Color(0, 0, 0, 0);   // 紙框上已有圓形徽章
        else Paint(costImg, null, "cost", new Color32(20, 20, 20, 230));
        costImg.raycastTarget = false;

        var view = go.AddComponent<CardView>();
        view.paper = paperTex != null;
        view.elementText = elementTextPending; elementTextPending = null;
        view.costText = Label("Cost", costBg, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, 32, FontStyle.Bold, TextAnchor.MiddleCenter);
        view.nameText = Label("Name", rt, new Vector2(0, 1), new Vector2(1, 1), new Vector2(58, -52), new Vector2(-42, -6), 24, FontStyle.Bold, TextAnchor.MiddleLeft);
        view.nameText.resizeTextForBestFit = true; view.nameText.resizeTextMinSize = 14; view.nameText.resizeTextMaxSize = 24;
        view.typeText = Label("Type", rt, new Vector2(0, 1), new Vector2(1, 1), new Vector2(12, -82), new Vector2(-12, -54), 18, FontStyle.Normal, TextAnchor.MiddleLeft);
        view.typeText.color = new Color(1, 1, 1, 0.7f);   // 紙框會在下面改成深色
        view.descText = Label("Desc", rt, Vector2.zero, new Vector2(1, 1), new Vector2(12, 12), new Vector2(-12, -88), 24, FontStyle.Normal, TextAnchor.UpperLeft);
        view.descText.supportRichText = true;
        view.descText.lineSpacing = 1.05f;
        if (view.paper)
        {
            // 對齊紙框：卡名在緞帶中間、類型在橫條、說明在下方紙板（卡圖窗永遠存在）
            view.costText.color = Ink;
            var n = view.nameText.rectTransform; n.offsetMin = new Vector2(60, -46); n.offsetMax = new Vector2(-24, -11);
            view.nameText.alignment = TextAnchor.MiddleCenter; view.nameText.color = Ink;
            var t = view.typeText.rectTransform; t.offsetMin = new Vector2(18, -80); t.offsetMax = new Vector2(-18, -56);
            view.typeText.alignment = TextAnchor.MiddleCenter; view.typeText.color = new Color(Ink.r, Ink.g, Ink.b, 0.75f);
            var d = view.descText.rectTransform; d.anchorMax = new Vector2(1, 0.42f); d.offsetMin = new Vector2(16, 14); d.offsetMax = new Vector2(-16, -8);
            view.descText.color = Ink;
        }
        // 卡圖（Resources/CardArt/<artKey>）：有圖才顯示，說明區縮到下半部；沒圖維持純色卡面
        var sprite = view.paper ? null : LoadArt(data);   // 紙框的卡圖已放進卡圖窗
        if (sprite != null)
        {
            var art = Child("Art", rt, new Vector2(0, 0.42f), new Vector2(1, 1), new Vector2(10, 0), new Vector2(-10, -88));
            var artImg = art.gameObject.AddComponent<Image>();
            artImg.sprite = sprite;
            artImg.preserveAspect = true;
            artImg.raycastTarget = false;
            var descRt = view.descText.rectTransform;
            descRt.anchorMax = new Vector2(1, 0.42f);
            descRt.offsetMax = new Vector2(-12, -4);
            art.SetSiblingIndex(view.descText.transform.GetSiblingIndex());
        }
        // 不用內建 best fit：中文 OS 字型下它常縮到最小值，改由 FitDesc() 自己量
        view.descText.resizeTextForBestFit = false;
        view.typeText.text = TypeLabel(data.cardType);
        return view;
    }

    /// <summary>生成手牌（含 CardAction / CardDisplay / CanvasGroup，可點擊入槽）。</summary>
    public static GameObject Create(CardData data, Transform parent)
    {
        var view = BuildVisual(data, parent);
        var go = view.gameObject;
        var rt = (RectTransform)go.transform;
        go.AddComponent<CanvasGroup>();
        var display = go.AddComponent<CardDisplay>();
        display.cardName = data.cardName;

        // CardAction 最後加（它的 Start 需要 CanvasGroup）
        var cardAction = go.AddComponent<CardAction>();
        cardAction.SetCardData(data);
        view.action = cardAction;
        // 入槽後的壓暗遮罩（順序／前奏・終曲／目標）
        var overlay = Child("SlotOverlay", rt, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        var ovImg = overlay.gameObject.AddComponent<Image>();
        ovImg.color = new Color(0, 0, 0, 0.6f);
        ovImg.raycastTarget = false;
        view.slotOrderText = Label("Order", overlay, new Vector2(0, 0.35f), new Vector2(1, 0.85f), Vector2.zero, Vector2.zero, 48, FontStyle.Bold, TextAnchor.MiddleCenter);
        view.slotOrderText.supportRichText = true;
        view.slotTargetText = Label("Target", overlay, new Vector2(0, 0.1f), new Vector2(1, 0.35f), new Vector2(8, 0), new Vector2(-8, 0), 22, FontStyle.Bold, TextAnchor.MiddleCenter);
        view.slotTargetText.color = new Color32(255, 220, 90, 255);
        view.slotOverlay = overlay.gameObject;
        view.slotOverlay.SetActive(false);

        view.Refresh(force: true);
        return go;
    }

    /// <summary>純顯示用的卡面（牌堆預覽等）：外觀與手牌相同，但不能點擊入槽。</summary>
    public static GameObject CreateDisplay(CardData data, Transform parent)
    {
        var view = BuildVisual(data, parent);
        view.displayData = data;
        view.Refresh(force: true);
        return view.gameObject;
    }

    /// <summary>讀卡圖：Resources/CardArt/&lt;artKey&gt;（png/jpg，匯入類型需為 Sprite）。找不到回傳 null。</summary>
    static Sprite LoadArt(CardData data)
    {
        string key = string.IsNullOrEmpty(data.artKey) ? data.cardName : data.artKey;
        return CardDatabase.LoadSprite(key, "CardArt");
    }

    void LateUpdate()
    {
        Refresh(false);
        RefreshSlotState();
    }

    /// <summary>已放入行動槽的卡：壓暗，顯示第幾張（前奏/終曲）與目標。</summary>
    void RefreshSlotState()
    {
        if (abm == null && !abmSearched) { abm = FindAnyObjectByType<ActionBarManager>(); abmSearched = true; }
        if (action == null) return;   // 純顯示用的卡沒有入槽狀態
        int idx = abm != null ? abm.ActionSlot.IndexOf(action) : -1;
        string order = "", target = "";
        if (idx >= 0)
        {
            int count = abm.ActionSlot.Count;
            // 只標示這張卡「真的會觸發」的位置效果（卡上有前奏/終曲、且位置對）
            // 只有一張時同時是第一格與最後一格
            var parts = action.cardData.GetDescParts();
            var tags = new List<string>();
            if (idx == 0 && parts.preludes.Count > 0) tags.Add(Loc.Get("keyword.prelude", "前奏"));
            if (idx == count - 1 && parts.finales.Count > 0) tags.Add(Loc.Get("keyword.finale", "終曲"));
            string tag = string.Join("・", tags);
            order = (idx + 1).ToString() + (tag != "" ? "\n<size=24><color=#81D4FA>" + tag + "</color></size>" : "");
            target = TargetLabel(abm, action);
        }
        string state = idx + order + target + Loc.Version;
        if (state == shownSlot) return;
        shownSlot = state;
        slotOverlay.SetActive(idx >= 0);
        slotOrderText.text = order;
        slotTargetText.text = target;
    }

    /// <summary>這張卡的目標文字：敵人依畫面左到右編號「敵人1、敵人2…」。</summary>
    static string TargetLabel(ActionBarManager abm, CardAction a)
    {
        var data = a.cardData;
        switch (data.cardTarget)
        {
            case CardTarget.ALL_ENEMY: return "→ " + Loc.Get("ui.allEnemies", "所有敵人");
            case CardTarget.ENEMY:
                var e = abm.GetEnemyTarget(a);
                return e == null ? "" : "→ " + EnemyLabel(e);
            case CardTarget.ALLY:
                var s = abm.GetSummonTarget(a);
                if (s == null) return "";
                return "→ " + SummonLabel(s);
            default: return "";
        }
    }

    public static string EnemyLabel(EnemyManager e)
    {
        var all = new List<EnemyManager>(FindObjectsByType<EnemyManager>(FindObjectsSortMode.None));
        all.RemoveAll(x => x == null || x.IsDead);
        all.Sort((x, y) => x.transform.position.x.CompareTo(y.transform.position.x));
        int i = all.IndexOf(e);
        return i >= 0 ? Loc.Format("ui.enemyN", "敵人{n}", ("n", i + 1)) : e.gameObject.name;
    }

    /// <summary>召喚物名稱：Text.csv 的 summon.&lt;類別&gt;.name。</summary>
    public static string SummonLabel(SummonData s)
    {
        string fallback = string.IsNullOrEmpty(s.summonName) ? s.gameObject.name.Replace("(Clone)", "").Trim() : s.summonName;
        return Loc.Get($"summon.{s.GetType().Name}.name", fallback);
    }

    // ---------- 指定目標的提示 ----------
    private static GameObject hintObj;
    private static readonly List<GameObject> markers = new List<GameObject>();

    /// <summary>開始選目標：畫面上方提示文字，可選目標加上閃爍黃框。</summary>
    public static void ShowTargeting(Transform anyUnderCanvas, IEnumerable<Component> targets)
    {
        HideTargeting();
        var canvas = anyUnderCanvas != null ? anyUnderCanvas.GetComponentInParent<Canvas>() : null;
        if (canvas != null)
        {
            var root = (RectTransform)canvas.rootCanvas.transform;
            var hint = Child("TargetingHint", root, new Vector2(0.5f, 1), new Vector2(0.5f, 1), Vector2.zero, Vector2.zero);
            hint.sizeDelta = new Vector2(520, 50);
            hint.anchoredPosition = new Vector2(0, -40);
            var bg = hint.gameObject.AddComponent<Image>();
            bg.color = new Color(0, 0, 0, 0.7f);
            bg.raycastTarget = false;
            var t = Label("Text", hint, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, 24, FontStyle.Bold, TextAnchor.MiddleCenter);
            t.text = Loc.Get("ui.selectTarget", "選擇目標　（右鍵／Esc 取消）");
            hintObj = hint.gameObject;
        }
        foreach (var target in targets)
        {
            if (target == null || !(target.transform is RectTransform trt)) continue;
            var m = Child("TargetMarker", trt, Vector2.zero, Vector2.one, new Vector2(-6, -6), new Vector2(6, 6));
            var img = m.gameObject.AddComponent<Image>();
            img.color = new Color(1f, 0.85f, 0.2f, 0.45f);
            img.raycastTarget = false;                       // 不能擋住點擊敵人本體
            img.DOFade(0.1f, 0.45f).SetLoops(-1, LoopType.Yoyo);
            markers.Add(m.gameObject);
        }
    }

    public static void HideTargeting()
    {
        if (hintObj != null) Destroy(hintObj);
        hintObj = null;
        foreach (var m in markers)
        {
            if (m == null) continue;
            var img = m.GetComponent<Image>();
            if (img != null) img.DOKill();
            Destroy(m);
        }
        markers.Clear();
    }

    /// <summary>卡牌資料有變（升級、佔用格數修改、減費效果）才更新文字。</summary>
    public void Refresh(bool force)
    {
        var data = Data;
        if (data == null) return;
        if (abm == null && !abmSearched) { abm = FindAnyObjectByType<ActionBarManager>(); abmSearched = true; }
        int cost = abm != null ? abm.GetCardCost(data) : data.cost;

        string desc = RichDescription(data);
        bool over = costWarning || (action != null && abm != null && abm.ActionSlot.Contains(action) && abm.IsOverBudgetCard(action));
        string dname = data.DisplayName;
        if (!force && cost == shownCost && dname == shownName && desc == shownDesc && over == shownOver && shownLang == Loc.Version) return;
        shownCost = cost; shownName = dname; shownDesc = desc; shownOver = over; shownLang = Loc.Version;
        typeText.text = TypeLabel(data.cardType);
        if (elementText != null) elementText.text = CardDatabase.Text("element." + data.element, data.element);

        costText.text = cost.ToString();
        // 超支＝紅、被減費＝綠
        if (paper) costText.color = over ? new Color32(200, 40, 40, 255) : cost < data.cost ? new Color32(30, 125, 50, 255) : Ink;
        else costText.color = over ? new Color32(255, 80, 80, 255) : cost < data.cost ? new Color32(120, 255, 120, 255) : Color.white;
        nameText.text = dname;
        if (paper) desc = PaperInk(desc);
        // 鍊金素材行：元素名、詞條上色（說明另見懸停的關鍵字說明）
        if (!string.IsNullOrWhiteSpace(data.alchemy))
        {
            string plain = Alchemy.DescribeGrant(data.alchemy);
            if (plain != "") desc = desc.Replace(plain, Alchemy.DescribeGrantRich(data.alchemy, paper));
        }
        descText.text = desc;
        FitDesc();
    }

    /// <summary>說明字級：從大到小試，放得進框就停（Unity 內建 best fit 對中文 OS 字型會誤判成最小值）。</summary>
    void FitDesc()
    {
        float h = descText.rectTransform.rect.height;
        int size = 22;
        for (; size > 12; size--)
        {
            descText.fontSize = size;
            if (descText.preferredHeight <= h) break;
        }
        descText.fontSize = size;
    }

    /// <summary>紙框（淺底）用深色版：把深底用的亮色換成同色系的深色墨水。</summary>
    static string PaperInk(string rich) => rich
        .Replace("<color=#FFD54F>", "<color=#8A5A0A>")
        .Replace("<color=#81D4FA>", "<color=#1E5A8A>")
        .Replace("<color=#CE93D8>", "<color=#6B3A8A>");

    /// <summary>說明上色：關鍵字（黃）→ 前奏（藍）→ 本文 → 終曲（紫），各自換行。</summary>
    static string RichDescription(CardData data)
    {
        var d = data.GetDescParts();
        var lines = new List<string>();
        if (d.keywords.Count > 0) lines.Add("<color=#FFD54F><b>" + string.Join(" ", d.keywords) + "</b></color>");
        foreach (var x in d.preludes) lines.Add("<color=#81D4FA>" + x + "</color>");
        if (d.body != "") lines.Add(d.body);
        foreach (var x in d.finales) lines.Add("<color=#CE93D8>" + x + "</color>");
        if (!string.IsNullOrWhiteSpace(data.alchemy)) lines.Add(Alchemy.DescribeGrant(data.alchemy));   // 鍊金素材（Refresh 再換成上色版）
        return string.Join("\n", lines);
    }

    // ---------- 小工具 ----------
    static RectTransform Child(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.layer = parent.gameObject.layer;
        var rt = (RectTransform)go.transform;
        rt.SetParent(parent, false);
        rt.anchorMin = anchorMin; rt.anchorMax = anchorMax;
        rt.offsetMin = offsetMin; rt.offsetMax = offsetMax;
        return rt;
    }

    static Text Label(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax,
                      int size, FontStyle style, TextAnchor align)
    {
        var rt = Child(name, parent, anchorMin, anchorMax, offsetMin, offsetMax);
        var t = rt.gameObject.AddComponent<Text>();
        t.font = UIFont;
        t.fontSize = size;
        t.fontStyle = style;
        t.alignment = align;
        t.color = Color.white;
        t.horizontalOverflow = HorizontalWrapMode.Wrap;
        t.verticalOverflow = VerticalWrapMode.Truncate;
        t.raycastTarget = false;
        return t;
    }
}
