using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

/// <summary>
/// 開頭畫面（Title 場景，場景檔只有一個掛這支的空物件，其餘全部執行時生成）。
/// 畫面是 tools/papercraft/tavern_scene.js 渲染的紙雕酒館分層圖（Resources/Title/tavern_*.png ＋ tavern_layout.json：
/// 每層在 3840×2160 畫面裡的裁切位置、場景重點在畫面上的位置與「1 個 3D 單位＝畫面高的幾分之幾」）。
/// 流程：標題 →「開始遊戲」鏡頭推近吧台 → 兩個紙卡立牌選職業 →「開始冒險」立牌倒下、
/// 獸人老闆的手從吧台後把棋盤放上桌 → 鏡頭推進棋盤 → 開新冒險、切到地圖。
/// 圖層順序（sortingOrder）：0 背景、1 火星、2/3 吧台後面的手（放開/舉起，用遮罩切掉吧台遠邊以下）、4 吧台（含前景凳子）、
/// 5 棋盤影子、6 棋盤、7 放在棋盤上的手、8 揚塵、9~10 立牌、11 灰塵。
/// 注意：同一個 sortingOrder 的透明圖會被 URP 2D 併成一批畫，顏色（透明度）跟著共用——每層要有自己的 order，
/// 透明度歸零時也直接關掉 renderer。
/// </summary>
public class TitleScreen : MonoBehaviour
{
    public const string SceneName = "Title";

    [Serializable] class LayerRect { public string name; public int x, y, w, h; }
    [Serializable] class Pt { public string name; public float u, v, unit; }
    [Serializable] class Layout { public int frameW, frameH; public float ppu; public LayerRect[] layers; public Pt[] points; }

    class ClassOption { public string deck, nameKey, nameFallback, descKey, descFallback, point; public bool flip; }
    static readonly ClassOption[] Classes =
    {
        new ClassOption { deck = "starter", point = "standL", flip = false,
            nameKey = "title.class.bard", nameFallback = "吟遊詩人",
            descKey = "title.class.bard.desc", descFallback = "以樂曲作戰：善用前奏、終曲與演奏，安排好行動卡的順序就能打出連段。" },
        new ClassOption { deck = "alchemist", point = "standR", flip = true,
            nameKey = "title.class.alchemist", nameFallback = "鍊金術士",
            descKey = "title.class.alchemist.desc", descFallback = "打出行動卡收集硫磺、秘銀、辰砂三種素材，湊滿三個就會練成強力效果。" },
    };

    const float SelectZoom = 2.1f, IdleZoom = 1.03f, StandeeHeight = 3.4f;   // 立牌高度（3D 場景單位）

    Layout layout;
    float fw, fh;                                   // 整張畫面的世界尺寸
    Camera cam;
    readonly Dictionary<string, SpriteRenderer> layers = new Dictionary<string, SpriteRenderer>();
    readonly Dictionary<string, Pt> points = new Dictionary<string, Pt>();
    readonly Dictionary<SpriteRenderer, Vector3> layerHome = new Dictionary<SpriteRenderer, Vector3>();

    // 鏡頭：center＋zoom（1＝整張畫面剛好蓋滿螢幕），再加上待機時的微幅晃動與震動
    Vector2 camCenter;
    float camZoom = 1.12f, sway = 1f, shakeAmp;

    enum Phase { Intro, Title, Moving, Select, Placing }
    Phase phase = Phase.Intro;

    class Standee { public ClassOption opt; public Transform tr; public SpriteRenderer sr, shadow; public Vector3 feet; public float unit, hover, fold; public RectTransform plate; }
    readonly List<Standee> standees = new List<Standee>();
    int selected = -1;

    RectTransform root;
    CanvasGroup titleGroup, selectGroup, fade;
    Text detailName, detailDesc;
    Button beginButton;
    AudioSource music, ambience, sfx;
    Sprite dot;
    readonly List<(Light2D light, float baseI, float seed, float speed)> flicker = new List<(Light2D, float, float, float)>();
    readonly List<Mote> motes = new List<Mote>();
    class Mote { public Transform tr; public SpriteRenderer sr; public Vector2 vel; public float life, maxLife, size, alpha; public bool ember; }
    float emberTimer;

    // ================================================================ 建立
    void Start()
    {
        var json = Resources.Load<TextAsset>("Title/tavern_layout");
        if (json == null) { Debug.LogError("[TitleScreen] 找不到 Resources/Title/tavern_layout.json，直接進地圖"); SceneFader.Load(RunManager.MapScene); return; }
        layout = JsonUtility.FromJson<Layout>(json.text);
        fw = layout.frameW / layout.ppu; fh = layout.frameH / layout.ppu;
        foreach (var p in layout.points) points[p.name] = p;

        EnsureCameraAndEventSystem();
        dot = MakeDotSprite();
        BuildLayers();
        BuildLights();
        BuildStandees();
        BuildUI();
        BuildAudio();
        for (int i = 0; i < 34; i++) SpawnMote(false, true);
        StartCoroutine(Intro());
    }

