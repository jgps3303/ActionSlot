using System;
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
            Spawn(row, parent, new Vector2(x, 0f), i);
        }
    }

    static void Spawn(GameData.EnemyRow row, Transform parent, Vector2 pos, int index)
    {
        var go = new GameObject($"{row.id}_{index + 1}", typeof(RectTransform));
        go.layer = parent != null ? parent.gameObject.layer : 5;
        go.tag = "Enemy";
        var rt = (RectTransform)go.transform;
        rt.SetParent(parent, false);
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = row.size;
        rt.anchoredPosition = pos;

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
    }
}
