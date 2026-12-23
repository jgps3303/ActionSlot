using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// 切換場景時淡出→載入→淡入。切場景那一幀 Unity 會做一次完整 GC＋新場景初始化（編輯器裡約 0.5 秒），
/// 不遮住的話看起來就是「卡一下」；在全黑時發生就看不出來。全部的場景切換都請走 SceneFader.Load。
/// </summary>
public class SceneFader : MonoBehaviour
{
    const float FadeOut = 0.18f, FadeIn = 0.3f;
    static SceneFader instance;
    CanvasGroup group;
    bool busy;

    public static void Load(string scene)
    {
        if (instance == null) Create();
        if (instance.busy) return;
        instance.StartCoroutine(instance.Run(scene));
    }

    static void Create()
    {
        var go = new GameObject("SceneFader", typeof(Canvas), typeof(CanvasGroup), typeof(GraphicRaycaster));
        DontDestroyOnLoad(go);
        var canvas = go.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 32000;   // 蓋過所有 UI
        var img = new GameObject("Black", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        img.transform.SetParent(go.transform, false);
        var rt = img.rectTransform; rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
        img.color = new Color32(28, 24, 18, 255);   // 墨色（比純黑柔和）
        instance = go.AddComponent<SceneFader>();
        instance.group = go.GetComponent<CanvasGroup>();
        instance.group.alpha = 0f;
        instance.group.blocksRaycasts = false;
    }

    IEnumerator Run(string scene)
    {
        busy = true;
        group.blocksRaycasts = true;                 // 淡出期間擋住點擊
        for (float t = 0; t < FadeOut; t += Time.unscaledDeltaTime) { group.alpha = t / FadeOut; yield return null; }
        group.alpha = 1f;
        yield return null;                           // 確保全黑那一幀已經畫出來
        SceneManager.LoadScene(scene);
        yield return null;                           // 載入＋GC
        yield return null;                           // 新場景 Start()
        yield return null;
        for (float t = 0; t < FadeIn; t += Time.unscaledDeltaTime) { group.alpha = 1f - t / FadeIn; yield return null; }
        group.alpha = 0f;
        group.blocksRaycasts = false;
        busy = false;
    }
}
