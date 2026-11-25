using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// 地圖場景（M2）：2.5D 棋盤＋擲骰移動。全部在執行時生成（攝影機、EventSystem、棋盤、UI），Map 場景檔本身是空的。
/// 流程：擲 3 顆骰 → 選「全用」或「捨掉 1 顆」→ 移動（經過起點時未錨定格子重排）→ 停下的格子觸發 → 次數用完挑戰頭目。
/// </summary>
public class MapScreen : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Hook() => SceneManager.sceneLoaded += (scene, mode) =>
    {
        if (scene.name == RunManager.MapScene) new GameObject("MapScreen").AddComponent<MapScreen>();
    };

    RunState S => RunManager.Instance.State;

    MapBoardView board;
    Camera cam;
    RectTransform root, optionRow, tooltip;
    Text status, message, tooltipText, rollsText;
    GameObject rollButton, bossButton, deckPanel;
    RectTransform deckContent;
    bool moving;
    string moveNote;   // 這次移動觸發的地圖附魔（接在落點訊息前）

    void Start()
    {
        var run = RunManager.Ensure();
        if (run.State == null) run.NewRun();
        if (S.board == null || S.board.Count == 0) S.StartAct();
        EnsureCameraAndEventSystem();
        BuildBoard();
        BuildUI();
        Refresh();
        if (S.pendingRoll != null && S.pendingRoll.Count > 0) ShowOptions();   // 擲完還沒選（例如切語言重建畫面）
    }

    // ---------- 場景 ----------
    void EnsureCameraAndEventSystem()
    {
        cam = Camera.main;
        if (cam == null)
        {
            cam = new GameObject("Main Camera", typeof(Camera)).GetComponent<Camera>();
            cam.tag = "MainCamera";
        }
        cam.orthographic = true;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color32(24, 40, 64, 255);
        cam.transform.position = new Vector3(0, 0, -10);
        if (FindAnyObjectByType<EventSystem>() == null)
            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
        // 專案用 URP 2D Renderer：Sprite 預設材質需要 2D 光源，沒有光棋盤會是黑的
        if (FindAnyObjectByType<UnityEngine.Rendering.Universal.Light2D>() == null)
        {
            var light = new GameObject("Global Light 2D").AddComponent<UnityEngine.Rendering.Universal.Light2D>();
            light.lightType = UnityEngine.Rendering.Universal.Light2D.LightType.Global;
            light.intensity = 1f;
        }
    }

    void BuildBoard()
    {
        board = new GameObject("Board").AddComponent<MapBoardView>();
        board.Build(S.board);
        board.PlaceToken(S.boardPos);
        // 攝影機框住棋盤（上方留給狀態列、下方留給擲骰 UI）
        var b = board.WorldBounds();
        float aspect = (float)Screen.width / Mathf.Max(1, Screen.height);
        cam.orthographicSize = Mathf.Max(b.extents.y * 1.35f, b.extents.x / aspect * 1.15f);
        cam.transform.position = new Vector3(b.center.x, b.center.y - cam.orthographicSize * 0.08f, -10);
    }

    // ---------- UI ----------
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

        // 左上狀態
        var panel = Rect(root, "Status", new Vector2(0, 1), new Vector2(24, -24), new Vector2(560, 150));
        panel.gameObject.AddComponent<Image>().color = new Color32(15, 20, 30, 210);
        status = Label(panel, 26, TextAnchor.UpperLeft, FontStyle.Bold);
        Stretch(status.rectTransform, new Vector2(18, 12), new Vector2(-18, -12));
        status.supportRichText = true;

        // 上方訊息
        message = Label(Rect(root, "Message", new Vector2(0.5f, 1), new Vector2(0, -28), new Vector2(1000, 50)), 28, TextAnchor.MiddleCenter, FontStyle.Bold);
        Stretch(message.rectTransform);
        message.color = new Color32(255, 213, 79, 255);

        // 右上按鈕
        Button(root, Loc.Get("map.viewDeck", "查看牌組"), new Vector2(1, 1), new Vector2(-24, -24), new Vector2(220, 64), ShowDeck);
        Button(root, Loc.Get("map.newRun", "新冒險"), new Vector2(1, 1), new Vector2(-24, -100), new Vector2(220, 64), () => { RunManager.Instance.NewRun(); Reload(); });
        Button(root, Loc.Get("map.testRun", "測試冒險"), new Vector2(1, 1), new Vector2(-24, -176), new Vector2(220, 64), () => { RunManager.Instance.NewRun(deckId: "test"); Reload(); });

        // 下方：擲骰 / 選項 / 挑戰頭目
        rollsText = Label(Rect(root, "Rolls", new Vector2(0.5f, 0), new Vector2(0, 150), new Vector2(600, 40)), 24, TextAnchor.MiddleCenter, FontStyle.Bold);
        Stretch(rollsText.rectTransform);
        rollButton = Button(root, Loc.Get("map.roll", "擲骰"), new Vector2(0.5f, 0), new Vector2(0, 50), new Vector2(320, 90), Roll).gameObject;
        bossButton = Button(root, Loc.Get("map.challengeBoss", "挑戰頭目"), new Vector2(0.5f, 0), new Vector2(0, 50), new Vector2(360, 90),
                            () => RunManager.Instance.StartBattle("boss")).gameObject;
        bossButton.GetComponent<Image>().color = new Color32(150, 40, 40, 255);
        optionRow = Rect(root, "Options", new Vector2(0.5f, 0), new Vector2(0, 40), new Vector2(1400, 110));

        // 格子提示
        tooltip = Rect(root, "Tooltip", new Vector2(0, 0), Vector2.zero, new Vector2(300, 80));
        tooltip.pivot = new Vector2(0, 0);
        var tbg = tooltip.gameObject.AddComponent<Image>(); tbg.color = new Color32(15, 15, 20, 235); tbg.raycastTarget = false;
        tooltipText = Label(tooltip, 20, TextAnchor.MiddleLeft, FontStyle.Normal);
        Stretch(tooltipText.rectTransform, new Vector2(12, 6), new Vector2(-12, -6));
        tooltip.gameObject.SetActive(false);

        BuildDeckPanel();
    }

    void Refresh()
    {
        string lap = S.lap > 0 ? "　" + Loc.Format("map.lap", "第 {n} 圈", ("n", S.lap + 1)) : "";
        status.text = Loc.Format("map.title", "第 {n} 大關", ("n", S.act)) + lap + "\n" +
                      Loc.Format("map.status", "HP {hp}/{max}　金錢 {gold}　牌組 {deck} 張",
                                 ("hp", S.hp), ("max", S.maxHp), ("gold", S.gold), ("deck", S.deck.Count));
        message.text = S.lastMessage ?? "";
        rollsText.text = S.gameOver ? "" : Loc.Format("map.rollsLeft", "剩餘擲骰 {n} 次", ("n", S.rollsLeft));
        bool choosing = S.pendingRoll != null && S.pendingRoll.Count > 0;
        rollButton.SetActive(!S.gameOver && !moving && !choosing && S.rollsLeft > 0);
        bossButton.SetActive(!S.gameOver && !moving && !choosing && S.rollsLeft <= 0);
    }

    // ---------- 擲骰與選擇 ----------
    void Roll()
    {
        if (moving || S.gameOver || S.rollsLeft <= 0) return;
        var rng = S.NextRng();
        S.pendingRollFaces = Enumerable.Range(0, 3).Select(_ => rng.Next(S.dice.Count)).ToList();
        S.pendingRoll = S.pendingRollFaces.Select(i => S.dice[i].point).ToList();
        ShowOptions();
        Refresh();
    }

    /// <summary>選項：全用、或捨掉其中 1 顆；步數相同的合併。</summary>
    void ShowOptions()
    {
        ClearOptions();
        var r = S.pendingRoll;
        var faces = S.pendingRollFaces ?? new List<int> { -1, -1, -1 };
        string F(int k) => r[k] + (MapEnchants(faces[k]).Any() ? "★" : "");
        var opts = new List<(int steps, string label, List<int> used)>
            { (r.Sum(), Loc.Format("map.useAll", "全用 {a}+{b}+{c}", ("a", F(0)), ("b", F(1)), ("c", F(2))), new List<int> { 0, 1, 2 }) };
        for (int i = 0; i < 3; i++)
        {
            var kept = Enumerable.Range(0, 3).Where(k => k != i).ToList();
            opts.Add((kept.Sum(k => r[k]), Loc.Format("map.dropOne", "捨掉 {d}（用 {a}+{b}）", ("d", F(i)), ("a", F(kept[0])), ("b", F(kept[1]))), kept));
        }
        // 步數相同、且觸發的地圖附魔也相同才合併（捨掉哪顆會影響附魔時讓玩家自己選）
        string Sig((int steps, string label, List<int> used) o) =>
            o.steps + "|" + string.Join(",", o.used.SelectMany(k => MapEnchants(faces[k]).Select(e => e.mapCommand)).OrderBy(x => x));
        var unique = opts.GroupBy(Sig).Select(g => g.First()).OrderByDescending(o => o.steps).ToList();

        // 骰子結果
        var dice = Label(Rect(optionRow, "Dice", new Vector2(0.5f, 1), new Vector2(0, 60), new Vector2(800, 50)), 30, TextAnchor.MiddleCenter, FontStyle.Bold);
        Stretch(dice.rectTransform);
        dice.text = Loc.Get("map.diceResult", "骰出：") + string.Join("　", Enumerable.Range(0, 3).Select(k => $"[{F(k)}]"));

        float w = 300, gap = 20, x0 = -(unique.Count - 1) * (w + gap) / 2f;
        for (int k = 0; k < unique.Count; k++)
        {
            var (steps, label, used) = unique[k];
            int dest = (S.boardPos + steps) % S.board.Count;
            bool passStart = S.boardPos + steps >= S.board.Count;
            var btn = Button(optionRow, Loc.Format("map.steps", "{n} 步", ("n", steps)) + "\n<size=18>" + label + "</size>",
                             new Vector2(0.5f, 0.5f), new Vector2(x0 + k * (w + gap), 0), new Vector2(w, 100), () => StartCoroutine(Move(steps, used)));
            btn.GetComponentInChildren<Text>().supportRichText = true;
            var hover = btn.gameObject.AddComponent<HoverCallback>();
            hover.onEnter = () =>
            {
                board.ShowHighlight(dest);
                var t = S.board[dest];
                ShowTooltip(Loc.Get($"tile.{t.type}.name", t.type) +
                            (passStart ? "\n" + Loc.Get("map.previewPass", "（會經過起點：格子將重新排列）") : ""),
                            Input.mousePosition);
            };
            hover.onExit = () => { board.ShowHighlight(-1); tooltip.gameObject.SetActive(false); };
        }
    }

    void ClearOptions()
    {
        for (int i = optionRow.childCount - 1; i >= 0; i--) Destroy(optionRow.GetChild(i).gameObject);
        board.ShowHighlight(-1);
        tooltip.gameObject.SetActive(false);
    }

    // ---------- 移動 ----------
    IEnumerator Move(int steps, List<int> used = null)
    {
        if (moving) yield break;
        moving = true;
        var faces = S.pendingRollFaces;
        S.pendingRoll = null;
        S.pendingRollFaces = null;
        // 地圖附魔：只有實際用到的骰面才觸發
        var notes = new List<string>();
        if (used != null && faces != null)
            foreach (var k in used)
                foreach (var en in MapEnchants(faces[k]))
                    steps += ApplyMapCommand(en.mapCommand, notes);
        moveNote = notes.Count > 0 ? Loc.Get("map.enchant", "地圖附魔：") + string.Join("、", notes) : null;
        if (moveNote != null) S.lastMessage = moveNote;
        S.rollsLeft--;
        ClearOptions();
        Refresh();
        for (int i = 0; i < steps; i++)
        {
            S.boardPos = (S.boardPos + 1) % S.board.Count;
            yield return new WaitForSeconds(board.HopTo(S.boardPos));
            if (S.boardPos == 0)
            {
                // 經過（或停在）起點：未錨定的格子重新排列
                S.lap++;
                S.ReshuffleBoard();
                board.Refresh(S.board, pulse: true);
                S.lastMessage = Loc.Get("map.passStart", "經過起點：未錨定的格子重新排列");
                Refresh();
                yield return new WaitForSeconds(0.4f);
            }
        }
        moving = false;
        Land();
    }

    IEnumerable<DiceManager.enchant> MapEnchants(int faceIndex) =>
        faceIndex < 0 || faceIndex >= S.dice.Count ? Enumerable.Empty<DiceManager.enchant>()
            : S.dice[faceIndex].enchants.Where(e => e.scope == DiceManager.EnchantScope.Map && !string.IsNullOrEmpty(e.mapCommand));

    /// <summary>
    /// 地圖附魔效果指令（暫定最小集合，M4 擴充並與事件共用）：gold:+N、hp:+N、steps:+N，可用 ; 串接。
    /// 回傳額外步數。
    /// </summary>
    int ApplyMapCommand(string command, List<string> notes)
    {
        int extraSteps = 0;
        foreach (var part in command.Split(';'))
        {
            var kv = part.Trim().Split(':');
            if (kv.Length != 2 || !int.TryParse(kv[1].Trim().TrimStart('+'), out int n)) { Debug.LogWarning("[地圖附魔] 看不懂的指令：" + part); continue; }
            switch (kv[0].Trim())
            {
                case "gold": S.gold = Mathf.Max(0, S.gold + n); notes.Add(Loc.Format("map.cmdGold", "金錢 {n}", ("n", (n >= 0 ? "+" : "") + n))); break;
                case "hp": S.hp = Mathf.Clamp(S.hp + n, 0, S.maxHp); notes.Add(Loc.Format("map.cmdHp", "HP {n}", ("n", (n >= 0 ? "+" : "") + n))); break;
                case "steps": extraSteps += n; notes.Add(Loc.Format("map.cmdSteps", "步數 {n}", ("n", (n >= 0 ? "+" : "") + n))); break;
                default: Debug.LogWarning("[地圖附魔] 未知效果：" + kv[0]); break;
            }
        }
        return extraSteps;
    }

    /// <summary>停下的格子觸發。</summary>
    void Land()
    {
        var tile = S.board[S.boardPos];
        tile.visits++;
        switch (tile.type)
        {
            case "monster": RunManager.Instance.StartBattle("normal"); return;
            case "elite": RunManager.Instance.StartBattle("elite"); return;
            case "treasure":   // 暫代：M3 做正式獎勵
            {
                int gold = 25 + S.NextRng().Next(0, 26);
                S.gold += gold;
                S.lastMessage = Loc.Format("map.treasureGold", "寶箱：獲得 {n} 金錢", ("n", gold));
                break;
            }
            case "rest":       // 暫代：M3 做休息選項
            {
                int heal = Mathf.CeilToInt(S.maxHp * 0.3f);
                int before = S.hp;
                S.hp = Mathf.Min(S.maxHp, S.hp + heal);
                S.lastMessage = Loc.Format("map.rest", "休息：回復 {n} HP", ("n", S.hp - before));
                break;
            }
            case "event": S.lastMessage = Loc.Get("map.eventTodo", "事件（M4 製作中）"); break;
            case "shop": S.lastMessage = Loc.Get("map.shopTodo", "商店（M4 製作中）"); break;
            default: S.lastMessage = Loc.Get("map.backToStart", "回到起點"); break;
        }
        if (!string.IsNullOrEmpty(moveNote)) S.lastMessage = moveNote + "　" + S.lastMessage;
        moveNote = null;
        Refresh();
    }

    // ---------- 格子滑鼠提示 ----------
    void Update()
    {
        if (deckPanel != null && deckPanel.activeSelf && (Input.GetKeyDown(KeyCode.Escape) || Input.GetMouseButtonDown(1)))
            deckPanel.SetActive(false);
        if (Input.GetKeyDown(KeyCode.F9)) { Loc.Cycle(); Reload(); }

        bool overUI = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
        if (overUI || cam == null || deckPanel.activeSelf) return;
        var world = cam.ScreenToWorldPoint(Input.mousePosition);
        var hit = Physics2D.OverlapPoint(new Vector2(world.x, world.y));
        if (hit != null && hit.TryGetComponent<TileIndex>(out var ti))
        {
            var t = S.board[ti.index];
            ShowTooltip(Loc.Get($"tile.{t.type}.name", t.type) + "\n<size=16>" + Loc.Get($"tile.{t.type}.desc", "") +
                        (t.anchored ? "\n" + Loc.Get("map.anchored", "錨定") : "") + "</size>", Input.mousePosition);
        }
        else if (optionRow.childCount == 0) tooltip.gameObject.SetActive(false);
    }

    void ShowTooltip(string text, Vector2 screen)
    {
        tooltipText.supportRichText = true;
        tooltipText.text = text;
        tooltip.gameObject.SetActive(true);
        tooltip.SetAsLastSibling();
        RectTransformUtility.ScreenPointToLocalPointInRectangle(root, screen + new Vector2(16, 16), null, out var local);
        tooltip.localPosition = local;
    }

    void Reload() => SceneManager.LoadScene(RunManager.MapScene);

    // ---------- 牌組檢視 ----------
    void BuildDeckPanel()
    {
        var dim = Rect(root, "DeckPanel", Vector2.zero, Vector2.zero, Vector2.zero);
        Stretch(dim);
        dim.gameObject.AddComponent<Image>().color = new Color(0, 0, 0, 0.7f);
        dim.gameObject.AddComponent<Button>().onClick.AddListener(() => deckPanel.SetActive(false));
        var view = Rect(dim, "Viewport", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1500, 860));
        view.gameObject.AddComponent<Image>().color = new Color32(30, 30, 36, 245);
        view.gameObject.AddComponent<RectMask2D>();
        deckContent = Rect(view, "Content", new Vector2(0.5f, 1), Vector2.zero, Vector2.zero);
        deckContent.anchorMin = new Vector2(0, 1); deckContent.anchorMax = new Vector2(1, 1);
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
        foreach (var c in S.deck.OrderBy(c => c.id))
        {
            var data = CardFactory.CreateCard(c.id);
            if (data == null) continue;
            if (c.upgraded) data.Upgrade();
            var cell = Rect(deckContent, "Cell", new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            var card = CardView.CreateDisplay(data, cell);
            var crt = (RectTransform)card.transform;
            crt.anchorMin = crt.anchorMax = crt.pivot = new Vector2(0.5f, 0.5f);
            crt.anchoredPosition = Vector2.zero; crt.localScale = Vector3.one * 0.75f;
            foreach (var g in card.GetComponentsInChildren<Graphic>()) g.raycastTarget = false;
        }
        deckPanel.SetActive(true);
        deckPanel.transform.SetAsLastSibling();
    }

    // ---------- 小工具 ----------
    static RectTransform Rect(Transform parent, string name, Vector2 anchor, Vector2 pos, Vector2 size)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.layer = 5;
        var rt = (RectTransform)go.transform;
        rt.SetParent(parent, false);
        rt.anchorMin = rt.anchorMax = rt.pivot = anchor;
        rt.anchoredPosition = pos; rt.sizeDelta = size;
        return rt;
    }

    static void Stretch(RectTransform rt, Vector2 min = default, Vector2 max = default)
    {
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = min; rt.offsetMax = max;
    }

    static Text Label(RectTransform parent, int size, TextAnchor align, FontStyle style)
    {
        var rt = Rect(parent, "Text", new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        var t = rt.gameObject.AddComponent<Text>();
        t.font = CardView.UIFont; t.fontSize = size; t.alignment = align; t.fontStyle = style;
        t.color = Color.white; t.raycastTarget = false;
        return t;
    }

    static Button Button(RectTransform parent, string text, Vector2 anchor, Vector2 pos, Vector2 size, UnityEngine.Events.UnityAction onClick)
    {
        var rt = Rect(parent, "Button", anchor, pos, size);
        rt.gameObject.AddComponent<Image>().color = new Color32(45, 70, 110, 255);
        var b = rt.gameObject.AddComponent<Button>();
        b.onClick.AddListener(onClick);
        var t = Label(rt, 28, TextAnchor.MiddleCenter, FontStyle.Bold);
        Stretch(t.rectTransform);
        t.text = text;
        return b;
    }
}

/// <summary>UI 滑鼠移入/移出回呼。</summary>
public class HoverCallback : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    public System.Action onEnter, onExit;
    public void OnPointerEnter(PointerEventData e) => onEnter?.Invoke();
    public void OnPointerExit(PointerEventData e) => onExit?.Invoke();
}
