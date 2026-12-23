using UnityEngine;

/// <summary>
/// 地圖場景背景：紙雕草原圖（Resources/Backgrounds/map_*.png）鋪滿攝影機畫面（等比放大、裁切填滿），畫在棋盤後面。
/// 圖是用 tools/papercraft/meadow_scene.js 渲染的；棋盤外圈那一圈特意留空，樹只長在四角與棋盤中間。
/// </summary>
public class MapBackground : MonoBehaviour
{
    Camera cam;
    SpriteRenderer sr;
    Vector2 baseScale;

    public static void Ensure(Camera cam, string name = "map_meadow")
    {
        if (cam == null || FindAnyObjectByType<MapBackground>() != null) return;
        var tex = Resources.Load<Texture2D>("Backgrounds/" + name);
        if (tex == null) { Debug.LogWarning($"[MapBackground] 找不到 Backgrounds/{name}"); return; }
        var go = new GameObject("MapBackground");
        var bg = go.AddComponent<MapBackground>();
        bg.cam = cam;
        bg.sr = go.AddComponent<SpriteRenderer>();
        bg.sr.sprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
        bg.sr.sortingOrder = short.MinValue;   // 一切的後面（格子的排序是負數）
        bg.Fit();
    }

    void LateUpdate() => Fit();   // 視窗大小改變時跟著重新鋪滿

    void Fit()
    {
        if (cam == null || sr == null || sr.sprite == null) return;
        float h = cam.orthographicSize * 2f, w = h * cam.aspect;
        Vector2 size = sr.sprite.bounds.size;
        float k = Mathf.Max(w / size.x, h / size.y);
        transform.localScale = new Vector3(k, k, 1f);
        var p = cam.transform.position;
        transform.position = new Vector3(p.x, p.y, 5f);
    }
}
