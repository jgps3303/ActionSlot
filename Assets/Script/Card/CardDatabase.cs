using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;

/// <summary>
/// 卡牌表格（Assets/Resources/Data/Cards.csv、Text.csv）。
/// CardFactory 建立卡牌後呼叫 Apply：表格數值與文本覆蓋類別預設值——**表格為準**。
/// 欄位說明見 tools/README.md；改完表格跑 python tools/validate_tables.py。
/// </summary>
public static class CardDatabase
{
    /// <summary>目前語言（Text.csv 的欄位名）。找不到時退回 zh-TW。</summary>
    public static string Language = "zh-TW";
    const string FallbackLanguage = "zh-TW";

    public class Row
    {
        public string id, element, art, frame, background;
        public string alchemy, upAlchemy;   // 鍊金素材（Alchemy.cs）   // 外觀：art 空白＝用 id 找圖；frame/background 空白＝套 CardStyle
        public CardType type;
        public CardTarget target;
        public CardRarity rarity;
        public ActionType action;
        public SpecialType special;
        public CardTag tags, upTags;
        public int cost, damage, hits = 1, guard, draw, magic, magic2;
        public float advance, advance2;
        public int duration;
        // 升級：up_cost_to 是設定值（null = 不變），其餘是增減
        public int? upCostTo;
        public int upDamage, upHits, upGuard, upDraw, upMagic, upMagic2;
        public float upAdvance, upAdvance2;
        public int upDuration;
    }

    static Dictionary<string, Row> rows;
    static Dictionary<string, Dictionary<string, string>> texts;   // key → (語言 → 文字)
    static readonly List<string> languages = new List<string>();
    /// <summary>Text.csv 表頭列出的語言。</summary>
    public static IReadOnlyList<string> Languages { get { EnsureLoaded(); return languages; } }

    public static int Count { get { EnsureLoaded(); return rows.Count; } }
    public static bool TryGet(string id, out Row row) { EnsureLoaded(); return rows.TryGetValue(id, out row); }

    /// <summary>把表格那一列套到卡牌上（數值、類型、標記、名稱、說明模板）。查無資料回傳 false 並報錯。</summary>
    public static bool Apply(CardData d)
    {
        if (d == null) return false;
        EnsureLoaded();
        if (!rows.TryGetValue(d.cardName, out var r))
        {
            Debug.LogError($"[CardDatabase] Cards.csv 沒有「{d.cardName}」這張卡，沿用類別預設值");
            return false;
        }
        d.row = r;
        d.element = r.element;
        d.alchemy = r.alchemy;
        d.artKey = string.IsNullOrEmpty(r.art) ? r.id : r.art;
        d.frameKey = r.frame;
        d.backgroundKey = r.background;
        d.cardType = r.type; d.cardTarget = r.target; d.cardRarity = r.rarity;
        d.actionType = r.action; d.specialType = r.special; d.tags = r.tags;
        d.cost = r.cost; d.baseDamage = r.damage; d.baseAttackTime = r.hits; d.baseGuard = r.guard;
        d.baseDraw = r.draw; d.baseMagicNumber = r.magic; d.baseMagicNumber2 = r.magic2;
        d.baseAdvance = r.advance; d.baseAdvance2 = r.advance2; d.baseDuration = r.duration;
        d.cardDisplayName = Text($"card.{r.id}.name", d.cardDisplayName ?? r.id);
        d.descTemplate = Text($"card.{r.id}.desc", d.cardDiscription ?? "");
        d.UpgradeDiscription = Text($"card.{r.id}.upgrade", "");
        return true;
    }

    /// <summary>取文本：目前語言 → zh-TW → fallback。</summary>
    public static string Text(string key, string fallback = "")
    {
        EnsureLoaded();
        if (texts.TryGetValue(key, out var byLang))
        {
            if (byLang.TryGetValue(Language, out var t) && !string.IsNullOrEmpty(t)) return t;
            if (byLang.TryGetValue(FallbackLanguage, out t) && !string.IsNullOrEmpty(t)) return t;
        }
        return fallback;
    }

    // ---------- 載入 ----------
    static void EnsureLoaded()
    {
        if (rows != null) return;
        rows = new Dictionary<string, Row>();
        texts = new Dictionary<string, Dictionary<string, string>>();
        LoadCards();
        LoadTexts();
        LoadStyles();
    }

