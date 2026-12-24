using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using DG.Tweening;

public class TimeLineManager : MonoBehaviour
{
    public RectTransform TimeLineRect;
    public GameObject playerIconPrefab;
    public GameObject enemyIconPrefab;
    public GameObject summonIconPrefab;

    public DeckManager DM;
    public DiceManager diceManager;
    public ActionBarManager actionBarManager;
    public bool check = false;

    /// <summary>時間軸上的一個單位。progress 0→1 跑完一圈，≥1 即輪到它（可被推條推到 &gt;1 排隊、拉條拉到 &lt;0）。</summary>
    [System.Serializable]
    public class TimelineEntry
    {
        public GameObject owner;
        public RectTransform icon;
        public float progress;
        public float nextOffset;   // 「下次行動提前/推遲」：回合結束時才加到 progress
        public float baseY;        // 頭像在時間軸上的原本高度（重疊時上下錯開，以此為基準）
    }

    public List<TimelineEntry> entries = new List<TimelineEntry>();

    /// <summary>一圈總里程。速度 100 跑一圈需要 10000/100 = 100 行動值。</summary>
    public const float LapDistance = 10000f;
    /// <summary>倍速 1 時，每秒流逝的行動值（100 → 速度 100 一秒一圈）。</summary>
    public const float ActionValuePerSecond = 100f;

    [Tooltip("推遲區（負數進度）的下限，0.5＝最多推遲到 -50%。只有「自己推遲自己」能進入；被別人推遲最多到 0%")]
    [Range(0f, 1f)] public float delayZone = 0.5f;

    [Tooltip("時間軸倍速（1 = 原速）。只影響等待時間，不影響誰先行動。")]
    public float timeScale = 1f;
    [Tooltip("icon 追上實際位置的平滑度（越大越快；推/拉條時是滑過去而不是瞬移）")]
    public float iconFollowSharpness = 15f;

    private float TimeLineLength;
    private bool isPaused = false;
    private GameObject currentTurnActor = null;
    private RectTransform currentTurnIcon = null;
    private bool hasReachedEnd = false;
    private bool playerActing = false;
    private bool battleOver = false;

    void OnEnable() => Unit.AnyDied += HandleUnitDied;
    void OnDisable() => Unit.AnyDied -= HandleUnitDied;

    void Awake()
    {
        Instance = this;
        // 冒險中：依遭遇生成敵人（要在 Start 建立時間軸頭像之前）
        EncounterSpawner.SpawnIfRun();
    }

    void Start()
    {
        TimeLineLength = TimeLineRect.rect.width;
        BuildDelayZone();
        DM = FindAnyObjectByType<DeckManager>();
        actionBarManager = FindAnyObjectByType<ActionBarManager>();
        InitializeCharacters();
        BattleBackground.Ensure(TimeLineRect);   // 戰鬥背景圖（畫布最底層）
        BattleLayout.Apply(TimeLineRect);        // 場景 UI 改錨到畫面邊緣（自適應解析度）
        { var pd = FindAnyObjectByType<PlayerData>(); if (pd != null) UnitArt.Apply(pd.transform as RectTransform, "dragon_card", flip: true); }   // 試做：角色紙卡立牌
        foreach (var em in FindObjectsByType<EnemyManager>(FindObjectsSortMode.None)) UnitArt.GroundShadow(em.transform as RectTransform);   // 敵人腳下陰影
        BattleHUD.Ensure(TimeLineRect);   // 測試用 HUD：HP/格擋/buff、牌堆預覽
        BattleRelics.Begin();             // 冒險中：遺物列＋ battle_start 觸發
        Alchemy.ResetBattle();            // 鍊金術士：素材槽清空
        AlchemyPanel.Ensure();            // 有鍊金術士的卡才會顯示
    }

    void InitializeCharacters()
    {
        // 玩家
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player != null)
        {
            CreateIcon(playerIconPrefab, player);
        }