    void EnsureCameraAndEventSystem()
    {
        cam = Camera.main;
        if (cam == null) { cam = new GameObject("Main Camera", typeof(Camera)).GetComponent<Camera>(); cam.tag = "MainCamera"; }
        cam.orthographic = true;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color32(28, 18, 12, 255);
        if (FindAnyObjectByType<AudioListener>() == null) cam.gameObject.AddComponent<AudioListener>();
        if (FindAnyObjectByType<EventSystem>() == null) new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
        // URP 2D Renderer：Sprite 需要 2D 光源
        var global = new GameObject("Global Light 2D").AddComponent<Light2D>();
        global.lightType = Light2D.LightType.Global;
        global.intensity = 1f;
    }

    Vector2 W(string name) { var p = points[name]; return new Vector2((p.u - 0.5f) * fw, (0.5f - p.v) * fh); }
    float Unit(string name) => points[name].unit * fh;        // 該處 1 個 3D 場景單位的世界長度

    void BuildLayers()
    {
        foreach (var (name, order) in new[] { ("back", 0), ("up", 2), ("lift", 3), ("counter", 4), ("shadow", 5), ("board", 6), ("hands", 7) })
        {
            var lr = Array.Find(layout.layers, l => l.name == name);
            var tex = Resources.Load<Texture2D>("Title/tavern_" + name);
            if (lr == null || tex == null) { Debug.LogWarning($"[TitleScreen] 缺圖層 {name}"); continue; }
            tex.wrapMode = TextureWrapMode.Clamp;
            float ppu = layout.ppu * tex.width / lr.w;   // 匯入時被縮小也維持原本的世界尺寸
            var go = new GameObject("Tavern_" + name);
            go.transform.SetParent(transform, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), ppu, 0, SpriteMeshType.FullRect);
            sr.sortingOrder = order;
            go.transform.position = new Vector3((lr.x + lr.w * 0.5f - layout.frameW * 0.5f) / layout.ppu, (layout.frameH * 0.5f - (lr.y + lr.h * 0.5f)) / layout.ppu, 0);
            layers[name] = sr;
            layerHome[sr] = go.transform.position;
            if (name != "back" && name != "counter") SetAlpha(sr, 0f);
        }
        // 吧台後面的手只在「吧台遠邊那條線」以上看得到：往下沉時不會從吧台底下露出來
        if (points.ContainsKey("edge0") && points.ContainsKey("edge2"))
        {
            Vector2 a = W("edge0"), b = W("edge2");
            var maskGo = new GameObject("BehindCounterMask");
            maskGo.transform.SetParent(transform, false);
            var mask = maskGo.AddComponent<SpriteMask>();
            mask.sprite = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0f), 4f);
            maskGo.transform.position = (Vector3)(a + (b - a) * 0.5f) + Vector3.down * 0.04f;
            maskGo.transform.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(b.y - a.y, b.x - a.x) * Mathf.Rad2Deg);
            maskGo.transform.localScale = new Vector3(fw * 3f, fh * 2f, 1f);
            foreach (var n in new[] { "lift", "up" })
                if (layers.TryGetValue(n, out var sr)) sr.maskInteraction = SpriteMaskInteraction.VisibleInsideMask;
        }
    }

    void BuildLights()
    {
        void Point(string at, float radius, float intensity, Color color, float speed)
        {
            if (!points.ContainsKey(at)) return;
            var l = new GameObject("Light_" + at).AddComponent<Light2D>();
            l.transform.SetParent(transform, false);
            l.lightType = Light2D.LightType.Point;
            l.transform.position = W(at);
            l.pointLightOuterRadius = radius;
            l.pointLightInnerRadius = radius * 0.1f;
            l.intensity = intensity;
            l.color = color;
            l.falloffIntensity = 0.7f;
            flicker.Add((l, intensity, UnityEngine.Random.value * 100f, speed));
        }
        var fire = new Color(1f, 0.55f, 0.25f);
        var candle = new Color(1f, 0.72f, 0.42f);
        Point("hearth", 7.5f, 0.42f, fire, 7f);
        Point("candleL", 2.6f, 0.3f, candle, 11f);
        Point("candleR", 2.6f, 0.3f, candle, 11f);
        Point("mantelL", 1.6f, 0.22f, candle, 12f);
        Point("mantelR", 1.6f, 0.22f, candle, 12f);
        foreach (var n in new[] { "lantern0", "lantern1", "lantern2" }) Point(n, 3.6f, 0.2f, candle, 3f);
    }

    void BuildStandees()
    {
        var tex = UnitArt.Texture("dragon_card");
        if (tex == null) return;
        foreach (var opt in Classes)
        {
            if (!points.ContainsKey(opt.point)) continue;
            float unit = Unit(opt.point), h = StandeeHeight * unit;
            var go = new GameObject("Standee_" + opt.deck);
            go.transform.SetParent(transform, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0f), tex.height / h, 0, SpriteMeshType.FullRect);
            sr.flipX = opt.flip;
            sr.sortingOrder = 10;
            var feet = (Vector3)W(opt.point);
            go.transform.position = feet;
            var sh = new GameObject("Shadow").AddComponent<SpriteRenderer>();
            sh.transform.SetParent(transform, false);
            sh.sprite = dot;
            sh.color = new Color(0.1f, 0.05f, 0.02f, 0f);
            sh.sortingOrder = 9;
            sh.transform.position = feet + Vector3.down * unit * 0.05f;
            sh.transform.localScale = new Vector3(h * 0.72f / dot.bounds.size.x, h * 0.14f / dot.bounds.size.y, 1f);
            var s = new Standee { opt = opt, tr = go.transform, sr = sr, shadow = sh, feet = feet, unit = unit };
            go.transform.localScale = new Vector3(1f, 0f, 1f);
            go.SetActive(false);
            standees.Add(s);
        }
    }

    void BuildAudio()
    {
        music = gameObject.AddComponent<AudioSource>();
        music.clip = TitleAudio.Lute; music.loop = true; music.volume = 0f; music.Play();
        ambience = gameObject.AddComponent<AudioSource>();
        ambience.clip = TitleAudio.Ambience; ambience.loop = true; ambience.volume = 0f; ambience.Play();
        sfx = gameObject.AddComponent<AudioSource>();
    }

    void Play(AudioClip clip, float volume = 1f, float pitch = 1f)
    {
        if (sfx == null || clip == null) return;
        sfx.pitch = pitch;
        sfx.PlayOneShot(clip, volume);
    }

    // ================================================================ UI
    void BuildUI()
    {
        var canvasGo = new GameObject("TitleCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;
        root = (RectTransform)canvasGo.transform;

        // ---- 標題（左側直排：深色漸層底＋遊戲名＋副標＋按鈕）
        titleGroup = Group("Title");
        var shade = Rect(titleGroup.transform, "Shade", new Vector2(0, 0), new Vector2(0, 0), new Vector2(980, 0));
        shade.anchorMin = new Vector2(0, 0); shade.anchorMax = new Vector2(0, 1); shade.pivot = new Vector2(0, 0.5f);
        shade.sizeDelta = new Vector2(980, 0);
        var shadeImg = shade.gameObject.AddComponent<Image>();
        shadeImg.sprite = MakeGradientSprite(); shadeImg.raycastTarget = false;
        shadeImg.color = new Color(0.07f, 0.04f, 0.02f, 0.78f);

        var title = Label(Rect(titleGroup.transform, "GameTitle", new Vector2(0, 1), new Vector2(118, -120), new Vector2(1000, 200)), 156, TextAnchor.UpperLeft, FontStyle.Bold, TitleFont);
        title.text = Loc.Get("title.game", "Bard");
        title.color = new Color32(255, 238, 206, 255);
        var sh = title.gameObject.AddComponent<Shadow>(); sh.effectColor = new Color(0.08f, 0.04f, 0.02f, 0.85f); sh.effectDistance = new Vector2(5, -6);
        var ol = title.gameObject.AddComponent<Outline>(); ol.effectColor = new Color(0.3f, 0.16f, 0.06f, 0.9f); ol.effectDistance = new Vector2(2, -2);
        var sub = Label(Rect(titleGroup.transform, "Subtitle", new Vector2(0, 1), new Vector2(126, -322), new Vector2(900, 50)), 34, TextAnchor.UpperLeft, FontStyle.Italic);
        sub.text = Loc.Get("title.subtitle", "酒館裡的棋盤冒險");
        sub.color = new Color32(236, 206, 156, 255);
        sub.gameObject.AddComponent<Shadow>().effectColor = new Color(0, 0, 0, 0.7f);

        MenuButton(titleGroup.transform, Loc.Get("title.start", "開始遊戲"), new Vector2(122, -440), new Vector2(360, 88), 36, PaperUI.Paper, OnStart);
        MenuButton(titleGroup.transform, Loc.Get("title.quit", "離開遊戲"), new Vector2(122, -548), new Vector2(360, 72), 28, PaperUI.PaperDim, OnQuit);
        titleGroup.alpha = 0f; titleGroup.interactable = false; titleGroup.blocksRaycasts = false;

        // ---- 選職業
        selectGroup = Group("Select");
        var prompt = PaperUI.LightText(Label(Rect(selectGroup.transform, "Prompt", new Vector2(0.5f, 1), new Vector2(0, -56), new Vector2(1000, 70)), 48, TextAnchor.MiddleCenter, FontStyle.Bold));
        prompt.text = Loc.Get("title.choose", "選擇你的職業");
        var back = MenuButton(selectGroup.transform, Loc.Get("ui.back", "返回"), new Vector2(36, -36), new Vector2(200, 64), 28, PaperUI.PaperDim, OnBack);
        foreach (var s in standees)
        {
            var plate = Rect(selectGroup.transform, "Plate", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(250, 66));
            plate.gameObject.AddComponent<Image>();
            var b = plate.gameObject.AddComponent<Button>();
            PaperUI.Button(b, PaperUI.Paper);
            var st = s;
            b.onClick.AddListener(() => Select(standees.IndexOf(st)));
            var t = PaperUI.InkText(Label(plate, 30, TextAnchor.MiddleCenter, FontStyle.Bold));
            Stretch(t.rectTransform);
            t.text = Loc.Get(s.opt.nameKey, s.opt.nameFallback);
            s.plate = plate;
        }
        var panel = Rect(selectGroup.transform, "Detail", new Vector2(0.5f, 0), new Vector2(0, 36), new Vector2(1080, 190));
        panel.pivot = new Vector2(0.5f, 0);
        PaperUI.Panel(panel.gameObject.AddComponent<Image>(), PaperUI.Paper);
        detailName = PaperUI.InkText(Label(Rect(panel, "Name", new Vector2(0, 1), new Vector2(32, -20), new Vector2(700, 50)), 36, TextAnchor.UpperLeft, FontStyle.Bold));
        detailDesc = PaperUI.InkText(Label(Rect(panel, "Desc", new Vector2(0, 1), new Vector2(32, -76), new Vector2(700, 100)), 26, TextAnchor.UpperLeft, FontStyle.Normal));
        detailDesc.horizontalOverflow = HorizontalWrapMode.Wrap;
        var bt = Rect(panel, "Begin", new Vector2(1, 0.5f), new Vector2(-30, 0), new Vector2(270, 92));
        bt.pivot = new Vector2(1, 0.5f);
        bt.gameObject.AddComponent<Image>();
        beginButton = bt.gameObject.AddComponent<Button>();
        PaperUI.Button(beginButton, PaperUI.Gold);
        beginButton.onClick.AddListener(OnBegin);
        var btText = PaperUI.InkText(Label(bt, 34, TextAnchor.MiddleCenter, FontStyle.Bold));
        Stretch(btText.rectTransform);
        btText.text = Loc.Get("title.begin", "開始冒險");
        selectGroup.alpha = 0f; selectGroup.interactable = false; selectGroup.blocksRaycasts = false;
        RefreshDetail();

        // ---- 全畫面淡入用的墨色
        fade = Group("Fade");
        var black = Rect(fade.transform, "Black", Vector2.zero, Vector2.zero, Vector2.zero);
        Stretch(black);
        black.gameObject.AddComponent<Image>().color = new Color32(28, 24, 18, 255);
        fade.alpha = 1f; fade.blocksRaycasts = false;
    }

    static Font titleFont;
    static Font TitleFont => titleFont != null ? titleFont : titleFont = Font.CreateDynamicFontFromOSFont(new[] { "Georgia", "Palatino Linotype", "Times New Roman", "Microsoft JhengHei" }, 16);

    CanvasGroup Group(string name)
    {
        var rt = Rect(root, name, Vector2.zero, Vector2.zero, Vector2.zero);
        Stretch(rt);
        return rt.gameObject.AddComponent<CanvasGroup>();
    }

    Button MenuButton(Transform parent, string text, Vector2 pos, Vector2 size, int fontSize, Color tint, UnityEngine.Events.UnityAction onClick)
    {
        var rt = Rect(parent, "Button", new Vector2(0, 1), pos, size);
        rt.pivot = new Vector2(0, 1);
        rt.gameObject.AddComponent<Image>();
        var b = rt.gameObject.AddComponent<Button>();
        PaperUI.Button(b, tint);
        b.onClick.AddListener(onClick);
        var t = PaperUI.InkText(Label(rt, fontSize, TextAnchor.MiddleCenter, FontStyle.Bold));
        Stretch(t.rectTransform);
        t.text = text;
        return b;
    }

    static RectTransform Rect(Transform parent, string name, Vector2 anchor, Vector2 pos, Vector2 size)
    {
        var rt = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        rt.anchorMin = rt.anchorMax = anchor;
        rt.pivot = new Vector2(anchor.x, anchor.y);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        return rt;
    }

    static void Stretch(RectTransform rt) { rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero; }

    static Text Label(RectTransform parent, int size, TextAnchor align, FontStyle style, Font font = null)
    {
        var rt = new GameObject("Text", typeof(RectTransform)).GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        Stretch(rt);
        var t = rt.gameObject.AddComponent<Text>();
        t.font = font != null ? font : CardView.UIFont; t.fontSize = size; t.alignment = align; t.fontStyle = style;
        t.color = Color.white; t.raycastTarget = false;
        t.horizontalOverflow = HorizontalWrapMode.Overflow; t.verticalOverflow = VerticalWrapMode.Overflow;
        return t;
    }

    void RefreshDetail()
    {
        if (detailName == null) return;
        if (selected < 0)
        {
            detailName.text = Loc.Get("title.choose", "選擇你的職業");
            detailDesc.text = Loc.Get("title.pickHint", "點一下紙卡選擇職業");
            beginButton.interactable = false;
        }
        else
        {
            var o = standees[selected].opt;
            detailName.text = Loc.Get(o.nameKey, o.nameFallback);
            detailDesc.text = Loc.Get(o.descKey, o.descFallback);
            beginButton.interactable = true;
        }
    }

    // ================================================================ 流程
    IEnumerator Intro()
    {
        StartCoroutine(Tween(1.6f, t => fade.alpha = 1f - t, EaseOut));
        StartCoroutine(Tween(2.5f, t => { music.volume = 0.3f * t; ambience.volume = 0.5f * t; }));
        StartCoroutine(Tween(3.6f, t => camZoom = Mathf.Lerp(1.12f, IdleZoom, t), EaseOut));
        yield return new WaitForSeconds(0.9f);
        yield return Tween(0.8f, t => titleGroup.alpha = t, EaseOut);
        titleGroup.interactable = titleGroup.blocksRaycasts = true;
        phase = Phase.Title;
    }

    void OnStart()
    {
        if (phase != Phase.Title || !points.ContainsKey("focus")) return;
        StartCoroutine(ToSelect());
    }

    IEnumerator ToSelect()
    {
        phase = Phase.Moving;
        titleGroup.interactable = titleGroup.blocksRaycasts = false;
        Play(TitleAudio.Whoosh, 0.55f);
        StartCoroutine(Tween(0.35f, t => titleGroup.alpha = 1f - t));
        StartCoroutine(Tween(1.2f, t => sway = 1f - t));
        yield return MoveCamera(W("focus"), SelectZoom, 1.7f);
        selected = -1;
        RefreshDetail();
        for (int i = 0; i < standees.Count; i++)
        {
            StartCoroutine(StandUp(standees[i]));
            yield return new WaitForSeconds(0.16f);
        }
        yield return Tween(0.4f, t => selectGroup.alpha = t, EaseOut);
        selectGroup.interactable = selectGroup.blocksRaycasts = true;
        phase = Phase.Select;
    }

    void OnBack()
    {
        if (phase != Phase.Select) return;
        StartCoroutine(BackToTitle());
    }

    IEnumerator BackToTitle()
    {
        phase = Phase.Moving;
        selectGroup.interactable = selectGroup.blocksRaycasts = false;
        StartCoroutine(Tween(0.25f, t => selectGroup.alpha = 1f - t));
        foreach (var s in standees) StartCoroutine(FoldDown(s));
        Play(TitleAudio.Whoosh, 0.4f, 0.85f);
        StartCoroutine(Tween(1.6f, t => sway = t));
        yield return MoveCamera(Vector2.zero, IdleZoom, 1.4f);
        yield return Tween(0.4f, t => titleGroup.alpha = t, EaseOut);
        titleGroup.interactable = titleGroup.blocksRaycasts = true;
        phase = Phase.Title;
    }

    void OnQuit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    void Select(int i)
    {
        if (phase != Phase.Select || i < 0 || i >= standees.Count) return;
        if (selected != i) Play(TitleAudio.Flap, 0.6f, 1.1f);
        selected = i;
        RefreshDetail();
    }

    void OnBegin()
    {
        if (phase != Phase.Select || selected < 0) return;
        StartCoroutine(PlaceBoard(standees[selected].opt.deck));
    }

    // 立牌倒下 → 老闆的手從吧台後舉起棋盤 → 放到吧台上（悶響、震動、揚塵）→ 手放開、縮回吧台後 → 鏡頭推進棋盤 → 地圖
    IEnumerator PlaceBoard(string deck)
    {
        phase = Phase.Placing;
        selectGroup.interactable = selectGroup.blocksRaycasts = false;
        StartCoroutine(Tween(0.25f, t => selectGroup.alpha = 1f - t));
        foreach (var s in standees) { StartCoroutine(FoldDown(s)); yield return new WaitForSeconds(0.08f); }
        yield return new WaitForSeconds(0.35f);

        layers.TryGetValue("lift", out var lift);
        layers.TryGetValue("up", out var up);
        layers.TryGetValue("board", out var board);
        layers.TryGetValue("hands", out var hands);
        layers.TryGetValue("shadow", out var shadow);

        // 1. 舉起：從吧台遠邊以下升上來（遮罩切掉線以下）
        if (lift != null)
        {
            float drop = DropBelowEdge(lift);
            SetAlpha(lift, 1f);
            Play(TitleAudio.Whoosh, 0.35f, 0.7f);
            yield return Tween(0.95f, t => Offset(lift, new Vector2(0, -drop * (1f - t))), EaseOutBack);
            yield return new WaitForSeconds(0.22f);
        }
        // 2. 放下：舉起的那張淡出往下，桌上的棋盤＋手從上方一點點落下
        float fall = 0.55f;
        Play(TitleAudio.Flap, 0.5f, 0.8f);
        yield return Tween(0.16f, t =>
        {
            if (lift != null) { SetAlpha(lift, 1f - t); Offset(lift, new Vector2(0, -0.35f * t)); }
            foreach (var sr in new[] { board, hands }) if (sr != null) { SetAlpha(sr, t); Offset(sr, new Vector2(0, fall * (1f - t))); }
        }, EaseIn);
        Play(TitleAudio.Thump, 0.9f);
        shakeAmp = 0.12f;
        if (board != null) DustPuff(board.bounds);
        if (shadow != null) StartCoroutine(Tween(0.3f, t => SetAlpha(shadow, t)));
        yield return new WaitForSeconds(0.6f);

        // 3. 手放開、縮回吧台後面
        if (up != null && hands != null)
        {
            Play(TitleAudio.Flap, 0.45f, 0.9f);
            yield return Tween(0.15f, t => { SetAlpha(hands, 1f - t); SetAlpha(up, t); });
            yield return new WaitForSeconds(0.18f);
            float drop = DropBelowEdge(up);
            yield return Tween(0.7f, t => Offset(up, new Vector2(0, -drop * t)), EaseIn);
        }
        yield return new WaitForSeconds(0.2f);

        // 4. 鏡頭推進棋盤，途中切場景
        Play(TitleAudio.Whoosh, 0.6f, 1.15f);
        StartCoroutine(Tween(1.0f, t => { music.volume = 0.3f * (1f - t); ambience.volume = 0.5f * (1f - t); }));
        Vector2 target = points.ContainsKey("board") ? W("board") : camCenter;
        var push = StartCoroutine(MoveCamera(target, 5.5f, 1.5f, EaseIn));
        yield return new WaitForSeconds(0.95f);
        RunManager.Ensure().NewRun(deckId: deck);
        SceneFader.Load(RunManager.MapScene);
        yield return push;
    }

    // 這張圖要往下移多少，頂端才會落到吧台遠邊那條線以下
    float DropBelowEdge(SpriteRenderer sr)
    {
        if (!points.ContainsKey("edge0") || !points.ContainsKey("edge2")) return sr.bounds.size.y;
        Vector2 a = W("edge0"), b = W("edge2");
        var bb = sr.bounds;
        // 線是斜的：要整張都藏到線下，得看這張圖左右兩端中線比較低的那一端
        float LineY(float x) => a.y + (b.y - a.y) * (x - a.x) / (b.x - a.x);
        float lineY = Mathf.Min(LineY(bb.min.x), LineY(bb.max.x));
        return Mathf.Max(0.5f, bb.max.y - lineY + 0.1f);
    }

    IEnumerator StandUp(Standee s)
    {
        s.tr.gameObject.SetActive(true);
        Play(TitleAudio.Pop, 0.7f, 0.9f + UnityEngine.Random.value * 0.2f);
        Play(TitleAudio.Flap, 0.45f);
        yield return Tween(0.42f, t => s.fold = EaseOutBack(t));
        s.fold = 1f;
    }

    IEnumerator FoldDown(Standee s)
    {
        if (!s.tr.gameObject.activeSelf) yield break;
        Play(TitleAudio.Flap, 0.4f, 1.2f);
        float from = s.fold;
        yield return Tween(0.22f, t => s.fold = from * (1f - t), EaseIn);
        s.fold = 0f;
        s.hover = 0f;
        s.tr.gameObject.SetActive(false);
    }

    // ================================================================ 每幀
    void Update()
    {
        if (layout == null) return;
        float time = Time.time;
        foreach (var (light, baseI, seed, speed) in flicker)
            if (light != null) light.intensity = baseI * (0.82f + 0.36f * Mathf.PerlinNoise(seed, time * speed * 0.35f));

        // 立牌：滑過抬起、選中保持抬起、沒選中的變暗
        int hovered = -1;
        if (phase == Phase.Select)
        {
            bool overUI = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
            Vector2 m = cam.ScreenToWorldPoint(Input.mousePosition);
            for (int i = 0; i < standees.Count; i++)
            {
                var b = standees[i].sr.bounds;
                if (!overUI && m.x > b.min.x && m.x < b.max.x && m.y > b.min.y && m.y < b.max.y) hovered = i;
            }
            if (hovered >= 0 && Input.GetMouseButtonDown(0)) Select(hovered);
            if (Input.GetKeyDown(KeyCode.Escape)) OnBack();
        }
        for (int i = 0; i < standees.Count; i++)
        {
            var s = standees[i];
            float want = (i == hovered || i == selected) ? 1f : 0f;
            s.hover = Mathf.MoveTowards(s.hover, want, Time.deltaTime * 6f);
            float h = EaseOut(s.hover);
            s.tr.position = s.feet + Vector3.up * (h * 0.22f * s.unit);
            s.tr.localScale = new Vector3(1f + 0.04f * h, Mathf.Max(0.0001f, s.fold) * (1f + 0.04f * h), 1f);
            float dim = (selected >= 0 && i != selected) ? 0.62f : 1f;
            var c = Color.Lerp(s.sr.color, new Color(dim, dim, dim, 1f), Time.deltaTime * 8f);
            s.sr.color = c;
            s.shadow.color = new Color(0.1f, 0.05f, 0.02f, 0.5f * Mathf.Clamp01(s.fold) * (1f - 0.35f * h));
        }

        // 灰塵與火星
        emberTimer -= Time.deltaTime;
        if (emberTimer <= 0f && points.ContainsKey("hearth")) { SpawnMote(true, false); emberTimer = 0.25f + UnityEngine.Random.value * 0.45f; }
        for (int i = motes.Count - 1; i >= 0; i--)
        {
            var m = motes[i];
            m.life += Time.deltaTime;
            float k = m.life / m.maxLife;
            if (k >= 1f) { if (m.ember) { Destroy(m.tr.gameObject); motes.RemoveAt(i); } else Respawn(m, false); continue; }
            m.vel += new Vector2(Mathf.PerlinNoise(m.size * 50f, time * 0.4f) - 0.5f, 0f) * Time.deltaTime * (m.ember ? 0.9f : 0.12f);
            m.tr.position += (Vector3)(m.vel * Time.deltaTime);
            float a = m.alpha * Mathf.Sin(k * Mathf.PI);
            var col = m.sr.color; col.a = a; m.sr.color = col;
        }
    }

    void LateUpdate()
    {
        if (layout == null || cam == null) return;
        float aspect = cam.aspect;
        float baseSize = Mathf.Min(fh * 0.5f, fw * 0.5f / aspect);
        float time = Time.time;
        float zoom = camZoom * (1f + 0.006f * sway * Mathf.Sin(time * 0.31f));
        float size = baseSize / zoom;
        Vector2 c = camCenter + sway * new Vector2(Mathf.Sin(time * 0.21f) * 0.16f, Mathf.Sin(time * 0.27f + 1f) * 0.08f);
        if (shakeAmp > 0.001f) { c += UnityEngine.Random.insideUnitCircle * shakeAmp; shakeAmp = Mathf.MoveTowards(shakeAmp, 0f, Time.deltaTime * 0.45f); }
        float hw = size * aspect, hh = size;
        c.x = Mathf.Clamp(c.x, -fw * 0.5f + hw, fw * 0.5f - hw);
        c.y = Mathf.Clamp(c.y, -fh * 0.5f + hh, fh * 0.5f - hh);
        cam.orthographicSize = size;
        cam.transform.position = new Vector3(c.x, c.y, -10f);

        // 名牌跟著立牌頭頂（腳下會被底部的說明面板蓋住）
        foreach (var s in standees)
        {
            if (s.plate == null) continue;
            var screen = cam.WorldToScreenPoint(s.tr.position + Vector3.up * s.unit * (StandeeHeight * Mathf.Max(0.3f, s.fold) + 0.55f));
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(root, screen, null, out var local))
            {
                s.plate.anchorMin = s.plate.anchorMax = new Vector2(0.5f, 0.5f);
                s.plate.anchoredPosition = local;
            }
            s.plate.gameObject.SetActive(s.fold > 0.5f);
        }
    }

    // ================================================================ 小工具
    IEnumerator MoveCamera(Vector2 center, float zoom, float dur, Func<float, float> ease = null)
    {
        Vector2 c0 = camCenter; float z0 = camZoom;
        yield return Tween(dur, t =>
        {
            camZoom = Mathf.Lerp(z0, zoom, t);
            // 放大時中心跟著縮放比例走（看起來是往目標「推進」而不是平移）
            float k = (1f / z0 - 1f / camZoom) / Mathf.Max(0.0001f, 1f / z0 - 1f / zoom);
            if (Mathf.Abs(zoom - z0) < 0.01f) k = t;
            camCenter = Vector2.Lerp(c0, center, k);
        }, ease ?? EaseInOut);
    }

    static IEnumerator Tween(float dur, Action<float> f, Func<float, float> ease = null)
    {
        for (float t = 0; t < dur; t += Time.deltaTime)
        {
            float k = Mathf.Clamp01(t / dur);
            f(ease != null ? ease(k) : k);
            yield return null;
        }
        f(ease != null ? ease(1f) : 1f);
    }

    static float EaseOut(float t) => 1f - (1f - t) * (1f - t) * (1f - t);
    static float EaseIn(float t) => t * t * t;
    static float EaseInOut(float t) => t < 0.5f ? 4f * t * t * t : 1f - Mathf.Pow(-2f * t + 2f, 3f) * 0.5f;
    static float EaseOutBack(float t) { const float c1 = 1.70158f, c3 = c1 + 1f; return 1f + c3 * Mathf.Pow(t - 1f, 3f) + c1 * Mathf.Pow(t - 1f, 2f); }

    static void SetAlpha(SpriteRenderer sr, float a) { var c = sr.color; c.a = a; sr.color = c; sr.enabled = a > 0.001f; }
    void Offset(SpriteRenderer sr, Vector2 o) { if (layerHome.TryGetValue(sr, out var home)) sr.transform.position = home + (Vector3)o; }

    void SpawnMote(bool ember, bool anywhere)
    {
        var go = new GameObject(ember ? "Ember" : "Dust");
        go.transform.SetParent(transform, false);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = dot;
        sr.sortingOrder = ember ? 1 : 11;
        var m = new Mote { tr = go.transform, sr = sr, ember = ember };
        motes.Add(m);
        Respawn(m, anywhere);
    }

    void Respawn(Mote m, bool anywhere)
    {
        var r = UnityEngine.Random.value;
        if (m.ember)
        {
            var h = W("hearth");
            m.tr.position = h + new Vector2((UnityEngine.Random.value - 0.5f) * 1.6f, 0.3f);
            m.vel = new Vector2((UnityEngine.Random.value - 0.5f) * 0.3f, 0.9f + UnityEngine.Random.value * 0.8f);
            m.maxLife = 1.4f + UnityEngine.Random.value * 1.2f;
            m.size = 0.05f + UnityEngine.Random.value * 0.05f;
            m.alpha = 0.9f;
            m.sr.color = new Color(1f, 0.55f + 0.3f * r, 0.2f, 0f);
        }
        else
        {
            // 灰塵：在畫面上半部的燈光裡慢慢飄
            m.tr.position = new Vector2((UnityEngine.Random.value - 0.5f) * fw * 0.9f, (UnityEngine.Random.value - 0.15f) * fh * 0.5f);
            m.vel = new Vector2((UnityEngine.Random.value - 0.5f) * 0.12f, 0.03f + UnityEngine.Random.value * 0.08f);
            m.maxLife = 6f + UnityEngine.Random.value * 8f;
            m.size = 0.04f + UnityEngine.Random.value * 0.07f;
            m.alpha = 0.18f + UnityEngine.Random.value * 0.3f;
            m.sr.color = new Color(1f, 0.9f, 0.72f, 0f);
        }
        m.life = anywhere ? UnityEngine.Random.value * m.maxLife : 0f;
        float s = m.size / dot.bounds.size.x;
        m.tr.localScale = new Vector3(s, s, 1f);
    }

    // 棋盤落桌時兩側揚起的灰
    void DustPuff(Bounds b)
    {
        for (int i = 0; i < 16; i++)
        {
            var go = new GameObject("Puff");
            go.transform.SetParent(transform, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = dot;
            sr.sortingOrder = 8;
            bool left = i % 2 == 0;
            var start = new Vector2(left ? b.min.x + b.size.x * 0.06f : b.max.x - b.size.x * 0.06f, b.min.y + b.size.y * (0.1f + UnityEngine.Random.value * 0.5f));
            var dir = new Vector2((left ? -1f : 1f) * (0.6f + UnityEngine.Random.value), 0.25f + UnityEngine.Random.value * 0.5f);
            StartCoroutine(Puff(go.transform, sr, start, dir, 0.18f + UnityEngine.Random.value * 0.22f));
        }
    }

    IEnumerator Puff(Transform tr, SpriteRenderer sr, Vector2 start, Vector2 dir, float size)
    {
        float dur = 0.7f + UnityEngine.Random.value * 0.4f;
        yield return Tween(dur, t =>
        {
            tr.position = start + dir * EaseOut(t) * 0.9f;
            float s = size * (1f + t * 1.6f) / dot.bounds.size.x;
            tr.localScale = new Vector3(s, s, 1f);
            sr.color = new Color(0.86f, 0.76f, 0.62f, 0.45f * (1f - t));
        });
        Destroy(tr.gameObject);
    }

    static Sprite MakeDotSprite()
    {
        const int n = 64;
        var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "TitleDot" };
        var px = new Color32[n * n];
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float dx = (x + 0.5f) / n * 2f - 1f, dy = (y + 0.5f) / n * 2f - 1f;
                float a = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy));
                px[y * n + x] = new Color32(255, 255, 255, (byte)(a * a * 255));
            }
        tex.SetPixels32(px);
        tex.Apply(false, true);
        return Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), n);
    }

    // 左邊深、往右透明的漸層（標題文字的底）
    static Sprite MakeGradientSprite()
    {
        const int n = 128;
        var tex = new Texture2D(n, 1, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "TitleShade" };
        var px = new Color32[n];
        for (int x = 0; x < n; x++) { float t = x / (n - 1f); px[x] = new Color32(255, 255, 255, (byte)(255 * Mathf.Pow(1f - t, 1.6f))); }
        tex.SetPixels32(px);
        tex.Apply(false, true);
        return Sprite.Create(tex, new Rect(0, 0, n, 1), new Vector2(0.5f, 0.5f), 100f);
    }
}