    static void LoadCards()
    {
        var asset = Resources.Load<TextAsset>("Data/Cards");
        if (asset == null) { Debug.LogError("[CardDatabase] 找不到 Resources/Data/Cards.csv"); return; }
        var table = ParseCsv(asset.text);
        if (table.Count == 0) return;
        var header = table[0];
        for (int i = 1; i < table.Count; i++)
        {
            var cells = table[i];
            if (cells.Count == 0 || string.IsNullOrWhiteSpace(cells[0])) continue;
            var get = MakeGetter(header, cells);
            var r = new Row { id = get("id").Trim(), element = get("element").Trim(), art = get("art").Trim(),
                              frame = get("frame").Trim(), background = get("background").Trim() };
            string where = $"Cards.csv 第 {i + 1} 列（{r.id}）";
            r.type = ParseEnum(get("type"), CardType.SKILL, where, "type");
            r.target = ParseEnum(get("target"), CardTarget.NONE, where, "target");
            r.rarity = ParseEnum(get("rarity"), CardRarity.BASIC, where, "rarity");
            r.action = ParseEnum(get("action"), ActionType.NORMAL, where, "action");
            r.special = ParseEnum(get("special"), SpecialType.NONE, where, "special");
            r.tags = ParseTags(get("tags"), where, "tags");
            r.alchemy = get("alchemy").Trim();
            r.upAlchemy = get("up_alchemy").Trim();
            r.upTags = ParseTags(get("up_tags"), where, "up_tags");
            r.cost = Int(get("cost"), 0, where, "cost");
            r.damage = Int(get("damage"), 0, where, "damage");
            r.hits = Int(get("hits"), 1, where, "hits");
            r.guard = Int(get("guard"), 0, where, "guard");
            r.draw = Int(get("draw"), 0, where, "draw");
            r.magic = Int(get("magic"), 0, where, "magic");
            r.magic2 = Int(get("magic2"), 0, where, "magic2");
            r.advance = Float(get("advance"), 0, where, "advance");
            r.advance2 = Float(get("advance2"), 0, where, "advance2");
            r.duration = Int(get("duration"), 0, where, "duration");
            string upCost = get("up_cost_to");
            r.upCostTo = string.IsNullOrWhiteSpace(upCost) ? (int?)null : Int(upCost, 0, where, "up_cost_to");
            r.upDamage = Int(get("up_damage"), 0, where, "up_damage");
            r.upHits = Int(get("up_hits"), 0, where, "up_hits");
            r.upGuard = Int(get("up_guard"), 0, where, "up_guard");
            r.upDraw = Int(get("up_draw"), 0, where, "up_draw");
            r.upMagic = Int(get("up_magic"), 0, where, "up_magic");
            r.upMagic2 = Int(get("up_magic2"), 0, where, "up_magic2");
            r.upAdvance = Float(get("up_advance"), 0, where, "up_advance");
            r.upAdvance2 = Float(get("up_advance2"), 0, where, "up_advance2");
            r.upDuration = Int(get("up_duration"), 0, where, "up_duration");
            if (rows.ContainsKey(r.id)) Debug.LogError($"[CardDatabase] {where}：卡牌 id 重複");
            rows[r.id] = r;
        }
    }

    static void LoadTexts()
    {
        var asset = Resources.Load<TextAsset>("Data/Text");
        if (asset == null) { Debug.LogError("[CardDatabase] 找不到 Resources/Data/Text.csv"); return; }
        var table = ParseCsv(asset.text);
        if (table.Count == 0) return;
        var header = table[0];
        languages.Clear();
        for (int c = 1; c < header.Count; c++) if (!string.IsNullOrWhiteSpace(header[c])) languages.Add(header[c].Trim());
        for (int i = 1; i < table.Count; i++)
        {
            var cells = table[i];
            if (cells.Count == 0 || string.IsNullOrWhiteSpace(cells[0])) continue;
            var byLang = new Dictionary<string, string>();
            for (int c = 1; c < header.Count && c < cells.Count; c++) byLang[header[c].Trim()] = cells[c];
            texts[cells[0].Trim()] = byLang;
        }
    }

    // ---------- 外觀（CardStyle.csv）----------
    public struct Style { public bool hasColor; public Color color; public string image; }
    static Dictionary<string, Style> styles;

    /// <summary>共用外觀：key 例 rarity.RARE / type.ATTACK / element.fire / cost。</summary>
    public static bool TryStyle(string key, out Style style)
    {
        EnsureLoaded();
        return styles.TryGetValue(key, out style);
    }

    static void LoadStyles()
    {
        styles = new Dictionary<string, Style>();
        var asset = Resources.Load<TextAsset>("Data/CardStyle");
        if (asset == null) { Debug.LogWarning("[CardDatabase] 找不到 Resources/Data/CardStyle.csv，卡面用內建預設色"); return; }
        var table = ParseCsv(asset.text);
        if (table.Count == 0) return;
        var header = table[0];
        for (int i = 1; i < table.Count; i++)
        {
            var cells = table[i];
            if (cells.Count == 0 || string.IsNullOrWhiteSpace(cells[0])) continue;
            var get = MakeGetter(header, cells);
            var st = new Style { image = get("image").Trim() };
            string hex = get("color").Trim();
            if (hex != "")
            {
                st.hasColor = ColorUtility.TryParseHtmlString(hex, out st.color);
                if (!st.hasColor) Debug.LogError($"[CardDatabase] CardStyle.csv 第 {i + 1} 列（{cells[0]}）顏色「{hex}」格式錯誤（例：#FF8800 或 #FF8800CC）");
            }
            styles[cells[0].Trim()] = st;
        }
    }

