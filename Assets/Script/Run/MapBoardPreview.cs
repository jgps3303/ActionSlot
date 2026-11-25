using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 編輯模式的棋盤預覽（白模）：打開 Map 場景就看得到棋盤排版，不必按 Play。
/// 預覽物件不存進場景（HideFlags.DontSave）；按 Play 時自動移除，由 MapScreen 生成真正的棋盤。
/// </summary>
[ExecuteAlways]
public class MapBoardPreview : MonoBehaviour
{
    [Tooltip("預覽第幾大關的模板（BoardTemplates.csv）")]
    [Min(1)] public int act = 1;
    [Tooltip("勾選＝白模（全白方塊＋格子名稱）；不勾＝依格子種類上色")]
    public bool greybox = true;
    [Tooltip("生成用的亂數種子（換數字看不同排法）")]
    public int seed = 1;

    GameObject preview;

    void OnEnable() => Rebuild();
    void OnDisable() => Clear();

    // Inspector 改了參數就重建（延到下一次編輯器更新，避免在 OnValidate 裡建立物件）
    void OnValidate()
    {
#if UNITY_EDITOR
        if (!Application.isPlaying)
            UnityEditor.EditorApplication.delayCall += () => { if (this != null && isActiveAndEnabled) Rebuild(); };
#endif
    }

    void Rebuild()
    {
        Clear();
        if (Application.isPlaying)
        {
            // 遊戲中由 MapScreen 生成；若有殘留的編輯預覽（例如未正常清除）一併移除
            foreach (Transform child in transform) Destroy(child.gameObject);
            return;
        }
        var template = GameData.Template(act);
        if (template == null) return;
        var warnings = new List<string>();
        var board = BoardGenerator.Generate(template, GameData.TileTypes, new System.Random(seed), warnings);
        foreach (var w in warnings) Debug.LogWarning("[MapBoardPreview] " + w);

        preview = new GameObject("BoardPreview（編輯預覽，不存檔）");
        preview.hideFlags = HideFlags.DontSave;
        preview.transform.SetParent(transform, false);
        var view = preview.AddComponent<MapBoardView>();
        view.greybox = greybox;
        view.Build(board);
        view.PlaceToken(0);
        foreach (var t in preview.GetComponentsInChildren<Transform>(true)) t.gameObject.hideFlags = HideFlags.DontSave;
    }

    void Clear()
    {
        if (preview == null) return;
        if (Application.isPlaying) Destroy(preview); else DestroyImmediate(preview);
        preview = null;
    }
}
