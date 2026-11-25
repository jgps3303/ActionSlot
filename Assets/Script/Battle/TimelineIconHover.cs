using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>時間軸頭像：滑鼠移上顯示名稱、速度、進度（BattleHUD 的提示框）。</summary>
public class TimelineIconHover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    TimeLineManager timeline;
    GameObject owner;

    public void Init(TimeLineManager tl, GameObject o) { timeline = tl; owner = o; }

    public void OnPointerEnter(PointerEventData e)
    {
        if (BattleHUD.Instance == null || owner == null) return;
        var unit = owner.GetComponent<Unit>();
        string name = unit != null ? unit.DisplayName : owner.name;
        string state = timeline != null && timeline.CurrentActor == owner
            ? Loc.Get("ui.acting", "行動中")
            : Loc.Format("ui.progress", "進度 {p}%", ("p", Mathf.RoundToInt((timeline != null ? timeline.ProgressOf(owner) : 0f) * 100f)));
        string speed = unit != null ? Loc.Format("ui.speed", "速度 {s}", ("s", Mathf.RoundToInt(unit.GetSpeed()))) : "";
        BattleHUD.Instance.TooltipOwner = this;
        BattleHUD.Instance.ShowTooltip($"{name}\n{speed}　{state}", e.position);
    }

    public void OnPointerExit(PointerEventData e) { if (BattleHUD.Instance != null) BattleHUD.Instance.HideTooltipIfOwner(this); }
    void OnDisable() { if (BattleHUD.Instance != null) BattleHUD.Instance.HideTooltipIfOwner(this); }
}