        // 敵人
        GameObject[] enemies = GameObject.FindGameObjectsWithTag("Enemy");
        foreach (GameObject enemy in enemies)
        {
            EnemyManager EM = enemy.GetComponent<EnemyManager>();
            if (EM != null && EM.enemyData != null && !EM.IsDead)
                CreateIcon(enemyIconPrefab, enemy);
        }
    }

    void CreateIcon(GameObject prefab, GameObject owner)
    {
        GameObject iconObj = Instantiate(prefab, TimeLineRect);
        RectTransform iconRect = iconObj.GetComponent<RectTransform>();
        iconRect.anchoredPosition = new Vector2(ProgressToX(0f), iconRect.anchoredPosition.y);   // 0% 在推遲區右邊界

        StyleIcon(iconRect, owner, prefab == summonIconPrefab);
        entries.Add(new TimelineEntry { owner = owner, icon = iconRect, baseY = iconRect.anchoredPosition.y });
        // 滑鼠移上頭像：顯示名稱、速度、進度
        if (iconObj.TryGetComponent<UnityEngine.UI.Graphic>(out var g)) g.raycastTarget = true;
        iconObj.AddComponent<TimelineIconHover>().Init(this, owner);
    }

    /// <summary>
    /// 頭像改成紙片圓章：玩家綠、敵人紅、召喚物藍，中間寫一個字（Text.csv 的 enemy.&lt;id&gt;.icon，沒有就用名字第一個字）。
    /// 首領：大一號＋金框。
    /// </summary>
    static void StyleIcon(RectTransform icon, GameObject owner, bool summon)
    {
        Color tint = summon ? PaperUI.Blue : owner.CompareTag("Player") ? PaperUI.Green : PaperUI.Red;
        bool boss = owner.TryGetComponent<EnemyManager>(out var em) && em.isBoss;
        if (icon.TryGetComponent<UnityEngine.UI.Image>(out var img)) PaperUI.Disc(img, boss ? PaperUI.Gold : tint);
        icon.sizeDelta = boss ? new Vector2(72, 72) : new Vector2(64, 64);
        if (boss)
        {
            // 金色底圓上再疊一個小一圈的紅圓 → 金框
            var inner = new GameObject("Inner", typeof(RectTransform)).GetComponent<RectTransform>();
            inner.gameObject.layer = icon.gameObject.layer;
            inner.SetParent(icon, false);
            inner.anchorMin = Vector2.zero; inner.anchorMax = Vector2.one;
            inner.offsetMin = new Vector2(6, 6); inner.offsetMax = new Vector2(-6, -6);
            var iimg = inner.gameObject.AddComponent<UnityEngine.UI.Image>();
            PaperUI.Disc(iimg, tint, shadow: false);
            iimg.raycastTarget = false;
        }
        string name = owner.TryGetComponent<Unit>(out var u) ? u.DisplayName : owner.name;
        if (em != null && !string.IsNullOrEmpty(em.enemyId))
        {
            string key = $"enemy.{em.enemyId}.icon";
            string mark = Loc.Get(key, "");
            if (!string.IsNullOrEmpty(mark) && mark != key) name = mark;
        }
        var label = new GameObject("Initial", typeof(RectTransform)).GetComponent<RectTransform>();
        label.gameObject.layer = icon.gameObject.layer;
        label.SetParent(icon, false);
        label.anchorMin = Vector2.zero; label.anchorMax = Vector2.one; label.offsetMin = label.offsetMax = Vector2.zero;
        var t = label.gameObject.AddComponent<UnityEngine.UI.Text>();
        t.font = CardView.UIFont; t.fontSize = boss ? 34 : 30; t.fontStyle = FontStyle.Bold; t.alignment = TextAnchor.MiddleCenter;
        t.raycastTarget = false;
        t.text = string.IsNullOrEmpty(name) ? "?" : name.Substring(0, 1);
        PaperUI.LightText(t);
    }

    TimelineEntry Find(GameObject owner) => entries.Find(e => e.owner == owner);

    public static TimeLineManager Instance { get; private set; }
    public GameObject CurrentActor => currentTurnActor;
    public float ProgressOf(GameObject owner) { var e = Find(owner); return e != null ? e.progress : 0f; }

    /// <summary>
    /// 推/拉條規則（實際結算與預覽共用）：
    /// - 自己推遲自己（被推的是目前行動者）：可進推遲區，下限 -delayZone
    /// - 被別人推遲：最多推到 0%；原本就在推遲區的不會被推得更深
    /// 這樣再快的玩家、再多的推條卡，也只能把敵人壓在起點，敵人仍會照速度前進行動。
    /// </summary>
    public float ShiftProgress(float progress, float delta, bool self)
    {
        if (delta >= 0f) return progress + delta;
        float floor = self ? -delayZone : Mathf.Min(progress, 0f);
        return Mathf.Max(floor, progress + delta);
    }

    /// <summary>「下次行動」偏移：別人給的推遲不能讓偏移變成負數（不會因此進推遲區）。</summary>
    public float ShiftNextOffset(float offset, float delta, bool self)
    {
        float v = Mathf.Clamp(offset + delta, -1f, 1f);
        if (!self && delta < 0f) v = Mathf.Max(v, Mathf.Min(offset, 0f));
        return v;
    }

    /// <summary>進度 → 時間軸上的 x：左端＝-delayZone（推遲區），推遲區右邊界＝0%，右端＝100%。</summary>
    public float ProgressToX(float progress)
    {
        float span = 1f + delayZone;
        return TimeLineLength * (Mathf.Clamp(progress, -delayZone, 1f) + delayZone) / span;
    }

    /// <summary>時間軸底條（紙片）、推遲區（牛皮紙）、0% 分隔線、25% 刻度。</summary>
    void BuildDelayZone()
    {
        if (TimeLineRect.TryGetComponent<UnityEngine.UI.Image>(out var barImg)) PaperUI.Panel(barImg, PaperUI.Paper);
        for (int i = 1; i <= 4; i++)
        {
            var tick = new GameObject("Tick" + i * 25, typeof(RectTransform)).GetComponent<RectTransform>();
            tick.gameObject.layer = TimeLineRect.gameObject.layer;
            tick.SetParent(TimeLineRect, false);
            tick.anchorMin = new Vector2(0, 0); tick.anchorMax = new Vector2(0, 1); tick.pivot = new Vector2(0.5f, 0.5f);
            bool end = i == 4;
            tick.sizeDelta = new Vector2(end ? 5 : 2, end ? -10 : -30);
            tick.anchoredPosition = new Vector2(ProgressToX(i * 0.25f) - (end ? 8 : 0), 0);
            var timg = tick.gameObject.AddComponent<UnityEngine.UI.Image>();
            timg.color = end ? (Color)PaperUI.Gold : (Color)PaperUI.InkSoft; timg.raycastTarget = false;
        }
        if (delayZone <= 0f) return;
        float w = ProgressToX(0f);
        var zone = new GameObject("DelayZone", typeof(RectTransform)).GetComponent<RectTransform>();
        zone.gameObject.layer = TimeLineRect.gameObject.layer;
        zone.SetParent(TimeLineRect, false);
        zone.anchorMin = new Vector2(0, 0); zone.anchorMax = new Vector2(0, 1); zone.pivot = new Vector2(0, 0.5f);
        zone.sizeDelta = new Vector2(w - 5, -10); zone.anchoredPosition = new Vector2(5, 0);
        var img = zone.gameObject.AddComponent<UnityEngine.UI.Image>();
        PaperUI.Panel(img, new Color32(178, 150, 108, 200), shadow: false, border: false); img.raycastTarget = false;
        zone.SetSiblingIndex(0);

        var line = new GameObject("ZeroLine", typeof(RectTransform)).GetComponent<RectTransform>();
        line.gameObject.layer = zone.gameObject.layer;
        line.SetParent(TimeLineRect, false);
        line.anchorMin = new Vector2(0, 0); line.anchorMax = new Vector2(0, 1); line.pivot = new Vector2(0.5f, 0.5f);
        line.sizeDelta = new Vector2(3, -6); line.anchoredPosition = new Vector2(w, 0);
        var limg = line.gameObject.AddComponent<UnityEngine.UI.Image>();
        limg.color = PaperUI.Ink; limg.raycastTarget = false;
        line.SetSiblingIndex(1);

        var label = new GameObject("Label", typeof(RectTransform)).GetComponent<RectTransform>();
        label.gameObject.layer = zone.gameObject.layer;
        label.SetParent(zone, false);
        label.anchorMin = Vector2.zero; label.anchorMax = Vector2.one; label.offsetMin = label.offsetMax = Vector2.zero;
        var t = label.gameObject.AddComponent<UnityEngine.UI.Text>();
        t.font = CardView.UIFont; t.fontSize = 18; t.alignment = TextAnchor.LowerCenter; t.raycastTarget = false;
        t.color = new Color32(255, 248, 230, 220);
        t.alignment = TextAnchor.MiddleCenter; t.fontStyle = FontStyle.Bold;
        t.text = Loc.Get("ui.delayZone", "推遲");
    }

    // ---------- 推/拉條預覽：被影響的單位在結算後的位置顯示閃爍虛影 ----------
    readonly Dictionary<TimelineEntry, RectTransform> ghosts = new Dictionary<TimelineEntry, RectTransform>();

    /// <summary>
    /// 依預覽的推拉條結果顯示虛影（空清單＝清除）。
    /// 當前行動者（玩家）顯示「這回合結束後重新起跑的位置」；其他單位顯示立即推/拉後的位置。
    /// </summary>
    public void ShowPreview(List<CardData.TimelineShift> shifts)
    {
        var pred = new Dictionary<TimelineEntry, float>();
        var predNext = new Dictionary<TimelineEntry, float>();
        foreach (var e in entries) { pred[e] = e.progress; predNext[e] = e.nextOffset; }
        bool any = false;
        if (shifts != null)
            foreach (var sh in shifts)
            {
                if (sh.resetAll)
                {
                    foreach (var e in entries) { pred[e] = e.owner == currentTurnActor ? 1f : 0f; predNext[e] = 0f; }
                    any = true; continue;
                }
                var en = sh.unit != null ? Find(sh.unit.gameObject) : null;
                if (en == null) continue;
                bool self = en.owner == currentTurnActor;
                if (sh.nextTurn) predNext[en] = ShiftNextOffset(predNext[en], sh.percent / 100f, self);
                else pred[en] = ShiftProgress(pred[en], sh.percent / 100f, self);
                any = true;
            }

        var keep = new HashSet<TimelineEntry>();
        if (any)
            foreach (var e in entries)
            {
                if (e.icon == null) continue;
                bool isCurrent = e.owner == currentTurnActor;
                bool changed = Mathf.Abs(pred[e] - e.progress) > 1e-4f || (isCurrent && Mathf.Abs(predNext[e] - e.nextOffset) > 1e-4f);
                if (!changed) continue;
                float shown = isCurrent ? pred[e] - 1f + predNext[e] : pred[e];
                var g = GetGhost(e);
                g.anchoredPosition = new Vector2(ProgressToX(shown), e.icon.anchoredPosition.y);
                keep.Add(e);
            }
        foreach (var k in ghosts.Keys.Where(k => !keep.Contains(k)).ToList())
        {
            if (ghosts[k] != null)
            {
                if (ghosts[k].TryGetComponent<CanvasGroup>(out var kcg)) kcg.DOKill();
                Destroy(ghosts[k].gameObject);
            }
            ghosts.Remove(k);
        }
    }

    RectTransform GetGhost(TimelineEntry e)
    {
        if (ghosts.TryGetValue(e, out var g) && g != null) return g;
        var go = Instantiate(e.icon.gameObject, TimeLineRect);
        go.name = e.icon.name + "_Preview";
        foreach (var mb in go.GetComponentsInChildren<MonoBehaviour>())
            if (!(mb is UnityEngine.UI.Graphic) && !(mb is UnityEngine.UI.Mask) && !(mb is UnityEngine.UI.RectMask2D)) Destroy(mb);
        // 不能用 GetComponent() ?? AddComponent()：編輯器中缺少的元件會回傳「假 null」物件，?? 判斷不到
        if (!go.TryGetComponent<CanvasGroup>(out var cg)) cg = go.AddComponent<CanvasGroup>();
        cg.blocksRaycasts = false; cg.interactable = false;
        cg.alpha = 0.75f;
        cg.DOFade(0.15f, 0.45f).SetLoops(-1, LoopType.Yoyo);
        g = (RectTransform)go.transform;
        g.SetAsLastSibling();
        ghosts[e] = g;
        return g;
    }

    public void RemoveIcon(GameObject owner)
    {
        var entry = Find(owner);
        if (entry == null) return;
        if (currentTurnActor == owner)
            EndTurn();
        if (entry.icon != null) Destroy(entry.icon.gameObject);
        entries.Remove(entry);
        Debug.Log("Removed ICON for: " + owner.name);
    }

    void Update()
    {
        if (battleOver) return;
        UpdateIconVisuals();
        if (isPaused)
        {
            ActionStart();
            return;
        }
        UpdateIconsProgress();
    }

    public void Accept()
    {
        // 指定目標中不能確認出牌（那張卡還沒入槽）
        if (actionBarManager != null && actionBarManager.IsTargeting) return;
        // 格數超支（例如換掉了帶 +臨時行動槽 前奏的第一張）：不能出牌
        if (actionBarManager != null && actionBarManager.IsOverBudget)
        {
            BattleHUD.Toast(CardDatabase.Text("ui.overBudget", "行動槽不足：請取消卡牌或調整順序"));
            return;
        }
        check = true;
    }

    public void ActionStart()
    {
        if (currentTurnActor != null && currentTurnActor.CompareTag("Player"))
        {
            // 只啟動一次出牌流程：消耗掉 check，並以 playerActing 擋住執行中再按確認
            if (check && !playerActing)
            {
                check = false;
                playerActing = true;
                StartCoroutine(PlayerActionCoroutine());
            }
        }
    }

    float GetOwnerSpeed(GameObject owner)
    {
        if (owner == null) return 0f;
        var unit = owner.GetComponent<Unit>();
        if (unit != null) return unit.GetSpeed();
        var sp = owner.GetComponent<ISpeedProvider>();
        return sp != null ? sp.GetSpeed() : 0f;
    }

    bool IsRunning(TimelineEntry e) => e.owner != null && e.owner != currentTurnActor;

    /// <summary>每秒前進的進度（progress 0→1 為一圈）＝ 速度 × 每秒行動值 ÷ 總里程。</summary>
    float ProgressPerSecond(GameObject owner) => GetOwnerSpeed(owner) * ActionValuePerSecond / LapDistance;

    /// <summary>
    /// 推進時間。每幀推進「這幀的時間」與「最近一位到終點還要多久」取小者——
    /// 有人到終點時剛好停在那一刻（進度正好 1），不會衝過頭，也不受影格率影響。
    /// </summary>
    void UpdateIconsProgress()
    {
        if (hasReachedEnd) return;

        // 已有單位在終點排隊（同時到達、或被推條推到 ≥100%）→ 時間不前進，直接輪下一位
        var next = PickArrived();
        if (next == null)
        {
            float tArrive = TimeToNextArrival();
            float step = Mathf.Min(Time.deltaTime * timeScale, tArrive);
            foreach (var e in entries)
                if (IsRunning(e)) e.progress += ProgressPerSecond(e.owner) * step;

            if (step >= tArrive)
            {
                // 消除浮點誤差：這一刻到達的人進度設為正好 1
                foreach (var e in entries)
                {
                    if (!IsRunning(e)) continue;
                    float sp = ProgressPerSecond(e.owner);
                    if (sp > 0f && (1f - e.progress) / sp <= 1e-5f) e.progress = Mathf.Max(e.progress, 1f);
                }
            }
            next = PickArrived();
        }

        if (next != null)
        {
            hasReachedEnd = true;
            StartTurn(next.owner, next.icon);
        }
    }

    /// <summary>最近一位到達終點還需要的時間（未乘倍速）。沒有人在跑則為無限大。</summary>
    float TimeToNextArrival()
    {
        float best = float.PositiveInfinity;
        foreach (var e in entries)
        {
            if (!IsRunning(e)) continue;
            float sp = ProgressPerSecond(e.owner);
            if (sp <= 0f) continue;
            best = Mathf.Min(best, Mathf.Max(0f, (1f - e.progress) / sp));
        }
        return best;
    }

    /// <summary>在已到達終點（進度 ≥ 1）的單位中，選出最先行動者；沒有則回傳 null。</summary>
    TimelineEntry PickArrived()
    {
        TimelineEntry best = null;
        foreach (var e in entries)
        {
            if (!IsRunning(e) || e.progress < 1f) continue;
            if (best == null || CompareArrival(e, best) < 0) best = e;
        }
        return best;
    }

    const float StackOverlap = 12f;   // 頭像邊緣重疊超過這麼多才錯開（稍微碰到不算）
    const float LaneStep = 64f;    // 重疊時上下錯開的距離（＝一般頭像高，剛好不疊；首領 72 只壓到 4）
    readonly List<TimelineEntry> stackOrder = new List<TimelineEntry>();
    readonly List<float> laneRight = new List<float>();   // 每條軌道目前最右邊頭像的右緣
    System.Comparison<TimelineEntry> stackCmp;

    /// <summary>
    /// icon 追上實際進度（平滑；只是演出，不影響判定）。
    /// 重疊的頭像垂直排開：由左到右，每個放進第一條「前一個頭像已經離夠遠」的軌道；
    /// 軌道 0＝時間軸上，1＝下方、2＝上方、3＝再下方…（同位置時先建立的單位留在軸上，例如玩家）。
    /// </summary>
    void UpdateIconVisuals()
    {
        float k = 1f - Mathf.Exp(-iconFollowSharpness * Time.deltaTime);
        if (stackCmp == null)
            stackCmp = (a, b) =>
            {
                int c = ProgressToX(a.progress).CompareTo(ProgressToX(b.progress));
                return c != 0 ? c : entries.IndexOf(a).CompareTo(entries.IndexOf(b));
            };
        stackOrder.Clear();
        foreach (var e in entries) if (e.icon != null) stackOrder.Add(e);
        stackOrder.Sort(stackCmp);
        laneRight.Clear();
        foreach (var e in stackOrder)
        {
            float x = ProgressToX(e.progress), half = e.icon.rect.width / 2f;
            int lane = 0;
            while (lane < laneRight.Count && x - half < laneRight[lane] - StackOverlap) lane++;
            if (lane == laneRight.Count) laneRight.Add(x + half); else laneRight[lane] = x + half;
            float y = e.baseY + LaneOffset(lane);
            var pos = e.icon.anchoredPosition;
            e.icon.anchoredPosition = new Vector2(Mathf.Lerp(pos.x, x, k), Mathf.Lerp(pos.y, y, k));
        }
    }

    static float LaneOffset(int lane) => lane == 0 ? 0f : (lane % 2 == 1 ? -1f : 1f) * ((lane + 1) / 2) * LaneStep;

    /// <summary>icon 直接跳到實際位置（回合結束回到起點、重置時用，避免倒著滑過整條跑道）。</summary>
    static void SnapIcon(TimelineEntry e, float length)
    {
        if (e.icon == null) return;
        e.icon.anchoredPosition = new Vector2(Instance != null ? Instance.ProgressToX(e.progress) : length * Mathf.Clamp01(e.progress), e.icon.anchoredPosition.y);
    }

    /// <summary>
    /// 同時到達的先後（負數＝a 先）：
    /// 1. 實際到達時間較早者（超出終點的距離 ÷ 速度 越大＝越早到）
    /// 2. 速度較快者
    /// 3. 陣營：玩家 &gt; 召喚物 &gt; 敵人
    /// 4. 仍相同則維持清單順序
    /// </summary>
    int CompareArrival(TimelineEntry a, TimelineEntry b)
    {
        const float eps = 1e-5f;
        float sa = Mathf.Max(GetOwnerSpeed(a.owner), 1e-4f);
        float sb = Mathf.Max(GetOwnerSpeed(b.owner), 1e-4f);

        float earlyA = (a.progress - 1f) / sa;
        float earlyB = (b.progress - 1f) / sb;
        if (Mathf.Abs(earlyA - earlyB) > eps) return earlyB.CompareTo(earlyA);

        if (Mathf.Abs(sa - sb) > eps) return sb.CompareTo(sa);

        return SidePriority(a.owner).CompareTo(SidePriority(b.owner));
    }

    static int SidePriority(GameObject owner)
    {
        if (owner.CompareTag("Player")) return 0;
        if (owner.CompareTag("Summon")) return 1;
        return 2;
    }

    void StartTurn(GameObject actor, RectTransform icon)
    {
        currentTurnActor = actor;
        currentTurnIcon = icon;
        isPaused = true;

        
        actor.GetComponent<ITurnHooks>()?.OnTurnStart();
        // 回合開始結算（如灼傷）可能讓行動者死亡 → 回合已被 RemoveIcon 結束，或戰鬥已結束
        if (battleOver || currentTurnActor != actor) return;

        if (actor.CompareTag("Player"))
        {
            DM?.StartTurn();
            diceManager.Roll();
            BattleRelics.Fire("turn_start");
        }
        else if (actor.CompareTag("Enemy"))
        {
            StartCoroutine(EnemyActionCoroutine());
        }
        else if (actor.CompareTag("Summon"))
        {
            var summon = actor.GetComponent<SummonData>();
            summon?.TurnStart();
            if (summon != null && summon.owner != null) summon.owner.OnSummonActed(summon);
            EndTurnOf(actor);
        }
    }

    IEnumerator EnemyActionCoroutine()
    {
        GameObject actor = currentTurnActor;
        if (actor == null) yield break;

        yield return StartCoroutine(ExecuteEnemyAction(actor));
        EndTurnOf(actor);
    }

    IEnumerator ExecuteEnemyAction(GameObject actor)
    {
        if (actor == null) yield break;
        EnemyManager em = actor.GetComponent<EnemyManager>();
        if (em != null && em.enemyAI != null)
        {
            yield return em.enemyAI.Act(this, currentTurnIcon);
        }
        else
        {
            yield return new WaitForSeconds(0.5f);
        }
    }

    /// <summary>只在 actor 仍是當前行動者時結束回合（避免延遲的 coroutine 結束掉別人的回合）。</summary>
    void EndTurnOf(GameObject actor)
    {
        if (actor != null && currentTurnActor == actor) EndTurn();
    }

    void EndTurn()
    {
        if (currentTurnActor == null) return;

        var entry = Find(currentTurnActor);
        if (entry != null)
        {
            // 跑完一圈：扣掉 1（保留超出的部分），再套用「下次行動提前/推遲」
            entry.progress -= 1f;
            entry.progress += entry.nextOffset;
            entry.progress = Mathf.Max(-delayZone, entry.progress);   // 推遲下限
            entry.nextOffset = 0f;
            SnapIcon(entry, TimeLineLength);
        }
        currentTurnActor.GetComponent<ITurnHooks>()?.OnTurnEnd();
        currentTurnActor = null;
        currentTurnIcon = null;
        isPaused = false;
        hasReachedEnd = false;
        check = false;
    }

    /// <summary>
    /// 推條/拉條（percentage：+提前、-推遲，單位 %）。
    /// isNextTurn = true：「下次行動提前/推遲」，回合結束時才生效。
    /// 立即效果不設上限（推過 100% 就在終點排隊），下限 -100%。
    /// </summary>
    public void AdvanceOwner(GameObject owner, float percentage, bool isNextTurn = false)
    {
        var e = Find(owner);
        if (e == null) return;
        if (isNextTurn)
            e.nextOffset = ShiftNextOffset(e.nextOffset, percentage / 100f, e.owner == currentTurnActor);
        else
            e.progress = ShiftProgress(e.progress, percentage / 100f, e.owner == currentTurnActor);
    }

    /// <summary>開場起點（遺物 start 指令，只在戰鬥開始用）：直接設定進度，可進推遲區（-delayZone～100%），不算「推遲」。</summary>
    public void SetStartProgress(GameObject owner, float percentage)
    {
        var e = Find(owner);
        if (e != null) e.progress = Mathf.Clamp(percentage / 100f, -delayZone, 1f);
    }

    public void AdvanceIcon(RectTransform icon, float percentage, bool isNextTurn = false)
    {
        var e = entries.Find(x => x.icon == icon);
        if (e != null) AdvanceOwner(e.owner, percentage, isNextTurn);
    }

    /// <summary>重置所有人的行動條（Storm）。offsetCurrentTurnActor：當前行動者設為 1，回合結束後從 0 起跑。</summary>
    public void ResetAllProgress(bool offsetCurrentTurnActor = false)
    {
        foreach (var e in entries)
        {
            e.progress = (offsetCurrentTurnActor && e.owner == currentTurnActor) ? 1f : 0f;
            e.nextOffset = 0f;
            SnapIcon(e, TimeLineLength);
        }
    }


    public void CreateSummonIcon(SummonData summon)
    {
        CreateIcon(summonIconPrefab, summon.gameObject);
    }

    /// <summary>戰鬥中途加入的敵人（敵人召喚）：建立時間軸頭像，從 0% 起跑。</summary>
    public void AddEnemy(GameObject enemy)
    {
        if (enemy == null || Find(enemy) != null) return;
        CreateIcon(enemyIconPrefab, enemy);
    }

    private IEnumerator PlayerActionCoroutine()
    {
        GameObject actor = currentTurnActor;
        yield return StartCoroutine(actionBarManager.ExecuteActionsSequentially());
        DM?.EndTurn();
        EndTurnOf(actor);
        playerActing = false;
    }

    // ---------- 死亡 / 勝負 ----------
    void HandleUnitDied(Unit unit)
    {
        RemoveIcon(unit.gameObject);
        if (battleOver) return;

        if (unit is PlayerData)
        {
            EndBattle(false);
            return;
        }
        if (unit is EnemyManager)
        {
            foreach (var em in FindObjectsByType<EnemyManager>(FindObjectsSortMode.None))
                if (!em.IsDead) return;
            EndBattle(true);
        }
    }

    void EndBattle(bool victory)
    {
        battleOver = true;
        // TODO: 結算畫面 / 獎勵（M3）
        Debug.Log(victory ? "Battle Victory" : "Battle Defeat");
        BattleHUD.Toast(Loc.Get(victory ? "ui.battleWon" : "ui.battleLost", victory ? "勝利！" : "敗北……"));
        if (RunManager.Active) StartCoroutine(ReturnToRun(victory));
    }

    /// <summary>冒險中：稍等讓玩家看到結果，再把 HP 回報給 RunManager（回地圖）。</summary>
    IEnumerator ReturnToRun(bool victory)
    {
        yield return new WaitForSeconds(1.5f);
        var player = FindAnyObjectByType<PlayerData>();
        int hp = player != null && player.health != null ? player.health.HP : 0;
        string note = null;
        var S = RunManager.Instance.State;
        if (victory && S != null && !string.IsNullOrEmpty(S.pendingTier))
        {
            // 戰鬥獎勵（Rewards.csv：battle_normal / battle_elite / battle_boss）
            S.hp = Mathf.Max(0, hp);
            var ctx = new CommandContext { S = S, rng = S.NextRng(), ui = RunChoiceUI.Get() };
            yield return Relics.RunTrigger("battle_end", ctx);   // 遺物：戰鬥結束（加錢、加掉落…）
            yield return RunCommands.Run(GameData.Reward("battle_" + S.pendingTier), ctx);
            hp = S.hp;
            if (ctx.notes.Count > 0) note = string.Join("、", ctx.notes);
        }
        RunManager.Instance.OnBattleEnd(victory, hp, note);
    }
}
