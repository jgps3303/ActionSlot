using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;

/// <summary>
/// 2.5D 斜視角棋盤（世界座標）：格子沿正方形繞一圈、等角投影排列，起點在最前方的角。
/// 暫代美術：程式產生的「有厚度的菱形磚」（頂面＝格子種類顏色）、圓形棋子、閃爍外框。
/// 有美術時只要換 TileSprite / TokenSprite 的來源。
/// </summary>
public class MapBoardView : MonoBehaviour
{
    public const float PixelsPerUnit = 100f;
    const int TileW = 128, TileH = 64, TileDepth = 7;    // 菱形頂面寬高（px）與側面厚度（薄一點，像鋪在草地上的石板）
    static float HalfW => TileW / 2f / PixelsPerUnit;
    static float HalfH => TileH / 2f / PixelsPerUnit;

    readonly List<GameObject> tiles = new List<GameObject>();
    readonly List<Vector3> tilePos = new List<Vector3>();
    readonly List<int> tileOrder = new List<int>();
    Transform token;
    SpriteRenderer highlight;
    int size;
    /// <summary>白模：所有格子同一個淺灰色，只靠文字區分種類（編輯預覽用）。</summary>
    public bool greybox;

    public int Size => size;
    public Vector3 TilePosition(int i) => tilePos[i];

    // ---------- 建立 ----------
    public void Build(List<TileState> board)
    {
        size = board.Count;
        int side = Mathf.Max(2, size / 4 + 1);   // 正方形每邊格數（含角）
        for (int i = 0; i < size; i++)
        {
            Vector2Int g = RingCell(i, side);
            // 等角投影：格子越「後面」(gx+gy 越大) 畫面越上方
            // 起點在最前方的角，往左上走（逆時針，同一般大富翁）
            var pos = new Vector3((g.y - g.x) * HalfW, (g.x + g.y) * HalfH, 0f);
            int order = -(g.x + g.y) * 10;
            tilePos.Add(pos); tileOrder.Add(order);

            var go = new GameObject($"Tile_{i}");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = pos;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sortingOrder = order;
            // 落在草地上的柔和陰影（所有格子後面）
            var sh = new GameObject("Shadow").AddComponent<SpriteRenderer>();
            sh.transform.SetParent(go.transform, false);
            sh.transform.localPosition = new Vector3(0.05f, -0.07f, 0);
            sh.sprite = ShadowSprite();
            sh.sortingOrder = short.MinValue + 10;
            var col = go.AddComponent<PolygonCollider2D>();
            col.points = new[] { new Vector2(-HalfW, 0), new Vector2(0, HalfH), new Vector2(HalfW, 0), new Vector2(0, -HalfH) };
            go.AddComponent<TileIndex>().index = i;

            var label = new GameObject("Label");
            label.transform.SetParent(go.transform, false);
            label.transform.localPosition = new Vector3(0, 0.02f, 0);
            var tm = label.AddComponent<TextMesh>();
            tm.font = CardView.UIFont;
            tm.fontSize = 64; tm.characterSize = 0.03f;
            tm.anchor = TextAnchor.MiddleCenter; tm.alignment = TextAlignment.Center;
            tm.color = Color.white;
            var mr = label.GetComponent<MeshRenderer>();
            mr.material = CardView.UIFont.material;
            mr.sortingOrder = order + 1;
            tiles.Add(go);
        }
        Refresh(board);

        // 棋子
        var tk = new GameObject("Token");
        tk.transform.SetParent(transform, false);
        var tsr = tk.AddComponent<SpriteRenderer>();
        tsr.sprite = TokenSprite();
        token = tk.transform;

        // 落點預覽外框
        var hl = new GameObject("Highlight");
        hl.transform.SetParent(transform, false);
        highlight = hl.AddComponent<SpriteRenderer>();
        highlight.sprite = OutlineSprite();
        highlight.gameObject.SetActive(false);
    }

