using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 冒險用的選擇視窗（戰鬥場景與地圖場景共用）：卡牌三選一、從牌組挑卡（升級前後對照）、文字選項。
/// 自己生成一張最上層的 Overlay Canvas，不依賴場景配置。實作 IRunUI 給 RunCommands 使用。
/// </summary>
public class RunChoiceUI : MonoBehaviour, IRunUI
{
    static RunChoiceUI instance;
    RectTransform root;

    /// <summary>取得（沒有就建立）本場景的選擇視窗。</summary>
    public static RunChoiceUI Get()
    {
        if (instance != null) return instance;
        var go = new GameObject("RunChoiceUI", typeof(RectTransform));
        var canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 500;
        var scaler = go.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;
        go.AddComponent<GraphicRaycaster>();
        instance = go.AddComponent<RunChoiceUI>();
        instance.root = (RectTransform)go.transform;
        return instance;
    }

    void OnDestroy() { if (instance == this) instance = null; }

    // ---------- IRunUI ----------

    /// <summary>卡牌 N 選一，可跳過（picked 收到 null）。</summary>
    public IEnumerator PickCard(string title, List<CardData> options, Action<CardData> picked)
    {
        bool done = false; CardData result = null;
        var panel = Panel(title);
        const float scale = 1.3f;
        float step = CardView.Width * scale + 70;
        for (int i = 0; i < options.Count; i++)
        {
            var d = options[i];
            var card = CardView.CreateDisplay(d, panel);
            var crt = (RectTransform)card.transform;
            crt.anchorMin = crt.anchorMax = new Vector2(0.5f, 0.5f);
            crt.anchoredPosition = new Vector2((i - (options.Count - 1) / 2f) * step, 30);
            crt.localScale = Vector3.one * scale;
            Clickable(card, () => { result = d; done = true; });
        }
        Button(panel, T("ui.skip", "跳過"), new Vector2(0, -400), () => done = true);
        yield return new WaitUntil(() => done);
        Destroy(panel.gameObject);
        picked?.Invoke(result);
    }

    /// <summary>從冒險牌組挑一張；upgradePreview＝點了先看升級前後對照再確認。可返回（picked 收到 null）。</summary>
    public IEnumerator PickFromDeck(string title, Func<CardSave, bool> filter, bool upgradePreview, Action<CardSave> picked)
    {
        var S = RunManager.Active ? RunManager.Instance.State : null;
        bool done = false; CardSave result = null;
        var panel = Panel(title);

        // 牌組格子（可捲動）
        var view = Rect(panel, "Scroll", new Vector2(0.5f, 0.5f), new Vector2(0, 0), new Vector2(1500, 720));
        var mask = view.gameObject.AddComponent<Image>(); mask.color = new Color(0, 0, 0, 0.01f);
        view.gameObject.AddComponent<RectMask2D>();
        var content = Rect(view, "Content", new Vector2(0.5f, 1), Vector2.zero, new Vector2(1500, 0));
        content.pivot = new Vector2(0.5f, 1);
        var grid = content.gameObject.AddComponent<GridLayoutGroup>();
        grid.cellSize = new Vector2(CardView.Width, CardView.Height) * 0.8f;
        grid.spacing = new Vector2(18, 18);
        grid.childAlignment = TextAnchor.UpperCenter;
        grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        grid.constraintCount = Mathf.Max(1, Mathf.FloorToInt(1500 / (CardView.Width * 0.8f + 18)));
        content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        var scroll = view.gameObject.AddComponent<ScrollRect>();
        scroll.content = content; scroll.horizontal = false; scroll.scrollSensitivity = 40;

        RectTransform confirm = null;
        if (S != null)
            foreach (var save in S.deck)
            {
                if (filter != null && !filter(save)) continue;
                var s = save;
                var data = Make(s.id, s.upgraded);
                if (data == null) continue;
                var cell = Rect(content, "Cell", new Vector2(0.5f, 0.5f), Vector2.zero, grid.cellSize);
                var card = CardView.CreateDisplay(data, cell);
                card.transform.localScale = Vector3.one * 0.8f;
                Clickable(card, () =>
                {
                    if (!upgradePreview) { result = s; done = true; return; }
                    if (confirm != null) Destroy(confirm.gameObject);
                    confirm = UpgradeConfirm(panel, s, () => { result = s; done = true; }, () => { Destroy(confirm.gameObject); confirm = null; });
                });
            }
        Button(panel, T("ui.back", "返回"), new Vector2(0, -440), () => done = true);
        yield return new WaitUntil(() => done);
        Destroy(panel.gameObject);
        picked?.Invoke(result);
    }

