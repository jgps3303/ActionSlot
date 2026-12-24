using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// 敵人頭上的意圖標籤（下一招：「攻 6×2」「守 8」「強化」…），滑鼠移上顯示招式名與完整說明。
/// 行動中改顯示招式名稱。數字即時反映力量/虛弱/易傷等修正（每 0.2 秒更新）。
/// </summary>
public class EnemyIntentView : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    ScriptedAI ai;
    Image bg;
    Text label;
    string tip = "";
    float nextRefresh;
    string actingName;

    /// <summary>掛在敵人底下（名字上方）。</summary>
    public static EnemyIntentView Attach(ScriptedAI ai)
    {
        var parent = ai.transform as RectTransform;
        if (parent == null) return null;
        var rt = new GameObject("Intent", typeof(RectTransform)).GetComponent<RectTransform>();
        rt.gameObject.layer = parent.gameObject.layer;
        rt.SetParent(parent, false);
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f);
        rt.pivot = new Vector2(0.5f, 0f);
        rt.anchoredPosition = new Vector2(0, 44);   // 名字（高 32、離頂 6）再往上
        rt.sizeDelta = new Vector2(120, 40);
        var v = rt.gameObject.AddComponent<EnemyIntentView>();
        v.ai = ai;
        v.bg = rt.gameObject.AddComponent<Image>();
        PaperUI.Panel(v.bg, PaperUI.Red);
        var lt = new GameObject("Text", typeof(RectTransform)).GetComponent<RectTransform>();
        lt.gameObject.layer = rt.gameObject.layer;
        lt.SetParent(rt, false);
        lt.anchorMin = Vector2.zero; lt.anchorMax = Vector2.one; lt.offsetMin = new Vector2(10, 2); lt.offsetMax = new Vector2(-10, -2);
        v.label = lt.gameObject.AddComponent<Text>();
        v.label.font = CardView.UIFont; v.label.fontSize = 22; v.label.fontStyle = FontStyle.Bold;
        v.label.alignment = TextAnchor.MiddleCenter; v.label.raycastTarget = false;
        v.label.horizontalOverflow = HorizontalWrapMode.Overflow;
        PaperUI.LightText(v.label);
        v.Refresh();
        return v;
    }

    /// <summary>行動中：顯示招式名稱（行動完 ScriptedAI 重新決定下一招時恢復）。</summary>
    public void ShowActing(string moveName)
    {
        actingName = moveName;
        Refresh();
        transform.localScale = Vector3.one * 1.15f;
    }

    void LateUpdate()
    {
        if (Time.unscaledTime < nextRefresh) return;
        nextRefresh = Time.unscaledTime + 0.2f;
        Refresh();
    }

    void Refresh()
    {
        if (ai == null || label == null) return;
        if (ai.IsActing && actingName != null)
        {
            label.text = actingName;
            bg.color = PaperUI.Ink;
        }
        else
        {
            actingName = null;
            transform.localScale = Vector3.one;
            var (text, color, t) = EnemyCommands.Describe(ai.Planned, ai.Owner);
            label.text = text;
            bg.color = color;
            tip = t;
        }
        var rt = (RectTransform)transform;
        rt.sizeDelta = new Vector2(Mathf.Max(64f, label.preferredWidth + 24f), rt.sizeDelta.y);
        if (BattleHUD.Instance != null && BattleHUD.Instance.TooltipOwner == this) BattleHUD.Instance.ShowTooltip(tip, Input.mousePosition);
    }

    public void OnPointerEnter(PointerEventData e)
    {
        if (BattleHUD.Instance == null || string.IsNullOrEmpty(tip)) return;
        BattleHUD.Instance.TooltipOwner = this;
        BattleHUD.Instance.ShowTooltip(tip, e.position);
    }

    public void OnPointerExit(PointerEventData e) { if (BattleHUD.Instance != null) BattleHUD.Instance.HideTooltipIfOwner(this); }
    void OnDisable() { if (BattleHUD.Instance != null) BattleHUD.Instance.HideTooltipIfOwner(this); }
}