    /// <summary>依棋盤資料更新每格外觀（重排後呼叫）。</summary>
    public void Refresh(List<TileState> board, bool pulse = false)
    {
        for (int i = 0; i < tiles.Count && i < board.Count; i++)
        {
            var t = board[i];
            var row = GameData.TileType(t.type);
            Color c = greybox ? new Color32(236, 228, 204, 255)   // 白模：紙色
                    : row != null && ColorUtility.TryParseHtmlString(row.color, out var cc) ? cc : Color.gray;
            tiles[i].GetComponent<SpriteRenderer>().sprite = TileSprite(c);
            var tm = tiles[i].GetComponentInChildren<TextMesh>();
            tm.text = Loc.Get($"tile.{t.type}.name", t.type) + (t.anchored ? "\n" + Loc.Get("map.anchored", "錨定") : "");
            tm.color = greybox || t.type == BoardGenerator.Start ? new Color(0.15f, 0.15f, 0.15f) : Color.white;
            if (pulse && t.type != BoardGenerator.Start && !t.anchored)
            {
                tiles[i].transform.DOKill();
                tiles[i].transform.localScale = Vector3.one;
                tiles[i].transform.DOPunchScale(Vector3.one * 0.15f, 0.35f, 6, 0.5f);
            }
        }
    }

    // ---------- 棋子 ----------
    public void PlaceToken(int index)
    {
        token.localPosition = TokenPos(index);
        token.GetComponent<SpriteRenderer>().sortingOrder = tileOrder[index] + 5;
    }

    /// <summary>跳一格（回傳動畫時間）。</summary>
    public float HopTo(int index)
    {
        const float dur = 0.22f;
        token.DOKill();
        token.DOLocalJump(TokenPos(index), 0.35f, 1, dur);
        // 往前（畫面上方）跳時，先維持較高的排序，避免被經過的格子蓋住
        token.GetComponent<SpriteRenderer>().sortingOrder = Mathf.Max(tileOrder[index], token.GetComponent<SpriteRenderer>().sortingOrder - 10) + 5;
        DOVirtual.DelayedCall(dur, () => { if (token != null) token.GetComponent<SpriteRenderer>().sortingOrder = tileOrder[index] + 5; });
        return dur;
    }

    Vector3 TokenPos(int index) => tilePos[index] + new Vector3(0, HalfH * 0.15f, 0);

    // ---------- 落點預覽 ----------
    public void ShowHighlight(int index)
    {
        if (index < 0) { highlight.DOKill(); highlight.gameObject.SetActive(false); return; }
        highlight.gameObject.SetActive(true);
        highlight.transform.localPosition = tilePos[index];
        highlight.sortingOrder = tileOrder[index] + 3;
        highlight.DOKill();
        highlight.color = new Color(1f, 0.9f, 0.3f, 1f);
        highlight.DOFade(0.2f, 0.4f).SetLoops(-1, LoopType.Yoyo);
    }

    /// <summary>整個棋盤的範圍（調整攝影機用）。</summary>
    public Bounds WorldBounds()
    {
        var b = new Bounds(transform.position, Vector3.zero);
        foreach (var p in tilePos) b.Encapsulate(transform.TransformPoint(p) + new Vector3(HalfW, HalfH, 0));
        foreach (var p in tilePos) b.Encapsulate(transform.TransformPoint(p) - new Vector3(HalfW, HalfH + TileDepth / PixelsPerUnit, 0));
        return b;
    }

    /// <summary>
    /// 第 i 格在棋盤的哪一條邊（畫面上的方位）：0＝左下、1＝左上、2＝右上、3＝右下。
    /// 角落算進下一條邊的開頭（左角→左上、上角→右上、右角→右下、起點→左下）。
    /// </summary>
    public static int EdgeOf(int index, int size)
    {
        int e = Mathf.Max(2, size / 4 + 1) - 1;
        return Mathf.Clamp(index / e, 0, 3);
    }

    /// <summary>環狀第 i 格 → 正方形外圈的格座標（從 (0,0) 沿 +x、+y、-x、-y 繞一圈）。</summary>
    static Vector2Int RingCell(int i, int side)
    {
        int e = side - 1;
        if (i < e) return new Vector2Int(i, 0);
        i -= e; if (i < e) return new Vector2Int(e, i);
        i -= e; if (i < e) return new Vector2Int(e - i, e);
        i -= e; return new Vector2Int(0, e - i);
    }

