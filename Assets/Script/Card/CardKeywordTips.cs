using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 卡牌懸停時，在卡片旁邊列出關鍵字說明（殺戮尖塔式）。目前列：鍊金元素、詞條、賢者之石（Alchemy.GrantTips）。
/// 一次只有一組；卡片右邊放不下就放左邊，上下夾在畫面內。外觀與紙雕卡框一致（奶油紙底、深色細邊）。
/// </summary>
public static class CardKeywordTips
{
    const float BoxWidth = 260f;
    static RectTransform panel;
    static Object owner;
    static readonly Color Paper = new Color32(246, 238, 216, 250);
    static readonly Color Ink = new Color32(46, 36, 22, 255);

    public static void Show(CardAction card)
    {
        Hide(null);
        if (card == null || card.cardData == null) return;
        var tips = Alchemy.GrantTips(card.cardData.alchemy);
        if (tips.Count == 0) return;
        var cardRt = card.transform as RectTransform;
        var canvas = cardRt != null ? cardRt.GetComponentInParent<Canvas>() : null;
        if (canvas == null) return;
        var root = (RectTransform)canvas.rootCanvas.transform;

        panel = new GameObject("CardKeywordTips", typeof(RectTransform)).GetComponent<RectTransform>();
        panel.gameObject.layer = root.gameObject.layer;
        panel.SetParent(root, false);
        panel.SetAsLastSibling();
        var vl = panel.gameObject.AddComponent<VerticalLayoutGroup>();
        vl.spacing = 6; vl.childControlWidth = true; vl.childControlHeight = true; vl.childForceExpandHeight = false; vl.childForceExpandWidth = true;
        var fit = panel.gameObject.AddComponent<ContentSizeFitter>();
        fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        panel.sizeDelta = new Vector2(BoxWidth, 0);
        foreach (var (title, body, color) in tips) Box(panel, title, body, color);
        owner = card;

        // 位置：懸停中的卡會放大 1.5 倍（CardAction.OnPointerEnter），以放大後的外框為準
        LayoutRebuilder.ForceRebuildLayoutImmediate(panel);
        var c = new Vector3[4]; cardRt.GetWorldCorners(c);
        var rc = new Vector3[4]; root.GetWorldCorners(rc);
        float k = 1.5f / Mathf.Max(0.01f, cardRt.localScale.x);
        Vector3 center = (c[0] + c[2]) / 2, half = (c[2] - c[0]) / 2 * k;
        float gap = (rc[2].x - rc[0].x) * 0.006f;
        float panelW = BoxWidth * root.lossyScale.x, panelH = panel.rect.height * root.lossyScale.y;
        bool right = center.x + half.x + gap + panelW <= rc[2].x;
        panel.pivot = new Vector2(right ? 0 : 1, 1);
        float x = right ? center.x + half.x + gap : center.x - half.x - gap;
        float y = Mathf.Clamp(center.y + half.y, rc[0].y + panelH, rc[2].y);
        panel.position = new Vector3(x, y, cardRt.position.z);
    }

    /// <summary>收起說明。owner 不為 null 時只收自己開的那組。</summary>
    public static void Hide(Object who)
    {
        if (who != null && who != owner) return;
        if (panel != null) Object.Destroy(panel.gameObject);
        panel = null; owner = null;
    }

    static void Box(RectTransform parent, string title, string body, string hex)
    {
        var box = new GameObject("Tip", typeof(RectTransform)).GetComponent<RectTransform>();
        box.gameObject.layer = parent.gameObject.layer;
        box.SetParent(parent, false);
        var bg = box.gameObject.AddComponent<Image>();
        bg.color = Paper; bg.raycastTarget = false;
        var ol = box.gameObject.AddComponent<Outline>();
        ol.effectColor = new Color(Ink.r, Ink.g, Ink.b, 0.8f); ol.effectDistance = new Vector2(1.5f, -1.5f);
        var vl = box.gameObject.AddComponent<VerticalLayoutGroup>();
        vl.padding = new RectOffset(12, 12, 8, 10); vl.spacing = 3;
        vl.childControlWidth = true; vl.childControlHeight = true; vl.childForceExpandHeight = false;
        ColorUtility.TryParseHtmlString(hex, out var col);
        Label(box, title, 20, FontStyle.Bold, col * 0.8f + new Color(0, 0, 0, 0.2f));
        Label(box, body, 17, FontStyle.Normal, Ink);
    }

    static void Label(RectTransform parent, string text, int size, FontStyle style, Color color)
    {
        var go = new GameObject("Text", typeof(RectTransform));
        go.layer = parent.gameObject.layer;
        go.transform.SetParent(parent, false);
        var t = go.AddComponent<Text>();
        t.font = CardView.UIFont; t.fontSize = size; t.fontStyle = style; t.color = color;
        t.text = text; t.raycastTarget = false;
        t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Overflow;
        t.lineSpacing = 1.05f;
    }
}
