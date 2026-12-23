using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 戰鬥背景（三層）：
///   背景層 Resources/Backgrounds/&lt;name&gt;_back（畫布最底層，不透明）
///   中層   = 場景裡的 Battlefield（玩家、敵人）
///   前景層 Resources/Backgrounds/&lt;name&gt;_front（透明 PNG，插在 Battlefield 之上、時間軸／手牌之下）
/// 特效：滑鼠視差（背景移得少、前景移得多）、背景前飄落的葉子。
/// 圖片用 RawImage + Texture2D，不用改匯入設定；一律以 16:9 輸出，裁切填滿。
/// </summary>
public class BattleBackground : MonoBehaviour
{
    const string Folder = "Backgrounds/";
    const float BackShift = 10f, MidShift = 17f, FrontShift = 26f;   // 視差最大位移（參考解析度像素）；中層＝角色/敵人
    const float Overscan = 1.04f;                    // 放大一點，位移時不露邊
    const int LeafCount = 14;
    const float FrontStrip = 0.25f;                  // 前景圖＝整張 16:9 畫面最下方這個比例的橫條

    static BattleBackground instance;
    RectTransform back, mid, front, leafRoot, root;
    readonly List<Leaf> leaves = new List<Leaf>();
    Vector2 parallax;

    class Leaf { public RectTransform rt; public float speed, swayAmp, swayFreq, spin, phase; }

    public static void Ensure(Transform anyUnderCanvas, string name = "forest")
    {
        if (instance != null || anyUnderCanvas == null) return;
        var canvas = anyUnderCanvas.GetComponentInParent<Canvas>();
        if (canvas == null) return;
        // 冒險中：依棋盤位置換「小路方向」不同的背景（以棋盤中心面向畫面上方：右上邊＝往右前方、右下邊＝往右側…）
        Texture2D backTex = null;
        string dir = RunDirection();
        if (dir != null) backTex = Resources.Load<Texture2D>(Folder + name + "_back_" + dir);
        if (backTex == null) backTex = Resources.Load<Texture2D>(Folder + name + "_back");
        if (backTex == null) { Debug.LogWarning($"[BattleBackground] 找不到 Resources/{Folder}{name}_back"); return; }
        var frontTex = Resources.Load<Texture2D>(Folder + name + "_front");

        var rootRt = (RectTransform)canvas.rootCanvas.transform;
        var go = new GameObject("BattleBackground", typeof(RectTransform));
        go.layer = rootRt.gameObject.layer;
        instance = go.AddComponent<BattleBackground>();
        instance.Build(rootRt, backTex, frontTex);
    }

    /// <summary>目前棋盤格所在的邊 → 背景後綴（sl 左側、fl 左前、fr 右前、sr 右側）；不在冒險中回傳 null。</summary>
    static string RunDirection()
    {
        if (!RunManager.Active) return null;
        var S = RunManager.Instance.State;
        if (S == null || S.board == null || S.board.Count == 0) return null;
        return MapBoardView.EdgeOf(Mathf.Clamp(S.boardPos, 0, S.board.Count - 1), S.board.Count) switch
        {
            0 => "sl", 1 => "fl", 2 => "fr", _ => "sr",
        };
    }

    void Build(RectTransform rootRt, Texture2D backTex, Texture2D frontTex)
    {
        root = rootRt;
        var self = (RectTransform)transform;
        self.SetParent(rootRt, false);
        self.SetAsFirstSibling();
        Stretch(self);
        gameObject.AddComponent<Canvas>();             // 獨立子畫布：視差與葉子每幀移動只重建這一層，不拖累手牌/HUD

        back = Layer("Back", self, backTex);
        leafRoot = new GameObject("Leaves", typeof(RectTransform)).GetComponent<RectTransform>();
        leafRoot.gameObject.layer = gameObject.layer;
        leafRoot.SetParent(self, false);
        Stretch(leafRoot);
        BuildLeaves();

        // 中層：場景裡的 Battlefield（玩家、敵人、召喚物都在底下）跟著視差移動，移動量介於背景與前景之間
        mid = rootRt.Find("Battlefield") as RectTransform;
        if (mid != null && mid.GetComponent<Canvas>() == null)
        {
            mid.gameObject.AddComponent<Canvas>();          // 獨立子畫布：移動時不重建整個主畫布
            mid.gameObject.AddComponent<GraphicRaycaster>(); // 子畫布要自己的 raycaster，點敵人選目標才點得到
        }

        if (frontTex != null)
        {
            // 前景層要蓋在角色上面：放在 Battlefield 的下一個兄弟位置（找不到就放在背景上面）
            var frontHolder = new GameObject("BattleForeground", typeof(RectTransform)).GetComponent<RectTransform>();
            frontHolder.gameObject.layer = gameObject.layer;
            frontHolder.SetParent(rootRt, false);
            Stretch(frontHolder);
            frontHolder.gameObject.AddComponent<Canvas>();   // 同上：獨立子畫布
            var field = rootRt.Find("Battlefield");
            frontHolder.SetSiblingIndex(field != null ? field.GetSiblingIndex() + 1 : self.GetSiblingIndex() + 1);
            // 前景圖只有畫面下方 1/4 那一條（省透明像素的填充）：外框照 16:9 滿版，圖片貼在外框底部
            front = Layer("Front", frontHolder, null);
            var strip = new GameObject("Strip", typeof(RectTransform)).GetComponent<RectTransform>();
            strip.gameObject.layer = gameObject.layer;
            strip.SetParent(front, false);
            strip.anchorMin = Vector2.zero; strip.anchorMax = new Vector2(1f, FrontStrip);
            strip.offsetMin = strip.offsetMax = Vector2.zero;
            var img = strip.gameObject.AddComponent<RawImage>();
            img.texture = frontTex;
            img.raycastTarget = false;
        }
    }

