using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using UnityEngine;

/// <summary>
/// 冒險層級的資料表（Assets/Resources/Data/）：
///   Decks.csv       deck, card, count            初始牌組等
///   Enemies.csv     id, hp, speed, ai, width, height, color   敵人（名稱在 Text.csv：enemy.&lt;id&gt;.name）
///   Encounters.csv  id, act, tier, enemies, weight            遭遇（enemies 以 | 分隔；tier：normal/elite/boss）
///   EnemyMoves.csv  enemy, move, script, weight, cond, limit, repeat   敵人招式（ScriptedAI 讀，見 EnemyMoves.cs／tools/README.md）
/// </summary>
public static class GameData
{
    public class EnemyRow
    {
        public string id, ai;
        public int hp;
        public float speed;
        public Vector2 size;
        public Color color;
    }

    public class EncounterRow
    {
        public string id, tier;
        public int act;
        public List<string> enemies;
        public float weight;
    }

    static Dictionary<string, EnemyRow> enemies;
    static Dictionary<string, TileTypeRow> tileTypes;
    static Dictionary<string, Dictionary<CardRarity, float>> rewardPools;
    static Dictionary<string, string> rewards;
    static Dictionary<string, string> shop;

    /// <summary>商店設定（Shop.csv：key → value）。</summary>
    public static string Shop(string key, string fallback = "") { Load(); return shop.TryGetValue(key, out var v) && v != "" ? v : fallback; }

    /// <summary>獎勵池：稀有度 → 權重（RewardPools.csv）。</summary>
    public static Dictionary<CardRarity, float> RewardPool(string id) { Load(); return rewardPools.TryGetValue(id, out var p) ? p : null; }
    /// <summary>獎勵指令（Rewards.csv：battle_normal、treasure、rest_heal…）。</summary>
    public static string Reward(string id) { Load(); return rewards.TryGetValue(id, out var r) ? r : ""; }
    static List<BoardTemplateRow> templates;

    public static IDictionary<string, TileTypeRow> TileTypes { get { Load(); return tileTypes; } }
    public static TileTypeRow TileType(string id) { Load(); return tileTypes.TryGetValue(id, out var t) ? t : null; }

    /// <summary>該大關的棋盤模板；沒有就用最接近的較低大關。</summary>
    /// <summary>指定 id 的模板（測試冒險用 test）。</summary>
    public static BoardTemplateRow TemplateById(string id) { Load(); return templates.FirstOrDefault(t => t.id == id); }

    public static BoardTemplateRow Template(int act)
    {
        Load();
        return templates.Where(t => t.act <= act).OrderByDescending(t => t.act).FirstOrDefault() ?? templates.FirstOrDefault();
    }
    static List<EncounterRow> encounters;
    static List<(string deck, string card, int count)> decks;

    public static EnemyRow Enemy(string id) { Load(); return enemies.TryGetValue(id, out var e) ? e : null; }
    public static EncounterRow Encounter(string id) { Load(); return encounters.FirstOrDefault(e => e.id == id); }

    public static IEnumerable<(string card, int count)> Deck(string deckId)
    {
        Load();
        return decks.Where(d => d.deck == deckId).Select(d => (d.card, d.count));
    }

    /// <summary>依大關與強度抽一個遭遇（權重隨機；避免和上一場相同）。找不到該大關就退回最接近的較低大關。</summary>
    public static EncounterRow PickEncounter(int act, string tier, System.Random rng, string avoidId = null)
    {
        Load();
        var pool = encounters.Where(e => e.tier == tier && e.act == act).ToList();
        for (int a = act - 1; pool.Count == 0 && a >= 1; a--) pool = encounters.Where(e => e.tier == tier && e.act == a).ToList();
        if (pool.Count == 0) { Debug.LogError($"[GameData] 沒有 act={act} tier={tier} 的遭遇"); return null; }
        if (pool.Count > 1 && avoidId != null) pool.RemoveAll(e => e.id == avoidId);
        float total = pool.Sum(e => e.weight), roll = (float)rng.NextDouble() * total;
        foreach (var e in pool) { roll -= e.weight; if (roll <= 0) return e; }
        return pool[pool.Count - 1];
    }

