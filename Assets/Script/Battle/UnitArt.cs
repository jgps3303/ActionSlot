using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 角色紙卡立牌（試做）：把 Resources/Characters/&lt;name&gt;.bytes（PNG 原始檔，副檔名改 .bytes）
/// 疊在單位上，腳底對齊單位方框底邊，腳下加一塊柔和陰影。原本的 Image 只調成透明（保留點擊判定）。
/// 用 .bytes + LoadImage：保留原始尺寸與比例，不受 Unity 匯入時縮成 2 的次方影響。
/// </summary>
public static class UnitArt
{
    const string Folder = "Characters/";

    // 解碼過的立牌圖：整個遊戲只解碼一次（原本每場戰鬥都重新解碼約 70ms，而且舊的貼圖沒釋放，會一直累積記憶體）
    static readonly System.Collections.Generic.Dictionary<string, Texture2D> artCache = new System.Collections.Generic.Dictionary<string, Texture2D>();

    /// <summary>取立牌原圖（共用快取；開頭畫面的職業立牌也用這張）。</summary>
    public static Texture2D Texture(string name) => LoadArt(name);

    static Texture2D LoadArt(string name)
    {
        if (artCache.TryGetValue(name, out var cached) && cached != null) return cached;
        var bytes = Resources.Load<TextAsset>(Folder + name);
        if (bytes == null) { Debug.LogWarning($"[UnitArt] 找不到 Resources/{Folder}{name}.bytes"); return null; }
        var tex = new Texture2D(2, 2, TextureFormat.RGBA32, true) { name = name };
        if (!tex.LoadImage(bytes.bytes, true)) return null;   // 上傳 GPU 後丟掉 CPU 端的像素副本
        tex.wrapMode = TextureWrapMode.Clamp;
        Resources.UnloadAsset(bytes);
        artCache[name] = tex;
        return tex;
    }

    /// <param name="flip">左右翻轉（原圖面向跟站位相反時用；玩家在左邊要面向右）</param>
    public static void Apply(RectTransform unit, string name, float height = 430f, bool flip = false)
    {
        if (unit == null || unit.Find("PaperStandee") != null) return;
        var tex = LoadArt(name);
        if (tex == null) return;

        if (unit.TryGetComponent<Graphic>(out var g)) { var c = g.color; c.a = 0f; g.color = c; }   // 白色方塊隱形，點擊照常

        float width = height * tex.width / tex.height;
        float bottom = -unit.rect.height * unit.pivot.y;          // 單位方框底邊（相對 pivot）

        // 腳下陰影（先建，畫在立牌後面）：大片柔影＋腳底一圈深色接觸陰影，才不會看起來浮在地上
        AddShadow(unit, bottom - height * 0.005f, width * 0.95f, height * 0.13f, 0.7f);
        AddShadow(unit, bottom, width * 0.7f, height * 0.055f, 0.85f);

        var art = NewChild(unit, "PaperStandee");
        var img = art.gameObject.AddComponent<RawImage>();
        img.texture = tex;
        img.raycastTarget = false;
        if (flip) img.uvRect = new Rect(1, 0, -1, 1);   // 翻 UV，不動 RectTransform（不影響排版與陰影）
        art.pivot = new Vector2(0.5f, 0f);
        art.sizeDelta = new Vector2(width, height);
        art.anchoredPosition = new Vector2(0, bottom - height * 0.015f);   // 白邊底部稍微壓進陰影
    }

    static readonly Color ShadowColor = new Color(0.12f, 0.13f, 0.05f);

    /// <summary>在單位方框底邊下加一塊橢圓陰影（中心在 y）。沒有立牌的單位（敵人方塊）也可以用。</summary>
    public static void AddShadow(RectTransform unit, float y, float width, float height, float alpha)
    {
        var shadow = NewChild(unit, "StandeeShadow");
        shadow.SetAsFirstSibling();   // 畫在單位其他子物件後面
        var simg = shadow.gameObject.AddComponent<RawImage>();
        simg.texture = ShadowTexture();
        var c = ShadowColor; c.a = alpha;
        simg.color = c;
        simg.raycastTarget = false;
        shadow.sizeDelta = new Vector2(width, height);
        shadow.anchoredPosition = new Vector2(0, y);
    }

    /// <summary>沒有立牌的單位：只加腳下陰影（依方框大小）。</summary>
    public static void GroundShadow(RectTransform unit)
    {
        if (unit == null || unit.Find("StandeeShadow") != null) return;
        float w = unit.rect.width, bottom = -unit.rect.height * unit.pivot.y;
        AddShadow(unit, bottom, w * 1.5f, w * 0.28f, 0.5f);
        AddShadow(unit, bottom, w * 1.0f, w * 0.12f, 0.6f);
    }

    static RectTransform NewChild(RectTransform parent, string name)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.layer = parent.gameObject.layer;
        var rt = (RectTransform)go.transform;
        rt.SetParent(parent, false);
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        return rt;
    }

    static Texture2D shadowTex;
    static Texture2D ShadowTexture()
    {
        if (shadowTex != null) return shadowTex;
        const int W = 64, H = 32;
        shadowTex = new Texture2D(W, H, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        var px = new Color32[W * H];
        for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                float u = (x + 0.5f) / W * 2 - 1, v = (y + 0.5f) / H * 2 - 1;
                float a = Mathf.Clamp01(1 - Mathf.Sqrt(u * u + v * v));
                a = a * a * (3 - 2 * a);   // smoothstep：中間實、邊緣柔（原本 a² 太淡，看不出接地）
                px[y * W + x] = new Color32(255, 255, 255, (byte)(a * 255));
            }
        shadowTex.SetPixels32(px);
        shadowTex.Apply();
        return shadowTex;
    }
}
