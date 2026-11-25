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
    // 光從上方（桌面法線方向）略偏右照下：頂面最亮、右側面次之、左側面最暗
    static readonly Vector3 LightDir = new Vector3(0.35f, -0.8f, 0.45f).normalized;
    // 與棋盤磚塊相同的斜視角：菱形頂面高寬比 1:2 → 俯角 30°
    const float ViewElevation = 30f;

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
    /// 靜止姿勢：第 face 面朝上（桌面法線），用與棋盤磚塊相同的斜視角呈現（看得到頂面與兩個側面）。
    /// yawStep：繞桌面法線轉 45°＋90°×yawStep（四種擺法都與棋盤菱形對齊）。
    /// </summary>
    public static Quaternion RestRotation(int face, int yawStep)
    {
        float e = ViewElevation * Mathf.Deg2Rad;
        var tableUp = new Vector3(0f, Mathf.Cos(e), -Mathf.Sin(e));        // 桌面法線（朝上、略朝鏡頭）
        var tableFwd = new Vector3(0f, Mathf.Sin(e), Mathf.Cos(e));        // 桌面上「往遠處」的方向
        var table = Quaternion.LookRotation(tableFwd, tableUp);            // 桌面座標 → 世界
        var yaw = Quaternion.AngleAxis(45f + 90f * yawStep, Vector3.up);   // 桌面上轉向，對齊菱形
        Vector3 n = Normals[face];
        var faceToTable = Quaternion.Inverse(Quaternion.LookRotation(FaceUp(n), n));   // 結果面 → +Y、面的上方 → +Z
        return table * yaw * faceToTable;
    }

    /// <summary>每個面在貼圖上的「上方」（與 BuildCube 的 UV 方向一致）。</summary>
    static Vector3 FaceUp(Vector3 n) => Mathf.Abs(n.y) > 0.5f ? Vector3.forward : Vector3.up;

    int restFace, restYaw;

    /// <summary>
    /// 拋擲：從畫面外拋進來，翻滾並彈跳三次（越來越低），停在 restPos，結果面朝上（斜視角 3D）。
    /// landed：靜止時呼叫（MapScreen 等全部靜止後再一起移到中間）。
    /// </summary>
    public void Throw(Vector3 restPos, Vector3 from, int face, int yawStep, float delay, Action landed)
    {
        restFace = face; restYaw = yawStep;
        var rnd = new System.Random(Index * 97 + Time.frameCount);
        float R(float a) => (float)(rnd.NextDouble() * 2 - 1) * a;
        transform.DOKill();
        transform.localPosition = from;
        var b1 = restPos + new Vector3(R(0.8f), R(0.4f), 0);
        var b2 = restPos + new Vector3(R(0.35f), R(0.2f), 0);
        var seq = DOTween.Sequence();
        seq.AppendInterval(delay);
        seq.Append(transform.DOLocalJump(b1, 2.2f, 1, 0.55f).SetEase(Ease.Linear));
        seq.Append(transform.DOLocalJump(b2, 0.9f, 1, 0.32f).SetEase(Ease.Linear));
        seq.Append(transform.DOLocalJump(restPos, 0.35f, 1, 0.2f).SetEase(Ease.OutQuad));
        float flight = 0.55f + 0.32f + 0.2f;
        // 翻滾：越來越慢，最後 0.18 秒轉到靜止姿勢
        var axis = new Vector3(R(1) + 0.5f, R(1), R(1) + 0.3f).normalized;
        float speed = 1000f + (float)rnd.NextDouble() * 500f;
        seq.Insert(delay, DOVirtual.Float(1f, 0.1f, flight - 0.18f, k => transform.Rotate(axis, speed * k * Time.deltaTime, Space.World)));
        seq.Insert(delay + flight - 0.18f, transform.DOLocalRotateQuaternion(RestRotation(face, yawStep), 0.18f).SetEase(Ease.OutQuad));
        seq.OnComplete(() => landed?.Invoke());
    }

    /// <summary>從靜止處移到中間（維持 3D 靜止姿勢）。</summary>
    public void MoveTo(Vector3 pos, float duration) =>
        transform.DOLocalMove(pos, duration).SetEase(Ease.InOutQuad);

    /// <summary>直接擺在位置上（不播動畫，例如切語言重建畫面）。</summary>
    public void Settle(int face) { restFace = face; transform.localRotation = RestRotation(face, 0); }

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
