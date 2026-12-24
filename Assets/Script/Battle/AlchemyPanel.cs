using System.Linq;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 練成面板（戰鬥中，暫代外觀）：3 格素材（舊→新）、賢者之石格、目前組合與強化預覽。
/// 場上出現鍊金術士的卡才顯示（吟遊詩人戰鬥不會看到）。
/// </summary>
public class AlchemyPanel : MonoBehaviour
{
    static AlchemyPanel instance;
    RectTransform root, box;
    Canvas canvas;
    readonly RectTransform[] slots = new RectTransform[Alchemy.MaxSlots];   // 坩堝可加格：先建滿，依 SlotCount 顯示
    RectTransform stoneSlot;
    Text preview;
    int shownSlots = -1;
    float nextCheck;

    public static void Ensure()
    {
        if (instance != null) return;
        var go = new GameObject("AlchemyPanel", typeof(RectTransform));
        var canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 250;
        var scaler = go.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;   // 跟戰鬥主畫布一致（BattleLayout）
        instance = go.AddComponent<AlchemyPanel>();
        instance.root = (RectTransform)go.transform;
        instance.canvas = canvas;
        instance.Build();
    }

    void Build()
    {
        // 左上角（原本左側中間會蓋住玩家立牌；右上角是遺物列）
        box = New("Box", root);
        box.anchorMin = box.anchorMax = box.pivot = new Vector2(0, 1);
        box.anchoredPosition = new Vector2(24, -24);
        box.sizeDelta = new Vector2(BoxWidth(Alchemy.ComboSize), 190);
        PaperUI.Panel(box.gameObject.AddComponent<Image>(), PaperUI.Paper);
        var title = PaperUI.InkText(Label(box, 22, TextAnchor.UpperLeft));
        title.rectTransform.offsetMin = new Vector2(14, 0); title.rectTransform.offsetMax = new Vector2(-14, -8);
        title.text = Loc.Get("alchemy.title", "練成素材");
        for (int i = 0; i < slots.Length; i++)
        {
            slots[i] = New("Slot" + i, box);
            slots[i].anchorMin = slots[i].anchorMax = slots[i].pivot = new Vector2(0, 1);
            slots[i].anchoredPosition = new Vector2(14 + i * 92, -42);
            slots[i].sizeDelta = new Vector2(84, 84);
            PaperUI.Panel(slots[i].gameObject.AddComponent<Image>(), PaperUI.Kraft);
            PaperUI.LightText(Label(slots[i], 18, TextAnchor.MiddleCenter));
        }
        stoneSlot = New("Stone", box);
        stoneSlot.anchorMin = stoneSlot.anchorMax = stoneSlot.pivot = new Vector2(0, 1);
        stoneSlot.anchoredPosition = new Vector2(14 + Alchemy.ComboSize * 92 + 8, -42);
        stoneSlot.sizeDelta = new Vector2(70, 84);
        PaperUI.Panel(stoneSlot.gameObject.AddComponent<Image>(), PaperUI.Kraft);
        PaperUI.LightText(Label(stoneSlot, 16, TextAnchor.MiddleCenter));
        preview = Label(box, 20, TextAnchor.LowerLeft);
        preview.rectTransform.offsetMin = new Vector2(14, 10); preview.rectTransform.offsetMax = new Vector2(-14, 0);
        PaperUI.InkText(preview);

        Alchemy.Changed += Refresh;
        Loc.LanguageChanged += Refresh;
        box.gameObject.SetActive(false);
        Refresh();
    }

    void OnDestroy()
    {
        Alchemy.Changed -= Refresh;
        Loc.LanguageChanged -= Refresh;
        if (instance == this) instance = null;
    }

    void Update()
    {
        // 牌堆／選牌面板開著時讓開（這個畫布是覆蓋式、排序較高，會蓋住面板標題）
        bool hide = BattleHUD.PileOpen;
        if (canvas.enabled == hide) canvas.enabled = !hide;
        // 有鍊金術士的卡（或已經有素材）才顯示；每 0.5 秒檢查一次
        if (box.gameObject.activeSelf || Time.unscaledTime < nextCheck) return;
        nextCheck = Time.unscaledTime + 0.5f;
        bool show = Alchemy.Slots.Count > 0 || Alchemy.Stone ||
                    FindObjectsByType<CardAction>(FindObjectsSortMode.None).Any(c => c.cardData != null && c.cardData.cardClass == CardClass.ALCHEMIST);
        if (show) { box.gameObject.SetActive(true); Refresh(); }
    }

