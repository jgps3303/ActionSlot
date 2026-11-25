using System;
using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;

/// <summary>
/// 地圖用的 3D 骰子（程式產生的立方體）：六個面畫出骰子實際點數（點陣 1～9），
/// 角落標記附魔（金＝地圖附魔、紅＝戰鬥附魔）。擲出時拋起翻滾，落定時擲到的面朝向鏡頭並微傾露出側面。
/// 明暗依面的朝向即時計算（Sprites/Default 材質的頂點色），選取狀態用顏色區分。
/// </summary>
public class MapDice3D : MonoBehaviour
{
    const int Cell = 128;                                     // 每面貼圖大小（atlas 3×2）
    static readonly Vector3[] Normals = { Vector3.back, Vector3.forward, Vector3.left, Vector3.right, Vector3.up, Vector3.down };
    static readonly Vector3 LightDir = new Vector3(-0.4f, 0.6f, -0.7f).normalized;

    MeshFilter mf;
    Mesh mesh;
    Color tint = Color.white;
    Vector3[] localNormals;
    public int Index { get; private set; }

    /// <summary>建立一顆骰子。faces＝骰子 6 面（點數與附魔）。</summary>
    public static MapDice3D Create(Transform parent, int index, List<DiceManager.DiceFace> faces, float size)
    {
        var go = new GameObject("Die" + index);
        go.transform.SetParent(parent, false);
        go.transform.localScale = Vector3.one * size;
        var d = go.AddComponent<MapDice3D>();
        d.Index = index;
        d.mf = go.AddComponent<MeshFilter>();
        var mr = go.AddComponent<MeshRenderer>();
        mr.sortingOrder = 2000;                                // 在棋盤（Sprite）之上
        var mat = new Material(Shader.Find("Sprites/Default")) { mainTexture = Atlas(faces) };
        mr.material = mat;
        d.mesh = BuildCube();
        d.mf.mesh = d.mesh;
        d.localNormals = d.mesh.normals;
        go.AddComponent<BoxCollider>();                        // 點擊偵測
        return d;
    }

    public void SetTint(Color c) { tint = c; }

    /// <summary>朝向：讓第 face 面朝鏡頭，再微傾露出頂面與側面。</summary>
    /// <summary>
    /// 讓第 face 面「擺正」朝向鏡頭：面的法線 → -Z（朝鏡頭），面的上方 → 畫面上方（點陣不會歪）。
    /// </summary>
    public static Quaternion FaceRotation(int face)
    {
        Vector3 n = Normals[face];
        Vector3 up = FaceUp(n);
        // 世界朝向（前＝-Z 指向鏡頭、上＝+Y） × 面的本地朝向的反轉
        return Quaternion.LookRotation(Vector3.back, Vector3.up) * Quaternion.Inverse(Quaternion.LookRotation(n, up));
    }

    /// <summary>每個面在貼圖上的「上方」（與 BuildCube 的 UV 方向一致）。</summary>
    static Vector3 FaceUp(Vector3 n) => Mathf.Abs(n.y) > 0.5f ? Vector3.forward : Vector3.up;

    /// <summary>
    /// 拋擲：從畫面外進場，在整張棋盤上彈跳翻滾（經過 bounces 個隨機落點），最後停在目前位置，
    /// 擲到的面擺正朝向鏡頭。area＝可亂滾的範圍（相對骰子父物件的半寬/半高）。
    /// </summary>
    public void Throw(Vector2 area, int face, float duration, Action done)
    {
        var target = transform.localPosition;
        var rnd = new System.Random(Index * 97 + Time.frameCount);
        float R(float a) => (float)(rnd.NextDouble() * 2 - 1) * a;
        // 進場點：畫面下緣外隨機一側；中途 3 個落點散在整張棋盤
        var pts = new List<Vector3>
        {
            new Vector3(R(area.x), -area.y * 1.4f, 0),
            new Vector3(R(area.x * 0.9f), R(area.y * 0.8f), 0),
            new Vector3(R(area.x * 0.9f), R(area.y * 0.8f), 0),
            new Vector3(R(area.x * 0.6f), R(area.y * 0.5f), 0),
            target,
        };
        transform.localPosition = pts[0];
        transform.DOKill();
        transform.DOLocalPath(pts.GetRange(1, pts.Count - 1).ToArray(), duration, PathType.CatmullRom).SetEase(Ease.OutCubic);
        // 彈跳感：沿路忽大忽小（像離鏡頭近遠）
        float baseScale = transform.localScale.x;
        transform.DOScale(baseScale * 1.25f, duration / 6f).SetLoops(6, LoopType.Yoyo).SetEase(Ease.OutQuad)
                 .OnComplete(() => transform.localScale = Vector3.one * baseScale);
        // 翻滾：越來越慢，最後 0.3 秒轉正到結果
        var axis = new Vector3(R(1) + 0.4f, R(1) + 0.4f, R(1)).normalized;
        float speed = 1100f + (float)rnd.NextDouble() * 500f;
        DOVirtual.Float(1f, 0.15f, duration - 0.3f, k => transform.Rotate(axis, speed * k * Time.deltaTime, Space.World))
                 .OnComplete(() => transform.DOLocalRotateQuaternion(FaceRotation(face), 0.3f).SetEase(Ease.OutBack)
                                            .OnComplete(() => done?.Invoke()));
    }

    public void Settle(int face) { transform.localRotation = FaceRotation(face); }

