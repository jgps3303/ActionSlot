using UnityEngine;

/// <summary>
/// 戰鬥畫面自適應：場景裡的 UI 原本都錨在畫布中心，只有 1920×1080 時位置剛好。
/// 開場把它們改錨到最近的畫面邊緣，並換算座標讓 1920×1080 下的位置不變；
/// 換成其他比例時就會貼著邊走，不會跑出畫面或壓到手牌。
/// </summary>
public static class BattleLayout
{
    static readonly Vector2 Reference = new Vector2(1920, 1080);   // 場景擺位時的參考解析度（CanvasScaler 也是這個）

    public static void Apply(Transform anyUnderCanvas)
    {
        var canvas = anyUnderCanvas.GetComponentInParent<Canvas>();
        if (canvas == null) return;
        var root = canvas.rootCanvas.transform;

        // Expand：畫布在兩個方向都不小於 1920×1080 → 原本的擺位永遠放得下，多出來的空間留在兩側或上下
        // （原本 MatchWidthOrHeight 0.5 在 21:9 會把高度壓到 935，角色血條撞進手牌）
        if (root.TryGetComponent<UnityEngine.UI.CanvasScaler>(out var scaler))
            scaler.screenMatchMode = UnityEngine.UI.CanvasScaler.ScreenMatchMode.Expand;

        Pin(root, "Buttons/Reset", new Vector2(1, 0));    // 清空/確認：右下
        Pin(root, "Buttons/Accept", new Vector2(1, 0));
        Pin(root, "TimeLine", new Vector2(0.5f, 1));      // 時間軸：上方置中
        Pin(root, "confirmButton", new Vector2(0.5f, 0)); // 指定目標的確認鈕：下方置中
    }

    /// <summary>把錨在中心的物件改錨到 anchor，1920×1080 下畫面位置不變。</summary>
    static void Pin(Transform root, string path, Vector2 anchor)
    {
        var t = root.Find(path) as RectTransform;
        if (t == null) return;
        if (t.anchorMin != new Vector2(0.5f, 0.5f) || t.anchorMax != new Vector2(0.5f, 0.5f)) return;   // 已經不是中心錨點：別重複換算
        // 父物件須是全畫面容器（Buttons 等都是 stretch 滿畫布），換算才成立
        t.anchorMin = t.anchorMax = anchor;
        t.anchoredPosition -= Vector2.Scale(anchor - new Vector2(0.5f, 0.5f), Reference);
    }
}