    // ---------- 載入 ----------
    static void Load()
    {
        if (enemies != null) return;
        enemies = new Dictionary<string, EnemyRow>();
        tileTypes = new Dictionary<string, TileTypeRow>();
        rewardPools = new Dictionary<string, Dictionary<CardRarity, float>>();
        rewards = new Dictionary<string, string>();
        shop = new Dictionary<string, string>();
        templates = new List<BoardTemplateRow>();
        encounters = new List<EncounterRow>();
        decks = new List<(string, string, int)>();

        foreach (var r in Rows("Enemies"))
        {
            var e = new EnemyRow
            {
                id = r["id"], ai = r["ai"],
                hp = Int(r["hp"], 10), speed = Float(r["speed"], 50),
                size = new Vector2(Float(r["width"], 100), Float(r["height"], 100)),
                color = ColorUtility.TryParseHtmlString(r["color"], out var c) ? c : Color.white,
            };
            enemies[e.id] = e;
        }
        foreach (var r in Rows("Encounters"))
            encounters.Add(new EncounterRow
            {
                id = r["id"], tier = r["tier"].ToLowerInvariant(), act = Int(r["act"], 1), weight = Float(r["weight"], 1),
                enemies = r["enemies"].Split('|').Select(x => x.Trim()).Where(x => x != "").ToList(),
            });
        foreach (var r in Rows("TileTypes"))
            tileTypes[r["id"]] = new TileTypeRow
            {
                id = r["id"], color = r["color"], reshuffle = Int(r["reshuffle"], 1) != 0,
                minGap = Int(r["min_gap"], 0), startBuffer = Int(r["start_buffer"], 0),
            };
        foreach (var r in Rows("BoardTemplates"))
        {
            var t = new BoardTemplateRow
            {
                id = r["id"], act = Int(r["act"], 1), size = Int(r["size"], 24), rolls = Int(r["rolls"], 12),
                filler = string.IsNullOrEmpty(r["filler"]) ? "monster" : r["filler"],
            };
            // 欄名是格子種類 id 的欄位＝該種格子的數量
            foreach (var kv in r) if (tileTypes.ContainsKey(kv.Key)) t.counts[kv.Key] = Int(kv.Value, 0);
            templates.Add(t);
        }
        foreach (var r in Rows("RewardPools"))
        {
            var w = new Dictionary<CardRarity, float>();
            foreach (var kv in r)
                if (System.Enum.TryParse(kv.Key, out CardRarity rar) && Float(kv.Value, 0) > 0) w[rar] = Float(kv.Value, 0);
            rewardPools[r["pool"]] = w;
        }
        foreach (var r in Rows("Rewards")) rewards[r["id"]] = r["commands"];
        foreach (var r in Rows("Shop")) shop[r["key"]] = r["value"];
        foreach (var r in Rows("Decks"))
            decks.Add((r["deck"], r["card"], Int(r["count"], 1)));
    }

    /// <summary>讀 CSV 成「欄名 → 值」的列（沿用 CardDatabase 的 CSV 解析）。</summary>
    public static IEnumerable<Dictionary<string, string>> Rows(string name)
    {
        var asset = Resources.Load<TextAsset>("Data/" + name);
        if (asset == null) { Debug.LogError($"[GameData] 找不到 Resources/Data/{name}.csv"); yield break; }
        var table = CardDatabase.ParseCsv(asset.text);
        if (table.Count == 0) yield break;
        var header = table[0].Select(h => h.Trim()).ToList();
        for (int i = 1; i < table.Count; i++)
        {
            if (table[i].Count == 0 || string.IsNullOrWhiteSpace(table[i][0])) continue;
            var row = new Dictionary<string, string>();
            for (int c = 0; c < header.Count; c++) row[header[c]] = c < table[i].Count ? table[i][c].Trim() : "";
            yield return row;
        }
    }

    static int Int(string s, int fallback) =>
        float.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out var f) ? Mathf.RoundToInt(f) : fallback;
    static float Float(string s, float fallback) =>
        float.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out var f) ? f : fallback;
}