    // 明暗：依世界座標的面朝向計算（轉動時跟著變）
    void LateUpdate()
    {
        if (mesh == null) return;
        var cols = new Color[localNormals.Length];
        for (int i = 0; i < cols.Length; i++)
        {
            var wn = transform.TransformDirection(localNormals[i]);
            float l = Mathf.Clamp01(Vector3.Dot(wn, -LightDir) * 0.5f + 0.55f);
            var c = tint * (0.45f + 0.6f * l);
            // Sprites/Default 不剔除背面也不寫深度：背對鏡頭（鏡頭看向 +z）的面設為透明，避免畫在正面上
            c.a = wn.z < 0.01f ? 1f : 0f;
            cols[i] = c;
        }
        mesh.colors = cols;
    }

    // ---------- 網格：每面 4 頂點、各自 UV（atlas 3×2）----------
    static Mesh BuildCube()
    {
        var verts = new List<Vector3>(); var uvs = new List<Vector2>(); var norms = new List<Vector3>(); var tris = new List<int>();
        for (int f = 0; f < 6; f++)
        {
            Vector3 n = Normals[f];
            Vector3 up = Mathf.Abs(n.y) > 0.5f ? Vector3.forward : Vector3.up;
            // 從面外側看時，right 要指向畫面右方（Cross(up, n) 會左右鏡像，附魔角標左右對調）
            Vector3 right = Vector3.Cross(n, up);
            Vector3 c = n * 0.5f;
            int b = verts.Count;
            verts.Add(c - right * 0.5f - up * 0.5f); verts.Add(c + right * 0.5f - up * 0.5f);
            verts.Add(c + right * 0.5f + up * 0.5f); verts.Add(c - right * 0.5f + up * 0.5f);
            float u0 = (f % 3) / 3f, v0 = (f / 3) / 2f, du = 1f / 3f, dv = 0.5f;
            uvs.Add(new Vector2(u0, v0)); uvs.Add(new Vector2(u0 + du, v0)); uvs.Add(new Vector2(u0 + du, v0 + dv)); uvs.Add(new Vector2(u0, v0 + dv));
            for (int k = 0; k < 4; k++) norms.Add(n);
            tris.AddRange(new[] { b, b + 2, b + 1, b, b + 3, b + 2 });
        }
        var m = new Mesh { name = "Die" };
        m.SetVertices(verts); m.SetUVs(0, uvs); m.SetNormals(norms); m.SetTriangles(tris, 0);
        m.RecalculateBounds();
        // 三角形繞向若反了就翻轉（確保從外側看得到）
        var t = m.triangles;
        var v = m.vertices;
        Vector3 cross = Vector3.Cross(v[t[1]] - v[t[0]], v[t[2]] - v[t[0]]);
        if (Vector3.Dot(cross, m.normals[t[0]]) > 0)
        {
            for (int i = 0; i < t.Length; i += 3) (t[i + 1], t[i + 2]) = (t[i + 2], t[i + 1]);
            m.triangles = t;
        }
        return m;
    }

    // ---------- 貼圖：點陣（3×3 排法，1～9）＋附魔角標 ----------
    static readonly int[][] Pips =
    {
        new int[0], new[] { 4 }, new[] { 0, 8 }, new[] { 0, 4, 8 }, new[] { 0, 2, 6, 8 }, new[] { 0, 2, 4, 6, 8 },
        new[] { 0, 2, 3, 5, 6, 8 }, new[] { 0, 2, 3, 4, 5, 6, 8 }, new[] { 0, 1, 2, 3, 5, 6, 7, 8 }, new[] { 0, 1, 2, 3, 4, 5, 6, 7, 8 },
    };

    static Texture2D Atlas(List<DiceManager.DiceFace> faces)
    {
        var tex = new Texture2D(Cell * 3, Cell * 2, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
        var px = new Color[tex.width * tex.height];
        Color ivory = new Color32(246, 240, 225, 255), border = new Color32(150, 140, 120, 255), pip = new Color32(35, 35, 45, 255);
        for (int f = 0; f < 6; f++)
        {
            var face = f < faces.Count ? faces[f] : null;
            int value = face != null ? Mathf.Clamp(face.point, 0, 9) : 0;
            bool mapEn = face != null && face.enchants.Exists(e => e.scope == DiceManager.EnchantScope.Map);
            bool batEn = face != null && face.enchants.Exists(e => e.scope == DiceManager.EnchantScope.Battle);
            int ox = (f % 3) * Cell, oy = (f / 3) * Cell;
            for (int y = 0; y < Cell; y++)
                for (int x = 0; x < Cell; x++)
                {
                    bool edge = x < 6 || y < 6 || x >= Cell - 6 || y >= Cell - 6;
                    Color c = edge ? border : ivory;
                    // 點陣
                    foreach (int p in Pips[value])
                    {
                        float cx = 28 + (p % 3) * 36, cy = Cell - 28 - (p / 3) * 36;
                        if ((x - cx) * (x - cx) + (y - cy) * (y - cy) <= 11 * 11) { c = pip; break; }
                    }
                    // 附魔角標：右上金菱形（地圖）、左上紅菱形（戰鬥）
                    if (mapEn && Mathf.Abs(x - (Cell - 22)) + Mathf.Abs(y - (Cell - 22)) <= 12) c = new Color32(255, 196, 40, 255);
                    if (batEn && Mathf.Abs(x - 22) + Mathf.Abs(y - (Cell - 22)) <= 12) c = new Color32(220, 60, 60, 255);
                    px[(oy + y) * tex.width + ox + x] = c;
                }
        }
        tex.SetPixels(px); tex.Apply();
        return tex;
    }
}
