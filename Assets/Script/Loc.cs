using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 多語言：所有顯示給玩家的文字都從 Text.csv 查（key → 各語言欄）。
/// 目前語言找不到或空白 → 退回 zh-TW → 退回呼叫端給的預設文字。
/// 開發中按 F9 輪流切換語言（BattleHUD 處理）；畫面上的卡牌/HUD 會即時更新。
/// </summary>
public static class Loc
{
    public const string Default = "zh-TW";

    /// <summary>語言變更時觸發（需要重建文字的畫面可訂閱）。</summary>
    public static event Action LanguageChanged;

    public static string Language
    {
        get => CardDatabase.Language;
        set
        {
            if (string.IsNullOrEmpty(value) || value == CardDatabase.Language) return;
            CardDatabase.Language = value;
            Version++;
            LanguageChanged?.Invoke();
        }
    }

    /// <summary>每次切換語言 +1（畫面可用來判斷是否要重畫）。</summary>
    public static int Version { get; private set; }

    /// <summary>Text.csv 表頭列出的語言（key 欄以外）。</summary>
    public static IReadOnlyList<string> Languages => CardDatabase.Languages;

    public static string Get(string key, string fallback = null) => CardDatabase.Text(key, fallback ?? key);

    /// <summary>取文字並代入 {名稱}：Loc.Format("ui.enemyN", "敵人{n}", ("n", 2))。</summary>
    public static string Format(string key, string fallback, params (string name, object value)[] args)
    {
        string s = Get(key, fallback);
        foreach (var (name, value) in args) s = s.Replace("{" + name + "}", value?.ToString());
        return s;
    }

    /// <summary>切到下一個語言（開發測試用）。</summary>
    public static void Cycle()
    {
        var langs = Languages;
        if (langs == null || langs.Count == 0) return;
        int i = 0;
        for (; i < langs.Count; i++) if (langs[i] == Language) break;
        Language = langs[(i + 1) % langs.Count];
        Debug.Log("[Loc] 語言：" + Language);
    }
}