    static float BoxWidth(int n) => 14 + n * 92 + 8 + 70 + 14;

    /// <summary>素材槽格數變了（坩堝）：顯示對應格數、賢者之石格跟著往右移、面板加寬。</summary>
    void LayoutSlots()
    {
        int n = Alchemy.SlotCount;
        if (n == shownSlots) return;
        shownSlots = n;
        for (int i = 0; i < slots.Length; i++) slots[i].gameObject.SetActive(i < n);
        stoneSlot.anchoredPosition = new Vector2(14 + n * 92 + 8, -42);
        box.sizeDelta = new Vector2(BoxWidth(n), box.sizeDelta.y);
    }

    void Refresh()
    {
        if (box == null) return;
        LayoutSlots();
        for (int i = 0; i < slots.Length; i++)
        {
            var img = slots[i].GetComponent<Image>();
            var txt = slots[i].GetComponentInChildren<Text>();
            if (i < Alchemy.Slots.Count)
            {
                var m = Alchemy.Slots[i];
                var row = Alchemy.Element(m.element);
                img.color = row != null && ColorUtility.TryParseHtmlString(row.color, out var c) ? c : Color.gray;
                int bonus = Alchemy.BaseBonusOf(m);
                txt.text = $"<size=26>{Alchemy.ElementName(m.element)}</size>" + (bonus != 0 ? $"<size=20>{(bonus > 0 ? "+" : "")}{bonus}</size>" : "") +
                           (m.traits.Count > 0 ? "\n" + string.Join("\n", m.traits.Select(Alchemy.TraitName)) : "");
            }
            else { img.color = new Color32(178, 150, 108, 70); txt.text = ""; }
        }
        // 下一個放進來會擠掉最左邊：滿格時最左邊稍微變暗提示
        if (Alchemy.IsFull) slots[0].GetComponent<Image>().color *= new Color(0.8f, 0.8f, 0.8f, 1f);

        var simg = stoneSlot.GetComponent<Image>();
        simg.color = Alchemy.Stone ? PaperUI.Gold : new Color32(178, 150, 108, 70);
        stoneSlot.GetComponentInChildren<Text>().text = Alchemy.Stone ? Loc.Get("alchemy.stoneShort", "賢者\n之石") : "";

        var (power, damage, self) = Alchemy.Modifiers();
        string combo = Alchemy.CurrentCombo;
        string line = combo != null ? Loc.Format("alchemy.previewCombo", "組合：{c}", ("c", Alchemy.ComboName(combo)))
                    : Alchemy.Slots.Count > 0 ? Loc.Format("alchemy.previewCount", "素材 {n}/3（不足 3 個只觸發素材效果）", ("n", Alchemy.Slots.Count))
                    : Loc.Get("alchemy.previewEmpty", "打出帶有素材的行動卡來收集");
        if (power != 0) line += $"  +{power}%";
        if (damage != 0) line += "  " + Loc.Format("alchemy.previewDamage", "傷害 +{n}%", ("n", damage));
        if (self != 0) line += "  " + Loc.Format("alchemy.previewSelf", "自傷 {n}", ("n", self));
        preview.text = line;
        if (box.gameObject.activeSelf) { box.DOKill(true); box.DOPunchScale(Vector3.one * 0.04f, 0.2f, 4); }
    }

    static RectTransform New(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.layer = 5;
        var rt = (RectTransform)go.transform;
        rt.SetParent(parent, false);
        return rt;
    }

    static Text Label(RectTransform parent, int size, TextAnchor align)
    {
        var rt = New("Text", parent);
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
        var t = rt.gameObject.AddComponent<Text>();
        t.font = CardView.UIFont; t.fontSize = size; t.alignment = align; t.fontStyle = FontStyle.Bold;
        t.color = Color.white; t.raycastTarget = false; t.supportRichText = true;
        t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Overflow;
        t.gameObject.AddComponent<Outline>().effectColor = Color.black;
        return t;
    }
}