    static readonly Dictionary<string, Sprite> spriteCache = new Dictionary<string, Sprite>();

    /// <summary>
    /// 依素材路徑載入 Sprite。可填：
    ///   「名字」（放在 defaultFolder 底下）、「CardArt/Fire/名字」、或 Unity 複製的「Assets/Resources/CardArt/名字.png」。
    /// 素材必須在 Assets/Resources/ 底下、匯入類型為 Sprite。找不到回傳 null（呼叫端改用預設樣式）。
    /// </summary>
    public static Sprite LoadSprite(string path, string defaultFolder)
    {
        string key = NormalizeAssetPath(path, defaultFolder);
        if (key == null) return null;
        if (spriteCache.TryGetValue(key, out var cached)) return cached;
        var sp = Resources.Load<Sprite>(key);
        spriteCache[key] = sp;   // 找不到也快取 null，避免每次重找
        return sp;
    }

    public static string NormalizeAssetPath(string path, string defaultFolder)
    {
        if (string.IsNullOrWhiteSpace(path)) return null;
        string p = path.Trim().Replace('\\', '/');
        int r = p.LastIndexOf("Resources/", StringComparison.OrdinalIgnoreCase);
        if (r >= 0) p = p.Substring(r + "Resources/".Length);
        int slash = p.LastIndexOf('/'), dot = p.LastIndexOf('.');
        if (dot > slash) p = p.Substring(0, dot);              // 去副檔名
        if (p.IndexOf('/') < 0 && !string.IsNullOrEmpty(defaultFolder)) p = defaultFolder + "/" + p;
        return p;
    }

    // ---------- 解析小工具 ----------
    static Func<string, string> MakeGetter(List<string> header, List<string> cells)
    {
        return col =>
        {
            int idx = header.IndexOf(col);
            return idx >= 0 && idx < cells.Count ? cells[idx] : "";
        };
    }

    static T ParseEnum<T>(string s, T fallback, string where, string col) where T : struct
    {
        s = s.Trim();
        if (s == "") return fallback;
        if (Enum.TryParse(s, out T v)) return v;
        Debug.LogError($"[CardDatabase] {where} 的 {col}「{s}」不是有效值");
        return fallback;
    }

    static CardTag ParseTags(string s, string where, string col)
    {
        var tags = CardTag.None;
        foreach (var part in s.Split('|'))
        {
            var p = part.Trim();
            if (p == "") continue;
            if (Enum.TryParse(p, out CardTag t)) tags |= t;
            else Debug.LogError($"[CardDatabase] {where} 的 {col}「{p}」不是有效標記");
        }
        return tags;
    }

    static int Int(string s, int fallback, string where, string col)
    {
        s = s.Trim();
        if (s == "") return fallback;
        if (float.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out float f)) return Mathf.RoundToInt(f);
        Debug.LogError($"[CardDatabase] {where} 的 {col}「{s}」不是數字");
        return fallback;
    }

    static float Float(string s, float fallback, string where, string col)
    {
        s = s.Trim();
        if (s == "") return fallback;
        if (float.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out float f)) return f;
        Debug.LogError($"[CardDatabase] {where} 的 {col}「{s}」不是數字");
        return fallback;
    }

    /// <summary>RFC 4180 CSV（支援雙引號、引號內逗號/換行、"" 跳脫、BOM）。</summary>
    public static List<List<string>> ParseCsv(string text)
    {
        var result = new List<List<string>>();
        if (string.IsNullOrEmpty(text)) return result;
        if (text[0] == '﻿') text = text.Substring(1);
        var row = new List<string>();
        var cell = new StringBuilder();
        bool inQuotes = false;
        for (int i = 0; i < text.Length; i++)
        {
            char c = text[i];
            if (inQuotes)
            {
                if (c == '"')
                {
                    if (i + 1 < text.Length && text[i + 1] == '"') { cell.Append('"'); i++; }
                    else inQuotes = false;
                }
                else cell.Append(c);
            }
            else if (c == '"') inQuotes = true;
            else if (c == ',') { row.Add(cell.ToString()); cell.Clear(); }
            else if (c == '\r') { }
            else if (c == '\n') { row.Add(cell.ToString()); cell.Clear(); result.Add(row); row = new List<string>(); }
            else cell.Append(c);
        }
        if (cell.Length > 0 || row.Count > 0) { row.Add(cell.ToString()); result.Add(row); }
        return result;
    }
}
