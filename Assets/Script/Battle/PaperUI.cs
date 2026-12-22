using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 戰鬥 HUD 的統一「紙片」風格：色票 + 執行時生成的 9-slice 紙片圖 / 圓形紙片圖。
/// 新加的 HUD 元件請用這裡的函式套樣式，不要各自寫顏色。
/// </summary>
public static class PaperUI
{
    // ---- 色票 ----
    public static readonly Color32 Paper = new Color32(246, 238, 216, 255);     // 一般紙
    public static readonly Color32 PaperDim = new Color32(228, 214, 182, 255);  // 舊紙/次要底
    public static readonly Color32 Kraft = new Color32(178, 150, 108, 255);     // 牛皮紙（推遲區、空槽）
    public static readonly Color32 Ink = new Color32(46, 36, 22, 255);          // 墨色文字/框
    public static readonly Color32 InkSoft = new Color32(46, 36, 22, 140);
    public static readonly Color32 Red = new Color32(184, 64, 52, 255);
    public static readonly Color32 Green = new Color32(84, 132, 78, 255);
    public static readonly Color32 Blue = new Color32(70, 116, 168, 255);
    public static readonly Color32 Gold = new Color32(222, 172, 64, 255);

    const int Tex = 64, Slice = 20;
    static Sprite panel, plain, disc;

    /// <summary>圓角紙片（含墨框、邊緣微暗、纖維雜訊），9-slice。</summary>
    public static Sprite PanelSprite => panel != null ? panel : panel = MakeRounded(true);
    /// <summary>圓角紙片（無框），用在填充條、空格。</summary>
    public static Sprite PlainSprite => plain != null ? plain : plain = MakeRounded(false);
    /// <summary>圓形紙片（含墨框），用在時間軸頭像、遺物、元素。</summary>
    public static Sprite DiscSprite => disc != null ? disc : disc = MakeDisc();

    /// <summary>套用紙片底：sprite + 顏色 + 投影。</summary>
    public static Image Panel(Image img, Color tint, bool shadow = true, bool border = true)
    {
        img.sprite = border ? PanelSprite : PlainSprite;
        img.type = Image.Type.Sliced;
        img.color = tint;
        RemoveEffects(img.gameObject);
        if (shadow) AddShadow(img.gameObject);
        return img;
    }

    public static Image Disc(Image img, Color tint, bool shadow = true)
    {
        img.sprite = DiscSprite;
        img.type = Image.Type.Simple;
        img.preserveAspect = true;
        img.color = tint;
        RemoveEffects(img.gameObject);
        if (shadow) AddShadow(img.gameObject);
        return img;
    }

    /// <summary>按鈕：紙片底 + 滑過變亮、按下變暗、不可按時淡出。</summary>
    public static void Button(Button b, Color tint)
    {
        if (b.targetGraphic is Image img) Panel(img, tint);
        var cb = b.colors;
        cb.normalColor = new Color(0.94f, 0.94f, 0.94f, 1f);
        cb.highlightedColor = Color.white;
        cb.selectedColor = new Color(0.94f, 0.94f, 0.94f, 1f);
        cb.pressedColor = new Color(0.78f, 0.78f, 0.78f, 1f);
        cb.disabledColor = new Color(0.72f, 0.72f, 0.72f, 0.55f);
        cb.colorMultiplier = 1f;
        cb.fadeDuration = 0.08f;
        b.colors = cb;
        b.transition = Selectable.Transition.ColorTint;
    }

    /// <summary>墨色文字（移除舊的黑色描邊）。</summary>
    public static Text InkText(Text t, Color? color = null)
    {
        RemoveEffects(t.gameObject);
        t.color = color ?? (Color)Ink;
        return t;
    }

    /// <summary>深色底上的白字：墨色描邊（比純黑柔和）。</summary>
    public static Text LightText(Text t)
    {
        RemoveEffects(t.gameObject);
        t.color = new Color32(255, 250, 238, 255);
        var o = t.gameObject.AddComponent<Outline>();
        o.effectColor = new Color(Ink.r / 255f, Ink.g / 255f, Ink.b / 255f, 0.9f);
        o.effectDistance = new Vector2(1.5f, -1.5f);
        return t;
    }

    public static void AddShadow(GameObject go)
    {
        var s = go.AddComponent<Shadow>();
        s.effectColor = new Color(0.1f, 0.07f, 0.03f, 0.35f);
        s.effectDistance = new Vector2(3f, -4f);
    }

    static void RemoveEffects(GameObject go)
    {
        foreach (var e in go.GetComponents<Shadow>()) Object.Destroy(e);   // Outline 也是 Shadow 的子類別
    }

    // ---- 程式生成貼圖 ----
    static float Hash(int x, int y)
    {
        uint h = (uint)(x * 374761393 + y * 668265263);
        h = (h ^ (h >> 13)) * 1274126177u;
        return ((h ^ (h >> 16)) & 0xFFFF) / 65535f;
    }

    static Sprite MakeRounded(bool border)
    {
        const float r = 10f, bw = 2.5f;
        var tex = new Texture2D(Tex, Tex, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
        var px = new Color32[Tex * Tex];
        for (int y = 0; y < Tex; y++)
            for (int x = 0; x < Tex; x++)
            {
                // 到圓角矩形邊緣的距離（內部為負）
                float cx = Mathf.Clamp(x + 0.5f, r, Tex - r), cy = Mathf.Clamp(y + 0.5f, r, Tex - r);
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(cx, cy)) - r;
                float alpha = Mathf.Clamp01(0.5f - d);
                float inside = -d;                                   // 離邊緣多遠
                float shade = Mathf.Lerp(0.88f, 1f, Mathf.SmoothStep(0f, 1f, inside / 7f));   // 邊緣微暗
                float n = 0.965f + Hash(x, y) * 0.035f;              // 紙纖維
                float v = shade * n;
                Color c = new Color(v, v, v, alpha);
                if (border)
                {
                    float b = Mathf.Clamp01(bw + 0.5f - inside);     // 墨框
                    c = Color.Lerp(c, new Color(0.22f, 0.17f, 0.1f, alpha), b * 0.85f);
                }
                px[y * Tex + x] = c;
            }
        tex.SetPixels32(px); tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, Tex, Tex), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect,
                             new Vector4(Slice, Slice, Slice, Slice));
    }

    static Sprite MakeDisc()
    {
        const int S = 128; const float bw = 5f;
        var tex = new Texture2D(S, S, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
        var px = new Color32[S * S];
        float rad = S / 2f - 1f;
        for (int y = 0; y < S; y++)
            for (int x = 0; x < S; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(S / 2f, S / 2f)) - rad;
                float alpha = Mathf.Clamp01(0.5f - d);
                float inside = -d;
                float shade = Mathf.Lerp(0.85f, 1f, Mathf.SmoothStep(0f, 1f, inside / 14f));
                // 上亮下暗一點點，像紙片微彎
                shade *= Mathf.Lerp(0.94f, 1.02f, y / (float)S);
                float v = Mathf.Min(1f, shade * (0.965f + Hash(x, y) * 0.035f));
                Color c = new Color(v, v, v, alpha);
                float b = Mathf.Clamp01(bw + 0.5f - inside);
                c = Color.Lerp(c, new Color(0.22f, 0.17f, 0.1f, alpha), b * 0.9f);
                px[y * S + x] = c;
            }
        tex.SetPixels32(px); tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, S, S), new Vector2(0.5f, 0.5f), 100f);
    }
}