    // ---------- 暫代美術（程式產生）----------
    static readonly Dictionary<Color, Sprite> tileCache = new Dictionary<Color, Sprite>();
    static Sprite token_, outline_, shadow_;

    /// <summary>比格子大一圈的菱形，邊緣柔和淡出（棋盤落地的陰影）。</summary>
    static Sprite ShadowSprite()
    {
        if (shadow_ != null) return shadow_;
        int w = TileW + 24, h = TileH + 12;
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
        var px = new Color[w * h]; float cx = w / 2f - 0.5f, cy = h / 2f - 0.5f;
        for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
        {
            float d = Mathf.Abs(x - cx) / (w / 2f) + Mathf.Abs(y - cy) / (h / 2f);
            float a = 1f - Mathf.SmoothStep(0.7f, 1f, d);
            px[y * w + x] = new Color(0.12f, 0.16f, 0.06f, a * 0.35f);
        }
        tex.SetPixels(px); tex.Apply();
        return shadow_ = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), PixelsPerUnit);
    }

    static bool InDiamond(float x, float y, float cx, float cy) =>
        Mathf.Abs(x - cx) / (TileW / 2f) + Mathf.Abs(y - cy) / (TileH / 2f) <= 1f;

    /// <summary>有厚度的菱形磚：頂面＝顏色，左右側面較暗，頂面描邊。</summary>
    static Sprite TileSprite(Color top)
    {
        if (tileCache.TryGetValue(top, out var s)) return s;
        int w = TileW, h = TileH + TileDepth;
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
        float cx = w / 2f - 0.5f, cy = TileDepth + TileH / 2f - 0.5f;
        var px = new Color[w * h];
        Color edge = Color.Lerp(top, Color.black, 0.35f), left = Color.Lerp(top, Color.black, 0.3f), right = Color.Lerp(top, Color.black, 0.45f);
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                Color c = new Color(0, 0, 0, 0);
                float d = Mathf.Abs(x - cx) / (w / 2f) + Mathf.Abs(y - cy) / (TileH / 2f);
                if (d <= 1f) c = d > 0.93f ? edge : top;
                else if (y < cy && InDiamond(x, Mathf.Min(cy, y + TileDepth), cx, cy)) c = x < cx ? left : right;
                px[y * w + x] = c;
            }
        tex.SetPixels(px); tex.Apply();
        s = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, (TileDepth + TileH / 2f) / h), PixelsPerUnit);
        tileCache[top] = s;
        return s;
    }

    static Sprite TokenSprite()
    {
        if (token_ != null) return token_;
        int n = 56; var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
        var px = new Color[n * n]; float r = n / 2f - 1;
        for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
        {
            float d = Vector2.Distance(new Vector2(x, y), new Vector2(n / 2f - 0.5f, n / 2f - 0.5f));
            px[y * n + x] = d <= r - 4 ? new Color32(255, 213, 79, 255) : d <= r ? new Color32(90, 60, 10, 255) : new Color(0, 0, 0, 0);
        }
        tex.SetPixels(px); tex.Apply();
        return token_ = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.15f), PixelsPerUnit);
    }

    static Sprite OutlineSprite()
    {
        if (outline_ != null) return outline_;
        int w = TileW, h = TileH; var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
        var px = new Color[w * h]; float cx = w / 2f - 0.5f, cy = h / 2f - 0.5f;
        for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
        {
            float d = Mathf.Abs(x - cx) / (w / 2f) + Mathf.Abs(y - cy) / (h / 2f);
            px[y * w + x] = d <= 1f && d > 0.8f ? Color.white : new Color(0, 0, 0, 0);
        }
        tex.SetPixels(px); tex.Apply();
        return outline_ = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), PixelsPerUnit);
    }
}

/// <summary>格子編號（滑鼠偵測用）。</summary>
public class TileIndex : MonoBehaviour { public int index; }
