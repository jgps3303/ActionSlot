using System.Collections;
using System.Collections.Generic;
using System.Linq;
using DG.Tweening;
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
        if (S.pendingRoll != null && S.pendingRoll.Count > 0) ShowDice(animate: false);   // 擲完還沒選（例如切語言重建畫面）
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
        cam.backgroundColor = new Color32(150, 186, 118, 255);   // 草地色（背景圖載入前/邊緣）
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
        // 畫面上方約 12%、下方約 18% 留給 UI，棋盤填滿中間
        cam.orthographicSize = Mathf.Max(b.extents.y / 0.72f, b.extents.x / aspect / 0.94f);
        cam.transform.position = new Vector3(b.center.x, b.center.y - cam.orthographicSize * 0.06f, -10);
        MapBackground.Ensure(cam);   // 紙雕草原背景（棋盤後面）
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
        PaperUI.Panel(panel.gameObject.AddComponent<Image>(), PaperUI.Paper);
        status = PaperUI.InkText(Label(panel, 26, TextAnchor.UpperLeft, FontStyle.Bold));
        Stretch(status.rectTransform, new Vector2(18, 12), new Vector2(-18, -12));
        status.supportRichText = true;

        // 上方訊息
        message = Label(Rect(root, "Message", new Vector2(0.5f, 1), new Vector2(0, -28), new Vector2(1000, 50)), 28, TextAnchor.MiddleCenter, FontStyle.Bold);
        Stretch(message.rectTransform);
        PaperUI.LightText(message);

        // 右上按鈕
        Button(root, Loc.Get("map.viewDeck", "查看牌組"), new Vector2(1, 1), new Vector2(-24, -24), new Vector2(220, 64), ShowDeck);
        Button(root, Loc.Get("map.newRun", "新冒險"), new Vector2(1, 1), new Vector2(-24, -100), new Vector2(220, 64), () => { RunManager.Instance.NewRun(); Reload(); });
        Button(root, Loc.Get("map.testRun", "測試冒險"), new Vector2(1, 1), new Vector2(-24, -176), new Vector2(220, 64), () => { RunManager.Instance.NewRun(deckId: "test"); Reload(); });
        Button(root, Loc.Get("map.alchemistRun", "鍊金術士"), new Vector2(1, 1), new Vector2(-24, -252), new Vector2(220, 64), () => { RunManager.Instance.NewRun(deckId: "alchemist"); Reload(); });

        // 下方：擲骰 / 選項 / 挑戰頭目
        rollsText = Label(Rect(root, "Rolls", new Vector2(0.5f, 0), new Vector2(0, 150), new Vector2(600, 40)), 26, TextAnchor.MiddleCenter, FontStyle.Bold);
        Stretch(rollsText.rectTransform); PaperUI.LightText(rollsText);
        rollButton = Button(root, Loc.Get("map.roll", "擲骰"), new Vector2(0.5f, 0), new Vector2(0, 50), new Vector2(320, 90), Roll).gameObject;
        bossButton = Button(root, Loc.Get("map.challengeBoss", "挑戰頭目"), new Vector2(0.5f, 0), new Vector2(0, 50), new Vector2(360, 90),
                            () => RunManager.Instance.StartBattle("boss")).gameObject;
        StylePrimary(rollButton.GetComponent<Button>(), PaperUI.Green);
        StylePrimary(bossButton.GetComponent<Button>(), PaperUI.Red);
        // 骰子提示與確認：畫面下方（3D 骰子本體在棋盤中央）
        optionRow = Rect(root, "DicePanel", new Vector2(0.5f, 0), new Vector2(0, 30), new Vector2(900, 150));

        // 格子提示
        tooltip = Rect(root, "Tooltip", new Vector2(0, 0), Vector2.zero, new Vector2(300, 80));
        tooltip.pivot = new Vector2(0, 0);
        var tbg = tooltip.gameObject.AddComponent<Image>(); PaperUI.Panel(tbg, PaperUI.Paper); tbg.raycastTarget = false;
        tooltipText = PaperUI.InkText(Label(tooltip, 20, TextAnchor.MiddleLeft, FontStyle.Normal));
        Stretch(tooltipText.rectTransform, new Vector2(12, 6), new Vector2(-12, -6));
        tooltip.gameObject.SetActive(false);

        BuildDeckPanel();
        RelicBar.Ensure(RelicBar.Place.Map);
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
        rollsText.gameObject.SetActive(!choosing);
        rollButton.SetActive(!S.gameOver && !moving && !choosing && S.rollsLeft > 0);
        bossButton.SetActive(!S.gameOver && !moving && !choosing && S.rollsLeft <= 0);
    }

    // ---------- 擲骰與選擇 ----------
    // 擲出 S.mapDiceRolled 顆 → 點骰子選要用的（再點取消）→ 顆數在 [mapUseMin, mapUseMax] 內才能確認。
    // 超過上限的選擇（依點選順序）顯示紅色。
    readonly List<int> selected = new List<int>();          // 已選的骰子（索引，依點選順序）
    readonly List<MapDice3D> dice3d = new List<MapDice3D>();
    Transform diceRoot;
    const float dieSize = 0.41f;   // 地圖骰子邊長（原 0.58 的 70%）；間距與選取放大都依此計算
    Button confirmButton;
    Text confirmText, diceHint;

    void Roll()
    {
        if (moving || S.gameOver || S.rollsLeft <= 0) return;
        var rng = S.NextRng();
        int n = Mathf.Max(1, S.mapDiceRolled + Relics.Stat("map_dice"));   // 遺物：多擲骰子
        S.pendingRollFaces = Enumerable.Range(0, n).Select(_ => rng.Next(S.dice.Count)).ToList();
        S.pendingRoll = S.pendingRollFaces.Select(i => S.dice[i].point).ToList();
        ShowDice(animate: true);
        Refresh();
    }

    string FaceLabel(int k) => S.pendingRoll[k] + (MapEnchants(S.pendingRollFaces[k]).Any() ? "★" : "");

    void ShowDice(bool animate)
    {
        ClearOptions();
        selected.Clear();
        var r = S.pendingRoll;
        int n = r.Count;
        if (!optionRow.TryGetComponent<Image>(out var bg)) bg = optionRow.gameObject.AddComponent<Image>();
        bg.enabled = true;
        PaperUI.Panel(bg, new Color32(246, 238, 216, 235));

        diceHint = PaperUI.InkText(Label(Rect(optionRow, "Hint", new Vector2(0.5f, 1), new Vector2(0, -14), new Vector2(860, 40)), 24, TextAnchor.MiddleCenter, FontStyle.Bold));
        Stretch(diceHint.rectTransform, new Vector2(0, -50), new Vector2(0, -10));
        diceHint.rectTransform.anchorMin = new Vector2(0, 1);

        // 3D 骰子：棋盤中央，橫向排開
        diceRoot = new GameObject("Dice").transform;
        var center = board.WorldBounds().center;
        diceRoot.position = new Vector3(center.x, center.y + 0.2f, -2f);

        float gap = dieSize * 2.1f, x0 = -(n - 1) * gap / 2f;   // 斜放的骰子螢幕寬約 1.6 倍邊長，留間距避免重疊
        // 投擲落點：散在棋盤上、彼此不重疊
        var rng = new System.Random(Time.frameCount);
        var ext = board.WorldBounds().extents;
        var restPositions = new List<Vector3>();
        for (int k = 0; k < n; k++)
        {
            Vector3 p = Vector3.zero;
            for (int tries = 0; tries < 30; tries++)
            {
                p = new Vector3((float)(rng.NextDouble() * 2 - 1) * ext.x * 0.6f, (float)(rng.NextDouble() * 2 - 1) * ext.y * 0.55f, 0);
                if (restPositions.TrueForAll(q => Vector3.Distance(p, q) > 1.0f)) break;
            }
            restPositions.Add(p);
        }
        int landedCount = 0;
        for (int k = 0; k < n; k++)
        {
            var d = MapDice3D.Create(diceRoot, k, S.dice, dieSize);
            d.transform.localPosition = new Vector3(x0 + k * gap, 0, 0);
            int face = S.pendingRollFaces[k];
            if (animate)
            {
                // 正常投擲：拋到棋盤上隨機位置、彈跳後靜止（3D 斜視角、結果面朝上）；全部靜止後再一起移到中間
                var rest = restPositions[k];
                var from = new Vector3(rest.x * 0.3f + (k - 1) * 1.5f, -cam.orthographicSize * 1.15f, 0);
                var slot = new Vector3(x0 + k * gap, 0, 0);
                d.Throw(rest, from, face, rng.Next(4), k * 0.12f, () =>
                {
                    if (++landedCount == n)
                        DOVirtual.DelayedCall(0.4f, () => { foreach (var dd in dice3d) if (dd != null) dd.MoveTo(new Vector3(x0 + dd.Index * gap, 0, 0), 0.45f); });
                });
            }
            else d.Settle(face);
            dice3d.Add(d);
        }

        confirmButton = Button(optionRow, "", new Vector2(0.5f, 0), new Vector2(0, 16), new Vector2(360, 64), Confirm);
        confirmText = confirmButton.GetComponentInChildren<Text>();
        StylePrimary(confirmButton, PaperUI.Green);
        UpdateDiceSelection();
    }

    void ToggleDie(int k)
    {
        if (moving) return;
        if (selected.Contains(k)) selected.Remove(k); else selected.Add(k);
        UpdateDiceSelection();
    }

    bool SelectionValid => selected.Count >= S.mapUseMin && selected.Count <= S.mapUseMax;
    int SelectedSteps => selected.Sum(k => S.pendingRoll[k]);

    /// <summary>更新骰子顏色、提示、確認鈕與落點預覽。</summary>
    void UpdateDiceSelection()
    {
        for (int k = 0; k < dice3d.Count; k++)
        {
            int order = selected.IndexOf(k);
            dice3d[k].SetTint(order < 0 ? new Color(0.72f, 0.72f, 0.76f)                    // 未選：灰
                              : order < S.mapUseMax ? new Color(1f, 0.85f, 0.35f)            // 已選：金
                              : new Color(1f, 0.35f, 0.35f));                                // 超過上限：紅
            dice3d[k].transform.DOScale(dieSize * (order >= 0 ? 1.1f : 0.95f), 0.12f);   // 相對骰子大小（不可寫絕對值）
        }
        diceHint.text = Loc.Format("map.pickDice", "點選要使用的骰子（{min}～{max} 顆，再點取消）",
                                   ("min", S.mapUseMin), ("max", S.mapUseMax));
        confirmButton.interactable = SelectionValid;
        if (SelectionValid)
        {
            int steps = SelectedSteps;
            int dest = (S.boardPos + steps) % S.board.Count;
            bool passStart = S.boardPos + steps >= S.board.Count;
            var t = S.board[dest];
            confirmText.text = Loc.Format("map.confirmMove", "確認：走 {n} 步", ("n", steps));
            board.ShowHighlight(dest);
            diceHint.text += "\n<size=20>→ " + Loc.Get($"tile.{t.type}.name", t.type) +
                             (passStart ? "　" + Loc.Get("map.previewPass", "（會經過起點：格子將重新排列）") : "") + "</size>";
        }
        else
        {
            confirmText.text = selected.Count > S.mapUseMax
                ? Loc.Format("map.tooMany", "最多 {n} 顆", ("n", S.mapUseMax))
                : Loc.Format("map.needMore", "至少選 {n} 顆", ("n", S.mapUseMin));
            board.ShowHighlight(-1);
        }
        diceHint.supportRichText = true;
    }

    void Confirm()
    {
        if (!SelectionValid || moving) return;
        StartCoroutine(Move(SelectedSteps, new List<int>(selected)));
    }

    void ClearOptions()
    {
        for (int i = optionRow.childCount - 1; i >= 0; i--) Destroy(optionRow.GetChild(i).gameObject);
        // 只設透明的話仍會攔截點擊（蓋在「擲骰」按鈕上）→ 直接停用
        if (optionRow.TryGetComponent<Image>(out var bg)) bg.enabled = false;
        foreach (var d in dice3d) if (d != null) d.transform.DOKill();
        dice3d.Clear();
        if (diceRoot != null) Destroy(diceRoot.gameObject);
        diceRoot = null;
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
        // 地圖附魔：只有實際用到的骰面才觸發（指令系統，move(n) 可增加步數）
        var notes = new List<string>();
        if (used != null && faces != null)
            foreach (var k in used)
            {
                var list = MapEnchants(faces[k]).ToList();
                Debug.Log($"[MapEnchant] 骰子 {k}：骰面 #{faces[k]}（{S.dice[faces[k]].point} 點），地圖附魔 {list.Count} 個" +
                          (list.Count > 0 ? "：" + string.Join("、", list.Select(e => e.mapCommand)) : ""));
                foreach (var en in list)
                {
                    int goldBefore = S.gold;
                    var ctx = new CommandContext { S = S, rng = S.NextRng(), ui = null };
                    yield return RunCommands.Run(en.mapCommand, ctx);
                    steps += ctx.extraSteps;
                    notes.AddRange(ctx.notes);
                    Debug.Log($"[MapEnchant] 執行「{en.mapCommand}」：金錢 {goldBefore} → {S.gold}，步數 +{ctx.extraSteps}");
                    // 觸發提示：那顆骰子跳一下＋浮出結果文字
                    if (k < dice3d.Count && dice3d[k] != null)
                    {
                        dice3d[k].transform.DOPunchScale(Vector3.one * dieSize * 0.4f, 0.35f);
                        FloatText(dice3d[k].transform.position, string.Join("、", ctx.notes));
                    }
                    yield return new WaitForSeconds(0.45f);
                }
            }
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
                var pctx = new CommandContext { S = S, rng = S.NextRng(), ui = RunChoiceUI.Get() };
                yield return Relics.RunTrigger("pass_start", pctx);   // 遺物：經過起點
                if (pctx.notes.Count > 0) S.lastMessage += "　" + string.Join("、", pctx.notes);
                Refresh();
                yield return new WaitForSeconds(0.4f);
            }
        }
        yield return Land();
        moving = false;
        Refresh();
    }

    /// <summary>在世界座標位置上方浮出文字（往上飄、淡出）。</summary>
    void FloatText(Vector3 worldPos, string text)
    {
        if (string.IsNullOrEmpty(text)) return;
        Vector2 screen = cam.WorldToScreenPoint(worldPos);
        RectTransformUtility.ScreenPointToLocalPointInRectangle(root, screen, null, out var local);
        var rt = Rect(root, "FloatText", new Vector2(0.5f, 0.5f), local + new Vector2(0, 60), new Vector2(500, 50));
        var t = Label(rt, 34, TextAnchor.MiddleCenter, FontStyle.Bold);
        Stretch(t.rectTransform);
        t.horizontalOverflow = HorizontalWrapMode.Overflow; t.verticalOverflow = VerticalWrapMode.Overflow;
        t.raycastTarget = false;
        PaperUI.LightText(t);
        t.color = PaperUI.Gold;
        t.text = text;
        rt.DOAnchorPosY(rt.anchoredPosition.y + 80, 1.2f).SetEase(Ease.OutQuad);
        t.DOFade(0, 1.2f).SetEase(Ease.InQuad).OnComplete(() => { if (rt != null) Destroy(rt.gameObject); });
    }

    IEnumerable<DiceManager.enchant> MapEnchants(int faceIndex) =>
        faceIndex < 0 || faceIndex >= S.dice.Count ? Enumerable.Empty<DiceManager.enchant>()
            : S.dice[faceIndex].enchants.Where(e => e.scope == DiceManager.EnchantScope.Map && !string.IsNullOrEmpty(e.mapCommand));

    /// <summary>停下的格子觸發。</summary>
    IEnumerator Land()
    {
        var tile = S.board[S.boardPos];
        tile.visits++;
        switch (tile.type)
        {
            case "monster": RunManager.Instance.StartBattle("normal"); yield break;
            case "elite": RunManager.Instance.StartBattle("elite"); yield break;
            case "treasure":   // Rewards.csv 的 treasure 列
            {
                var ctx = new CommandContext { S = S, rng = S.NextRng(), ui = RunChoiceUI.Get() };
                yield return RunCommands.Run(GameData.Reward("treasure"), ctx);
                S.lastMessage = Loc.Get("map.treasure", "寶箱") + "：" + string.Join("、", ctx.notes);
                break;
            }
            case "rest":       // 二選一：回復 30% HP／升級一張卡（升級取消會回到選項）
            {
                var ui = RunChoiceUI.Get();
                int heal = Mathf.Min(S.maxHp - S.hp, Mathf.CeilToInt(S.maxHp * 0.3f));
                while (true)
                {
                    int pick = -1;
                    yield return ui.PickOption(Loc.Get("ui.restTitle", "休息處"), new[] {
                        Loc.Format("ui.restHeal", "休息：回復 {n} HP", ("n", heal)),
                        Loc.Get("ui.restSmith", "鍛造：升級一張行動卡") }, x => pick = x);
                    var ctx = new CommandContext { S = S, rng = S.NextRng(), ui = ui };
                    yield return RunCommands.Run(GameData.Reward(pick == 0 ? "rest_heal" : "rest_smith"), ctx);
                    if (ctx.cancelled) continue;
                    yield return Relics.RunTrigger("rest", ctx);   // 遺物：休息處
                    S.lastMessage = Loc.Get("map.restDone", "休息處") + "：" + string.Join("、", ctx.notes);
                    break;
                }
                break;
            }
            case "event":
            {
                var ev = EventDB.Get(tile.eventId) ?? EventDB.Pick(S, S.NextRng());
                if (ev == null) { S.lastMessage = Loc.Get("map.noEvent", "（沒有可用的事件）"); break; }
                yield return PlayEvent(ev, tile);
                yield break;
            }
            case "shop":
            {
                var notes = new List<string>();
                yield return ShopRunner.Run(S, RunChoiceUI.Get(), notes);
                S.lastMessage = Loc.Get("shop.title", "商店") + (notes.Count > 0 ? "：" + string.Join("、", notes) : "");
                break;
            }
            default: S.lastMessage = Loc.Get("map.backToStart", "回到起點"); break;
        }
        if (!string.IsNullOrEmpty(moveNote)) S.lastMessage = moveNote + "　" + S.lastMessage;
        moveNote = null;
        Refresh();
    }

    /// <summary>執行事件；結束後顯示結果，若事件要求開戰就進戰鬥。</summary>
    IEnumerator PlayEvent(EventDef ev, TileState tile)
    {
        var result = new EventRunner.Result();
        yield return EventRunner.Run(ev, S, tile, RunChoiceUI.Get(), result);
        board.Refresh(S.board);   // 錨定狀態可能改變
        S.lastMessage = (ev.title ?? ev.id) + (result.notes.Count > 0 ? "：" + string.Join("、", result.notes) : "");
        if (!string.IsNullOrEmpty(moveNote)) S.lastMessage = moveNote + "　" + S.lastMessage;
        moveNote = null;
        Refresh();
        if (result.battle != null && !S.gameOver) RunManager.Instance.StartBattle(result.battle);
    }

    /// <summary>F8：選一個事件直接觸發（測試用，用目前所在的格子）。</summary>
    IEnumerator DebugEvent()
    {
        moving = true;
        Refresh();
        var list = EventDB.All.OrderBy(e => e.id).ToList();
        int pick = -1;
        yield return RunChoiceUI.Get().PickOption("[Debug] 觸發事件", list.Select(e => $"{e.id}　{e.title}").Concat(new[] { Loc.Get("ui.back", "返回") }).ToList(), x => pick = x);
        if (pick >= 0 && pick < list.Count) yield return PlayEvent(list[pick], S.board[S.boardPos]);
        moving = false;
        Refresh();
    }

    /// <summary>F7：選一個遺物直接獲得（測試用）。</summary>
    IEnumerator DebugRelic()
    {
        moving = true;
        Refresh();
        var list = Relics.All.Where(r => !Relics.Has(r.id)).OrderBy(r => r.rarity).ThenBy(r => r.id).ToList();
        int pick = -1;
        yield return RunChoiceUI.Get().PickOption("[Debug] 獲得遺物",
            list.Select(r => $"{r.Name}（{r.rarity}／{r.trigger}）").Concat(new[] { Loc.Get("ui.back", "返回") }).ToList(), x => pick = x);
        if (pick >= 0 && pick < list.Count)
        {
            var ctx = new CommandContext { S = S, rng = S.NextRng(), ui = RunChoiceUI.Get() };
            yield return Relics.Gain(list[pick], ctx);
            S.lastMessage = string.Join("、", ctx.notes);
        }
        moving = false;
        Refresh();
    }

    // ---------- 格子滑鼠提示 ----------
    void Update()
    {
        if (deckPanel != null && deckPanel.activeSelf && (Input.GetKeyDown(KeyCode.Escape) || Input.GetMouseButtonDown(1)))
            deckPanel.SetActive(false);
        if (Input.GetKeyDown(KeyCode.F9)) { Loc.Cycle(); Reload(); }
        if (Input.GetKeyDown(KeyCode.F7) && !moving && !S.gameOver && (S.pendingRoll == null || S.pendingRoll.Count == 0)) StartCoroutine(DebugRelic());
        if (Input.GetKeyDown(KeyCode.F8) && !moving && !S.gameOver && (S.pendingRoll == null || S.pendingRoll.Count == 0)) StartCoroutine(DebugEvent());

        bool overUI = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
        if (!overUI && dice3d.Count > 0 && Input.GetMouseButtonDown(0) &&
            Physics.Raycast(cam.ScreenPointToRay(Input.mousePosition), out var dhit, 100f) &&
            dhit.collider.TryGetComponent<MapDice3D>(out var die))
            ToggleDie(die.Index);
        if (overUI || cam == null || deckPanel.activeSelf) return;
        var world = cam.ScreenToWorldPoint(Input.mousePosition);
        var hit = Physics2D.OverlapPoint(new Vector2(world.x, world.y));
        if (hit != null && hit.TryGetComponent<TileIndex>(out var ti))
        {
            var t = S.board[ti.index];
            ShowTooltip(Loc.Get($"tile.{t.type}.name", t.type) + "\n<size=16>" + Loc.Get($"tile.{t.type}.desc", "") +
                        (t.anchored ? "\n" + Loc.Get("map.anchored", "錨定") : "") + "</size>", Input.mousePosition);
        }
        else tooltip.gameObject.SetActive(false);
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

    void Reload() => SceneFader.Load(RunManager.MapScene);

    // ---------- 牌組檢視 ----------
    void BuildDeckPanel()
    {
        var dim = Rect(root, "DeckPanel", Vector2.zero, Vector2.zero, Vector2.zero);
        Stretch(dim);
        dim.gameObject.AddComponent<Image>().color = new Color(0.11f, 0.09f, 0.07f, 0.75f);
        dim.gameObject.AddComponent<Button>().onClick.AddListener(() => deckPanel.SetActive(false));
        var view = Rect(dim, "Viewport", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1500, 860));
        PaperUI.Panel(view.gameObject.AddComponent<Image>(), PaperUI.Paper);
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
        rt.gameObject.AddComponent<Image>();
        var b = rt.gameObject.AddComponent<Button>();
        b.onClick.AddListener(onClick);
        PaperUI.Button(b, PaperUI.Paper);
        var t = PaperUI.InkText(Label(rt, 28, TextAnchor.MiddleCenter, FontStyle.Bold));
        Stretch(t.rectTransform);
        t.text = text;
        return b;
    }

    /// <summary>主要動作按鈕（擲骰/確認/挑戰頭目）：有色紙片、白字墨邊；不能按時自動變淡。</summary>
    static void StylePrimary(Button b, Color tint)
    {
        PaperUI.Button(b, tint);
        var t = b.GetComponentInChildren<Text>();
        if (t != null) PaperUI.LightText(t);
    }
}

/// <summary>UI 滑鼠移入/移出回呼。</summary>
public class HoverCallback : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    public System.Action onEnter, onExit;
    public void OnPointerEnter(PointerEventData e) => onEnter?.Invoke();
    public void OnPointerExit(PointerEventData e) => onExit?.Invoke();
}
