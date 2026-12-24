using System;
using System.Collections.Generic;
using System.Linq;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 冒險中的戰鬥：依 RunState.pendingEncounter 生成敵人（Enemies.csv / Encounters.csv），
/// 並停用場景裡預先擺好的測試敵人。必須在 TimeLineManager.Start（建立時間軸頭像）之前執行。
/// </summary>
public static class EncounterSpawner
{
    public static void SpawnIfRun()
    {
        if (!RunManager.Active) return;
        var enc = GameData.Encounter(RunManager.Instance.State.pendingEncounter);
        if (enc == null) { Debug.LogError("[EncounterSpawner] 沒有進行中的遭遇，沿用場景敵人"); return; }

        // 場景裡的測試敵人：先停用（Find 系列找不到停用物件，時間軸不會建立它們的頭像）再刪除
        Transform parent = null;
        foreach (var em in UnityEngine.Object.FindObjectsByType<EnemyManager>(FindObjectsSortMode.None))
        {
            if (parent == null) parent = em.transform.parent;
            em.gameObject.SetActive(false);
            UnityEngine.Object.Destroy(em.gameObject);
        }
        if (parent == null)
        {
            var canvas = UnityEngine.Object.FindAnyObjectByType<Canvas>();
            parent = canvas != null ? canvas.rootCanvas.transform : null;
        }

        // 由右往左排在戰場右半邊
        int n = enc.enemies.Count;
        for (int i = 0; i < n; i++)
        {
            var row = GameData.Enemy(enc.enemies[i]);
            if (row == null) { Debug.LogError($"[EncounterSpawner] Enemies.csv 沒有「{enc.enemies[i]}」"); continue; }
            float x = 520f + (i - (n - 1) / 2f) * 300f;
            var em = Spawn(row, parent, new Vector2(x, GroundY), i);
            em.isBoss = enc.tier == "boss";
        }
    }

    /// <summary>場上最多幾隻敵人（召喚超過就不再召喚）。</summary>
    public const int MaxEnemies = 5;

    /// <summary>敵人腳底的高度（Battlefield 座標）：大隻的往上長，血條才不會壓到下方的行動槽列。</summary>
    const float GroundY = -50f;

    // 召喚後的站位：敵人排在 [FormationLo, FormationHi]（Battlefield 座標，玩家在 -500 附近），以 FormationCenter 為中心；
    // 每隻至少佔 MinSlot 寬（狀態列 220＋間隔），排不下就等比例壓縮。
    const float FormationLo = -260f, FormationHi = 870f, FormationCenter = 520f, MinSlot = 240f;

    /// <summary>戰鬥中召喚敵人（EnemyCommands 的 summon）：新單位站最前面（靠玩家），其他敵人滑開重新排列，加進時間軸。回傳 null＝場上已滿。</summary>
    public static EnemyManager SpawnSummon(string id)
    {
        var row = GameData.Enemy(id);
        if (row == null) { Debug.LogError($"[EncounterSpawner] 召喚：Enemies.csv 沒有「{id}」"); return null; }
        var live = UnityEngine.Object.FindObjectsByType<EnemyManager>(FindObjectsSortMode.None).Where(e => !e.IsDead).ToList();
        if (live.Count >= MaxEnemies) return null;
        Transform parent = live.Count > 0 ? live[0].transform.parent : null;
        if (parent == null) { var canvas = UnityEngine.Object.FindAnyObjectByType<Canvas>(); parent = canvas != null ? canvas.rootCanvas.transform : null; }
        float ground = live.Count > 0 && live[0].transform is RectTransform lr ? lr.anchoredPosition.y - lr.sizeDelta.y * lr.pivot.y : GroundY;

        var em = Spawn(row, parent, new Vector2(FormationLo, ground), live.Count);
        var rt = (RectTransform)em.transform;
        var units = live.Select(e => e.transform as RectTransform).Where(r => r != null).ToList();
        Relayout(units, rt);
        rt.localScale = Vector3.one * 0.6f;
        rt.DOScale(1f, 0.25f).SetEase(Ease.OutBack);
        if (TimeLineManager.Instance != null) TimeLineManager.Instance.AddEnemy(em.gameObject);
        UnitArt.GroundShadow(rt);
        return em;
    }

