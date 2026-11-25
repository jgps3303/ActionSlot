using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// 地圖場景畫面（M1 暫代版：用按鈕代替棋盤，測「地圖 → 戰鬥 → 地圖」流程）。
/// 全部在執行時生成（攝影機、EventSystem、畫布、UI），Map 場景檔本身是空的。M2 換成棋盤。
/// </summary>
public class MapScreen : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Hook() => SceneManager.sceneLoaded += (scene, mode) =>
    {
        if (scene.name == RunManager.MapScene) new GameObject("MapScreen").AddComponent<MapScreen>();
    };

    RectTransform root;
    Text title, status, message;
    GameObject deckPanel;
    RectTransform deckContent;

    void Start()
    {
        var run = RunManager.Ensure();
        if (run.State == null) run.NewRun();
        EnsureCameraAndEventSystem();
        BuildUI();
        Refresh();
    }

    static void EnsureCameraAndEventSystem()
    {
        if (Camera.main == null)
        {
            var cam = new GameObject("Main Camera", typeof(Camera)).GetComponent<Camera>();
            cam.tag = "MainCamera";
            cam.orthographic = true;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color32(24, 40, 64, 255);
        }
        if (FindAnyObjectByType<EventSystem>() == null)
            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
    }

    void BuildUI()
    {
        var canvasGo = new GameObject("MapCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;
        root = (RectTransform)canvasGo.transform;

        title = Label(root, 56, TextAnchor.UpperCenter, FontStyle.Bold, new Vector2(0, -60), new Vector2(1200, 80));
        status = Label(root, 30, TextAnchor.UpperCenter, FontStyle.Normal, new Vector2(0, -150), new Vector2(1400, 50));
        message = Label(root, 28, TextAnchor.UpperCenter, FontStyle.Bold, new Vector2(0, -215), new Vector2(1400, 50));
        message.color = new Color32(255, 213, 79, 255);

        var hint = Label(root, 20, TextAnchor.LowerCenter, FontStyle.Normal, new Vector2(0, 0), new Vector2(1400, 40));
        var hrt = hint.rectTransform; hrt.anchorMin = hrt.anchorMax = hrt.pivot = new Vector2(0.5f, 0); hrt.anchoredPosition = new Vector2(0, 30);
        hint.color = new Color(1, 1, 1, 0.5f);
        hint.text = Loc.Get("map.placeholder", "（暫代地圖：M2 會換成棋盤）");

        float y = 90;
        Button(Loc.Get("map.normal", "一般戰鬥"), new Vector2(-330, y), () => RunManager.Instance.StartBattle("normal"), "normalBtn");
        Button(Loc.Get("map.elite", "菁英戰鬥"), new Vector2(0, y), () => RunManager.Instance.StartBattle("elite"), "eliteBtn");
        Button(Loc.Get("map.boss", "頭目戰"), new Vector2(330, y), () => RunManager.Instance.StartBattle("boss"), "bossBtn");
        Button(Loc.Get("map.viewDeck", "查看牌組"), new Vector2(-330, y - 120), ShowDeck, "deckBtn");
        Button(Loc.Get("map.newRun", "新冒險"), new Vector2(0, y - 120), () => { RunManager.Instance.NewRun(); Refresh(); }, "newBtn");
        Button(Loc.Get("map.testRun", "測試冒險"), new Vector2(330, y - 120),
               () => { RunManager.Instance.NewRun(deckId: "test"); Refresh(); }, "testBtn");

        BuildDeckPanel();
    }

    void Refresh()
    {
        var s = RunManager.Instance.State;
        title.text = Loc.Format("map.title", "第 {n} 大關", ("n", s.act));
        status.text = Loc.Format("map.status", "HP {hp}/{max}　金錢 {gold}　牌組 {deck} 張",
            ("hp", s.hp), ("max", s.maxHp), ("gold", s.gold), ("deck", s.deck.Count));
        message.text = s.lastMessage ?? "";
        foreach (var name in new[] { "normalBtn", "eliteBtn", "bossBtn" })
        {
            var b = root.Find(name);
            if (b != null) b.GetComponent<Button>().interactable = !s.gameOver;
        }
    }

    // ---------- 牌組檢視 ----------
    void BuildDeckPanel()
    {
        var dim = Rect(root, "DeckPanel");
        dim.anchorMin = Vector2.zero; dim.anchorMax = Vector2.one; dim.offsetMin = dim.offsetMax = Vector2.zero;
        dim.gameObject.AddComponent<Image>().color = new Color(0, 0, 0, 0.7f);
        dim.gameObject.AddComponent<Button>().onClick.AddListener(() => deckPanel.SetActive(false));

        var view = Rect(dim, "Viewport");
        view.sizeDelta = new Vector2(1500, 860);
        view.gameObject.AddComponent<Image>().color = new Color32(30, 30, 36, 245);
        view.gameObject.AddComponent<RectMask2D>();
        deckContent = Rect(view, "Content");
        deckContent.anchorMin = new Vector2(0, 1); deckContent.anchorMax = new Vector2(1, 1); deckContent.pivot = new Vector2(0.5f, 1);
        deckContent.sizeDelta = Vector2.zero;
        var grid = deckContent.gameObject.AddComponent<GridLayoutGroup>();
        grid.cellSize = new Vector2(CardView.Width * 0.75f + 8, CardView.Height * 0.75f + 8);
        grid.spacing = new Vector2(14, 14);
        grid.padding = new RectOffset(20, 20, 20, 20);
        grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        grid.constraintCount = 8;
        deckContent.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        var scroll = view.gameObject.AddComponent<ScrollRect>();
        scroll.content = deckContent; scroll.viewport = view; scroll.horizontal = false; scroll.scrollSensitivity = 40;
        deckPanel = dim.gameObject;
        deckPanel.SetActive(false);
    }

    void ShowDeck()
    {
        for (int i = deckContent.childCount - 1; i >= 0; i--) Destroy(deckContent.GetChild(i).gameObject);
        foreach (var c in RunManager.Instance.State.deck.OrderBy(c => c.id))
        {
            var data = CardFactory.CreateCard(c.id);
            if (data == null) continue;
            if (c.upgraded) data.Upgrade();
            var cell = Rect(deckContent, "Cell");
            var card = CardView.CreateDisplay(data, cell);
            var crt = (RectTransform)card.transform;
            crt.anchorMin = crt.anchorMax = crt.pivot = new Vector2(0.5f, 0.5f);
            crt.anchoredPosition = Vector2.zero; crt.localScale = Vector3.one * 0.75f;
            foreach (var g in card.GetComponentsInChildren<Graphic>()) g.raycastTarget = false;
        }
        deckPanel.SetActive(true);
        deckPanel.transform.SetAsLastSibling();
    }

    void Update()
    {
        if (deckPanel != null && deckPanel.activeSelf && (Input.GetKeyDown(KeyCode.Escape) || Input.GetMouseButtonDown(1)))
            deckPanel.SetActive(false);
        if (Input.GetKeyDown(KeyCode.F9)) { Loc.Cycle(); SceneManager.LoadScene(RunManager.MapScene); }   // 切語言後重建畫面
    }

    // ---------- 小工具 ----------
    static RectTransform Rect(Transform parent, string name)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.layer = 5;
        var rt = (RectTransform)go.transform;
        rt.SetParent(parent, false);
        return rt;
    }

    static Text Label(RectTransform parent, int size, TextAnchor align, FontStyle style, Vector2 pos, Vector2 sizeDelta)
    {
        var rt = Rect(parent, "Text");
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 1);
        rt.anchoredPosition = pos; rt.sizeDelta = sizeDelta;
        var t = rt.gameObject.AddComponent<Text>();
        t.font = CardView.UIFont; t.fontSize = size; t.alignment = align; t.fontStyle = style;
        t.color = Color.white; t.raycastTarget = false;
        return t;
    }

    void Button(string text, Vector2 pos, UnityEngine.Events.UnityAction onClick, string name)
    {
        var rt = Rect(root, name);
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(300, 90);
        rt.anchoredPosition = pos;
        rt.gameObject.AddComponent<Image>().color = new Color32(45, 70, 110, 255);
        rt.gameObject.AddComponent<Button>().onClick.AddListener(onClick);
        var t = Label(rt, 30, TextAnchor.MiddleCenter, FontStyle.Bold, Vector2.zero, Vector2.zero);
        var trt = t.rectTransform; trt.anchorMin = Vector2.zero; trt.anchorMax = Vector2.one; trt.offsetMin = trt.offsetMax = Vector2.zero;
        t.text = text;
    }
}