    /// <summary>事件視窗：標題、圖（可無）、描述、上一步結果、選項（不可選的變灰）。</summary>
    public IEnumerator ShowEvent(string title, string image, string text, string notes, IList<EventChoice> choices, Action<int> picked)
    {
        bool done = false; int result = -1;
        var panel = Panel("");
        var box = Rect(panel, "Box", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1300, 860));
        box.gameObject.AddComponent<Image>().color = new Color32(28, 32, 46, 250);
        var tt = Label(Rect(box, "Title", new Vector2(0.5f, 1), new Vector2(0, -50), new Vector2(1200, 60)), 40, TextAnchor.MiddleCenter);
        tt.text = title;
        float textLeft = -600, textWidth = 1200;
        var sprite = string.IsNullOrEmpty(image) ? null : CardDatabase.LoadSprite(image, "EventArt");
        if (sprite != null)
        {
            var img = Rect(box, "Image", new Vector2(0.5f, 1), new Vector2(-380, -300), new Vector2(460, 360)).gameObject.AddComponent<Image>();
            img.sprite = sprite; img.preserveAspect = true; img.raycastTarget = false;
            textLeft = -120; textWidth = 720;
        }
        var body = Rect(box, "Text", new Vector2(0.5f, 1), new Vector2(textLeft + textWidth / 2, -110), new Vector2(textWidth, 400));
        body.pivot = new Vector2(0.5f, 1);
        var bt = Label(body, 28, TextAnchor.UpperLeft);
        bt.fontStyle = FontStyle.Normal; bt.lineSpacing = 1.15f;
        bt.text = text;
        if (!string.IsNullOrEmpty(notes))
        {
            var nt = Label(Rect(box, "Notes", new Vector2(0.5f, 1), new Vector2(0, -530), new Vector2(1200, 44)), 26, TextAnchor.MiddleCenter);
            nt.color = new Color32(255, 215, 90, 255);
            nt.text = notes;
        }
        for (int i = 0; i < choices.Count; i++)
        {
            int k = i;
            var b = Button(box, choices[i].text, Vector2.zero, () => { result = k; done = true; }, new Vector2(1100, 66));
            var brt = (RectTransform)b.transform;
            brt.anchorMin = brt.anchorMax = new Vector2(0.5f, 1);
            brt.anchoredPosition = new Vector2(0, -600 - i * 76);
            b.interactable = choices[i].enabled;
            if (!choices[i].enabled) b.GetComponentInChildren<Text>().color = new Color(1, 1, 1, 0.35f);
        }
        yield return new WaitUntil(() => done);
        Destroy(panel.gameObject);
        picked?.Invoke(result);
    }

    /// <summary>骰面展開圖（十字形六面）：點一面選取，可返回（-1）。</summary>
    public IEnumerator PickDiceFace(string title, string preview, List<DiceManager.DiceFace> faces, Action<int> picked)
    {
        bool done = false; int result = -1;
        var panel = Panel(title);
        if (!string.IsNullOrEmpty(preview))
        {
            var pv = Label(Rect(panel, "Preview", new Vector2(0.5f, 1), new Vector2(0, -135), new Vector2(1400, 50)), 30, TextAnchor.MiddleCenter);
            pv.color = new Color32(255, 215, 90, 255);
            pv.text = preview;
        }
        // 展開圖：第 0 面在中央上方，1~4 橫排，5 在中央下方
        var net = new[] { new Vector2(0, 1), new Vector2(-1, 0), new Vector2(0, 0), new Vector2(1, 0), new Vector2(2, 0), new Vector2(0, -1) };
        const float cell = 190;
        for (int i = 0; i < faces.Count && i < net.Length; i++)
        {
            int k = i;
            var f = faces[i];
            var pos = (net[i] - new Vector2(0.5f, 0)) * (cell + 10) + new Vector2(0, 10);
            var b = Button(panel, "", pos, () => { result = k; done = true; }, new Vector2(cell, cell));
            b.GetComponent<Image>().color = new Color32(232, 228, 215, 255);
            var txt = b.GetComponentInChildren<Text>();
            txt.color = new Color32(40, 40, 46, 255);
            txt.fontSize = 22;
            txt.GetComponent<Outline>().enabled = false;
            var lines = new List<string> { $"<size=64>{f.point}</size>" };
            foreach (var en in f.enchants) lines.Add("◆ " + RunCommands.DescribeEnchant(en));
            txt.text = string.Join("\n", lines);
        }
        Button(panel, T("ui.back", "返回"), new Vector2(0, -440), () => done = true);
        yield return new WaitUntil(() => done);
        Destroy(panel.gameObject);
        picked?.Invoke(result);
    }

    /// <summary>文字選項（休息：回復／鍛造…）。回傳選到的索引。</summary>
    public IEnumerator PickOption(string title, IList<string> options, Action<int> picked)
    {
        bool done = false; int result = -1;
        var panel = Panel(title);
        for (int i = 0; i < options.Count; i++)
        {
            int k = i;
            Button(panel, options[i], new Vector2(0, 80 - i * 110), () => { result = k; done = true; }, new Vector2(620, 90));
        }
        yield return new WaitUntil(() => done);
        Destroy(panel.gameObject);
        picked?.Invoke(result);
    }

    // ---------- 升級前後對照 ----------
    RectTransform UpgradeConfirm(RectTransform parent, CardSave s, Action ok, Action back)
    {
        var p = Rect(parent, "UpgradeConfirm", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1920, 1080));
        var bg = p.gameObject.AddComponent<Image>(); bg.color = new Color(0, 0, 0, 0.85f);
        var before = CardView.CreateDisplay(Make(s.id, false), p);
        ((RectTransform)before.transform).anchoredPosition = new Vector2(-220, 40);
        before.transform.localScale = Vector3.one * 1.2f;
        var after = CardView.CreateDisplay(Make(s.id, true), p);
        ((RectTransform)after.transform).anchoredPosition = new Vector2(220, 40);
        after.transform.localScale = Vector3.one * 1.2f;
        var arrow = Label(Rect(p, "Arrow", new Vector2(0.5f, 0.5f), new Vector2(0, 40), new Vector2(120, 80)), 64, TextAnchor.MiddleCenter);
        arrow.text = "→";
        Button(p, T("ui.confirm", "確認"), new Vector2(-160, -360), ok);
        Button(p, T("ui.back", "返回"), new Vector2(160, -360), back);
        return p;
    }

    // ---------- 小工具 ----------
    static string T(string key, string fallback) => Loc.Get(key, fallback);

    static CardData Make(string id, bool upgraded)
    {
        var d = CardFactory.CreateCard(id);
        if (d != null && upgraded) d.Upgrade();
        return d;
    }

    RectTransform Panel(string title)
    {
        var p = Rect(root, "Choice", new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        p.anchorMin = Vector2.zero; p.anchorMax = Vector2.one; p.offsetMin = p.offsetMax = Vector2.zero;
        var bg = p.gameObject.AddComponent<Image>(); bg.color = new Color(0.02f, 0.03f, 0.06f, 0.82f);   // 擋住後面的點擊
        var t = Label(Rect(p, "Title", new Vector2(0.5f, 1), new Vector2(0, -70), new Vector2(1600, 70)), 40, TextAnchor.MiddleCenter);
        t.text = title;
        return p;
    }

    static void Clickable(GameObject card, Action onClick)
    {
        var img = card.GetComponent<Image>();   // 外框是唯一接收滑鼠的圖層
        var b = card.AddComponent<Button>();
        b.targetGraphic = img;
        var colors = b.colors; colors.highlightedColor = new Color(1f, 0.95f, 0.6f); b.colors = colors;
        b.onClick.AddListener(() => onClick());
    }

    static Button Button(RectTransform parent, string text, Vector2 pos, Action onClick, Vector2? size = null)
    {
        var rt = Rect(parent, "Button", new Vector2(0.5f, 0.5f), pos, size ?? new Vector2(260, 70));
        var img = rt.gameObject.AddComponent<Image>(); img.color = new Color32(60, 70, 95, 255);
        var b = rt.gameObject.AddComponent<UnityEngine.UI.Button>();
        b.targetGraphic = img;
        b.onClick.AddListener(() => onClick());
        var t = Label(rt, 28, TextAnchor.MiddleCenter);
        t.text = text;
        t.raycastTarget = false;
        return b;
    }

    static RectTransform Rect(Transform parent, string name, Vector2 anchor, Vector2 pos, Vector2 size)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.layer = 5;
        var rt = (RectTransform)go.transform;
        rt.SetParent(parent, false);
        rt.anchorMin = rt.anchorMax = anchor;
        rt.anchoredPosition = pos; rt.sizeDelta = size;
        return rt;
    }

    static Text Label(RectTransform rt, int size, TextAnchor align)
    {
        Text t;
        if (rt.GetComponent<Image>() != null)
        {
            // 同一物件不能同時有 Image 與 Text → 放到子物件
            var c = Rect(rt, "Text", new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            c.anchorMin = Vector2.zero; c.anchorMax = Vector2.one; c.offsetMin = c.offsetMax = Vector2.zero;
            t = c.gameObject.AddComponent<Text>();
        }
        else t = rt.gameObject.AddComponent<Text>();
        t.font = CardView.UIFont; t.fontSize = size; t.alignment = align; t.fontStyle = FontStyle.Bold;
        t.color = Color.white; t.supportRichText = true;
        t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Overflow;
        t.gameObject.AddComponent<Outline>().effectColor = new Color(0, 0, 0, 0.8f);
        return t;
    }
}