    RectTransform Layer(string name, RectTransform parent, Texture2D tex)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.layer = gameObject.layer;
        var rt = (RectTransform)go.transform;
        rt.SetParent(parent, false);
        if (tex != null)
        {
            var img = go.AddComponent<RawImage>();
            img.texture = tex;
            img.raycastTarget = false;                 // 不擋點擊
        }
        var fit = go.AddComponent<AspectRatioFitter>();
        fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
        fit.aspectRatio = 16f / 9f;                    // 匯入時可能被縮成 2 的次方，不能用 tex.width/height
        rt.localScale = Vector3.one * Overscan;
        return rt;
    }

    void BuildLeaves()
    {
        var tex = LeafTexture();
        var colors = new[] { new Color(0.31f, 0.56f, 0.24f), new Color(0.42f, 0.64f, 0.24f), new Color(0.66f, 0.80f, 0.38f), new Color(0.52f, 0.72f, 0.31f) };
        for (int i = 0; i < LeafCount; i++)
        {
            var go = new GameObject("Leaf", typeof(RectTransform));
            go.layer = gameObject.layer;
            var rt = (RectTransform)go.transform;
            rt.SetParent(leafRoot, false);
            var img = go.AddComponent<RawImage>();
            img.texture = tex;
            img.color = colors[i % colors.Length];
            img.raycastTarget = false;
            float s = Random.Range(14f, 24f);
            rt.sizeDelta = new Vector2(s * 1.8f, s);
            var leaf = new Leaf { rt = rt, speed = Random.Range(28f, 55f), swayAmp = Random.Range(20f, 60f), swayFreq = Random.Range(0.4f, 0.9f), spin = Random.Range(-90f, 90f), phase = Random.value * 10f };
            leaves.Add(leaf);
            Respawn(leaf, true);
        }
    }

    void Respawn(Leaf l, bool anywhere)
    {
        var size = leafRoot.rect.size;
        float x = Random.Range(-size.x / 2, size.x / 2);
        float y = anywhere ? Random.Range(-size.y / 2, size.y / 2) : size.y / 2 + 40f;
        l.rt.anchoredPosition = new Vector2(x, y);
        l.phase = Random.value * 10f;
    }

    void Update()
    {
        // 視差：滑鼠在螢幕上的位置 -1..1，平滑追隨
        var m = Input.mousePosition;
        var target = new Vector2(Mathf.Clamp(m.x / Mathf.Max(1, Screen.width) * 2 - 1, -1, 1), Mathf.Clamp(m.y / Mathf.Max(1, Screen.height) * 2 - 1, -1, 1));
        var prev = parallax;
        parallax = Vector2.Lerp(parallax, target, 1 - Mathf.Exp(-3f * Time.unscaledDeltaTime));
        if ((parallax - target).sqrMagnitude < 1e-6f) parallax = target;   // 停下來就真的停（不然每幀都有極小位移，UI 一直重建）
        if (parallax != prev || Time.frameCount <= 2)
        {
            if (back != null) back.anchoredPosition = -parallax * BackShift;
            if (mid != null) mid.anchoredPosition = -parallax * MidShift;
            if (front != null) front.anchoredPosition = -parallax * FrontShift;
        }

        // 葉子：往下飄、左右擺、旋轉，落到底就回到頂端
        float dt = Time.deltaTime, bottom = -leafRoot.rect.height / 2 - 40f;
        foreach (var l in leaves)
        {
            l.phase += dt;
            var p = l.rt.anchoredPosition;
            p.y -= l.speed * dt;
            p.x += Mathf.Sin(l.phase * l.swayFreq * Mathf.PI * 2) * l.swayAmp * dt + 12f * dt;   // 一點點風往右
            l.rt.anchoredPosition = p;
            l.rt.localRotation = Quaternion.Euler(0, Mathf.Sin(l.phase * 1.3f) * 60f, l.phase * l.spin);
            if (p.y < bottom) Respawn(l, false);
        }
    }

    // 執行時畫一片葉子（橢圓尖頭＋葉脈），白色，由 RawImage.color 上色
    static Texture2D LeafTexture()
    {
        const int W = 64, H = 32;
        var tex = new Texture2D(W, H, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        var px = new Color32[W * H];
        for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                float u = (x + 0.5f) / W * 2 - 1, v = (y + 0.5f) / H * 2 - 1;
                float half = Mathf.Pow(Mathf.Max(0, 1 - u * u), 0.8f);   // 兩頭尖
                float d = Mathf.Abs(v) - half;
                float a = Mathf.Clamp01(-d * H * 0.5f);
                byte shade = (byte)(Mathf.Abs(v) < 0.08f && Mathf.Abs(u) < 0.85f ? 200 : 255);   // 葉脈
                px[y * W + x] = new Color32(shade, shade, shade, (byte)(a * 255));
            }
        tex.SetPixels32(px);
        tex.Apply();
        return tex;
    }

    static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
    }

    void OnDestroy() { if (instance == this) instance = null; }
}
