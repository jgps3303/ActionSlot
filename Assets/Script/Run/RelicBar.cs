using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// 遺物列（地圖與戰鬥共用）：一排暫代圖示（色塊＋名稱前兩字），右下角顯示計數／剩餘次數，用完變灰；
/// 滑鼠移上去顯示說明，觸發時閃一下。自己建一張 Overlay Canvas。
/// </summary>
public class RelicBar : MonoBehaviour
{
    public enum Place { Map, Battle }

    static RelicBar instance;
    RectTransform row, tip;
    Text tipText;
    readonly Dictionary<string, RectTransform> icons = new Dictionary<string, RectTransform>();
    const float Size = 58;

    public static RelicBar Ensure(Place place)
    {
        if (instance != null) return instance;
        var go = new GameObject("RelicBar", typeof(RectTransform));
        var canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 300;   // 在場景 UI 之上、選擇視窗（500）之下
        var scaler = go.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;
        go.AddComponent<GraphicRaycaster>();
        instance = go.AddComponent<RelicBar>();
        instance.Build((RectTransform)go.transform, place);
        return instance;
    }

    void Build(RectTransform root, Place place)
    {
        // 地圖：左上狀態欄下方；戰鬥：右上角往左排
        bool right = place == Place.Battle;
        row = New("Row", root);
        row.anchorMin = row.anchorMax = row.pivot = right ? new Vector2(1, 1) : new Vector2(0, 1);
        row.anchoredPosition = right ? new Vector2(-24, -24) : new Vector2(24, -150);
        row.sizeDelta = new Vector2(900, Size);
        var h = row.gameObject.AddComponent<HorizontalLayoutGroup>();
        h.spacing = 8; h.childAlignment = right ? TextAnchor.UpperRight : TextAnchor.UpperLeft;
        h.childControlWidth = h.childControlHeight = false; h.childForceExpandWidth = h.childForceExpandHeight = false;
        h.reverseArrangement = right;

        tip = New("Tip", root);
        tip.pivot = right ? new Vector2(1, 1) : new Vector2(0, 1);
        tip.sizeDelta = new Vector2(420, 10);
        PaperUI.Panel(tip.gameObject.AddComponent<Image>(), PaperUI.Paper);
        var v = tip.gameObject.AddComponent<VerticalLayoutGroup>();
        v.padding = new RectOffset(14, 14, 10, 10);
        v.childControlWidth = v.childControlHeight = true;
        tip.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        tipText = New("Text", tip).gameObject.AddComponent<Text>();
        tipText.font = CardView.UIFont; tipText.fontSize = 22; tipText.color = PaperUI.Ink; tipText.supportRichText = true;
        tipText.raycastTarget = false;
        tip.gameObject.SetActive(false);

        Relics.Changed += Rebuild;
        Relics.Triggered += Flash;
        Loc.LanguageChanged += Rebuild;
        Rebuild();
    }

    void OnDestroy()
    {
        Relics.Changed -= Rebuild;
        Relics.Triggered -= Flash;
        Loc.LanguageChanged -= Rebuild;
        if (instance == this) instance = null;
    }

    void Rebuild()
    {
        if (row == null) return;
        foreach (Transform c in row) Destroy(c.gameObject);
        icons.Clear();
        var S = RunManager.Active ? RunManager.Instance.State : null;
        if (S == null) return;
        foreach (var st in S.relics)
        {
            var r = Relics.Row(st.id);
            if (r == null) continue;
            var icon = New(st.id, row);
            icon.sizeDelta = new Vector2(Size, Size);
            var img = icon.gameObject.AddComponent<Image>();
            PaperUI.Disc(img, ColorUtility.TryParseHtmlString(r.color, out var col) ? col : new Color32(120, 110, 90, 255));
            bool spent = r.charges > 0 && st.charges <= 0;
            if (spent) img.color = new Color(0.45f, 0.42f, 0.38f, 1f);
            var name = PaperUI.LightText(Label(icon, r.Name.Length > 2 ? r.Name.Substring(0, 2) : r.Name, 20, TextAnchor.MiddleCenter));
            if (spent) name.color = new Color(1, 1, 1, 0.5f);
            string badge = r.charges > 0 ? st.charges.ToString() : r.counter > 0 ? st.counter.ToString() : "";
            if (badge != "")
            {
                var b = PaperUI.LightText(Label(icon, badge, 18, TextAnchor.LowerRight));
                b.color = PaperUI.Gold;
            }
            var trig = icon.gameObject.AddComponent<EventTrigger>();
            Add(trig, EventTriggerType.PointerEnter, () => ShowTip(icon, Relics.Tooltip(st, r)));
            Add(trig, EventTriggerType.PointerExit, () => tip.gameObject.SetActive(false));
            icons[st.id] = icon;
        }
    }

    void ShowTip(RectTransform icon, string text)
    {
        tipText.text = text;
        tip.gameObject.SetActive(true);
        tip.position = icon.position + new Vector3(0, -(Size / 2 + 8) * icon.lossyScale.y, 0);
        if (tip.pivot.x < 0.5f) tip.position += new Vector3(-Size / 2 * icon.lossyScale.x, 0, 0);
        else tip.position += new Vector3(Size / 2 * icon.lossyScale.x, 0, 0);
    }

    void Flash(string id)
    {
        if (!icons.TryGetValue(id, out var icon) || icon == null) return;
        icon.DOKill(true);
        icon.DOPunchScale(Vector3.one * 0.35f, 0.4f, 6);
    }

    static void Add(EventTrigger t, EventTriggerType type, System.Action a)
    {
        var e = new EventTrigger.Entry { eventID = type };
        e.callback.AddListener(_ => a());
        t.triggers.Add(e);
    }

    static RectTransform New(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.layer = 5;
        var rt = (RectTransform)go.transform;
        rt.SetParent(parent, false);
        return rt;
    }

    static Text Label(RectTransform parent, string text, int size, TextAnchor align)
    {
        var rt = New("Text", parent);
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = new Vector2(3, 2); rt.offsetMax = new Vector2(-3, -2);
        var t = rt.gameObject.AddComponent<Text>();
        t.font = CardView.UIFont; t.fontSize = size; t.alignment = align; t.fontStyle = FontStyle.Bold;
        t.color = Color.white; t.raycastTarget = false; t.text = text;
        t.gameObject.AddComponent<Outline>().effectColor = Color.black;
        return t;
    }
}