    static float SlotWidth(RectTransform r) => Mathf.Max(r.sizeDelta.x + 20f, MinSlot);

    /// <summary>front 排最前面，其餘依目前左右順序往後排；舊單位用補間滑過去，front 直接就位。</summary>
    static void Relayout(List<RectTransform> others, RectTransform front)
    {
        foreach (var gone in slide.Keys.Where(r => r == null).ToList()) slide.Remove(gone);   // 上一場留下的
        var order = others.OrderBy(u => u.anchoredPosition.x).ToList();
        order.Insert(0, front);
        float total = order.Sum(SlotWidth), span = FormationHi - FormationLo;
        float k = total > span ? span / total : 1f;
        float x = Mathf.Clamp(FormationCenter - total * k / 2f, FormationLo, FormationHi - total * k);
        foreach (var u in order)
        {
            float w = SlotWidth(u) * k, target = x + w / 2f;
            x += w;
            if (u == front) { u.anchoredPosition = new Vector2(target, u.anchoredPosition.y); continue; }
            if (slide.TryGetValue(u, out var old) && old.IsActive()) old.Kill();   // 只停舊的滑動，不動縮放（連續召喚時前一隻還在放大）
            slide[u] = u.DOAnchorPosX(target, 0.35f).SetEase(Ease.OutCubic);
        }
    }

    static readonly Dictionary<RectTransform, Tween> slide = new Dictionary<RectTransform, Tween>();

    /// <summary>pos.x＝中心，pos.y＝腳底。</summary>
    static EnemyManager Spawn(GameData.EnemyRow row, Transform parent, Vector2 pos, int index)
    {
        var go = new GameObject($"{row.id}_{index + 1}", typeof(RectTransform));
        go.layer = parent != null ? parent.gameObject.layer : 5;
        go.tag = "Enemy";
        var rt = (RectTransform)go.transform;
        rt.SetParent(parent, false);
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = row.size;
        rt.anchoredPosition = new Vector2(pos.x, pos.y + row.size.y * rt.pivot.y);

        go.AddComponent<Image>().color = row.color;   // 暫代外觀（純色）

        // AI 要比 EnemyManager 先加（EnemyManager.Awake 會抓 AI）
        var aiType = Type.GetType(row.ai);
        if (aiType != null && typeof(BaseEnemyAI).IsAssignableFrom(aiType)) go.AddComponent(aiType);
        else Debug.LogError($"[EncounterSpawner] 敵人「{row.id}」的 AI「{row.ai}」不存在");

        var data = ScriptableObject.CreateInstance<EnemyData>();
        data.MaxHp = row.hp;
        data.baseSpeed = row.speed;
        var em = go.AddComponent<EnemyManager>();
        em.enemyData = data;
        em.enemyId = row.id;

        // 名稱（敵人頭上）
        var nameRt = new GameObject("Name", typeof(RectTransform)).GetComponent<RectTransform>();
        nameRt.gameObject.layer = go.layer;
        nameRt.SetParent(rt, false);
        nameRt.anchorMin = new Vector2(0, 1); nameRt.anchorMax = new Vector2(1, 1); nameRt.pivot = new Vector2(0.5f, 0);
        nameRt.sizeDelta = new Vector2(80, 32); nameRt.anchoredPosition = new Vector2(0, 6);
        var t = nameRt.gameObject.AddComponent<Text>();
        t.font = CardView.UIFont; t.fontSize = 22; t.fontStyle = FontStyle.Bold;
        t.alignment = TextAnchor.MiddleCenter; t.color = Color.white; t.raycastTarget = false;
        t.horizontalOverflow = HorizontalWrapMode.Overflow;
        t.text = Loc.Get($"enemy.{row.id}.name", row.id);
        return em;
    }
}
