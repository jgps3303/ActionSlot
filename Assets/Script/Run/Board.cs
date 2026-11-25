using System;
using System.Collections.Generic;
using System.Linq;

/// <summary>棋盤上的一格（冒險存檔的一部分）。</summary>
[Serializable]
public class TileState
{
    public string type;        // TileTypes.csv 的 id
    public bool anchored;      // 錨定：位置固定，經過起點時不參與重排（由特定事件設定，M4）
    public string eventId;     // 事件格綁定的事件（M4）
    public int visits;         // 停在這格的次數（故地重遊等用）
}

/// <summary>格子種類（TileTypes.csv）。</summary>
public class TileTypeRow
{
    public string id;
    public string color;       // #RRGGBB（暫代外觀）
    public bool reshuffle;     // 經過起點時是否參與重排（起點固定為 false）
    public int minGap;         // 同種格子之間至少相隔幾格（0＝不限）
    public int startBuffer;    // 離起點至少幾格（0＝不限）
}

/// <summary>棋盤模板（BoardTemplates.csv）：格數、擲骰次數、各種格子數量，剩下的填 filler（怪物）。</summary>
public class BoardTemplateRow
{
    public string id;
    public int act, size, rolls;
    public string filler = "monster";
    public Dictionary<string, int> counts = new Dictionary<string, int>();
}

/// <summary>
/// 棋盤生成與重排（純 C#，不依賴 Unity，可在 CLI 測試）。
/// 第 0 格固定是起點；其餘依模板數量與格子種類的規則（間隔、離起點距離）隨機放置，放不下時重試，
/// 多次失敗才放寬規則並回報警告。
/// </summary>
public static class BoardGenerator
{
    public const string Start = "start";
    const int Attempts = 300;

    /// <summary>環狀距離。</summary>
    public static int Dist(int a, int b, int size) { int d = Math.Abs(a - b) % size; return Math.Min(d, size - d); }

    public static List<TileState> Generate(BoardTemplateRow t, IDictionary<string, TileTypeRow> types, Random rng, List<string> warnings)
    {
        var board = Enumerable.Range(0, t.size).Select(_ => (TileState)null).ToList();
        board[0] = new TileState { type = Start };
        var pieces = new List<string>();
        foreach (var kv in t.counts)
            if (kv.Key != Start && kv.Key != t.filler)
                for (int i = 0; i < kv.Value; i++) pieces.Add(kv.Key);
        int free = t.size - 1;
        if (pieces.Count > free)
        {
            warnings?.Add($"模板 {t.id}：指定的格子共 {pieces.Count} 個，超過可用的 {free} 格，多的會被捨棄");
            pieces = pieces.Take(free).ToList();
        }
        var slots = Enumerable.Range(1, t.size - 1).ToList();
        Place(board, slots, pieces, types, rng, warnings, t.id);
        for (int i = 0; i < board.Count; i++) if (board[i] == null) board[i] = new TileState { type = t.filler };
        return board;
    }

    /// <summary>經過起點時重排：起點、錨定格、不參與重排的種類維持原位，其餘格子的種類重新分配位置。</summary>
    public static void Reshuffle(List<TileState> board, IDictionary<string, TileTypeRow> types, Random rng, List<string> warnings)
    {
        var slots = new List<int>();
        var pieces = new List<TileState>();
        for (int i = 0; i < board.Count; i++)
        {
            var tile = board[i];
            bool fixedTile = tile.type == Start || tile.anchored || !(types.TryGetValue(tile.type, out var tt) && tt.reshuffle);
            if (fixedTile) continue;
            slots.Add(i);
            pieces.Add(tile);
            board[i] = null;
        }
        // 未錨定的格子是「重新生成」：保留種類，事件綁定與造訪次數清空
        var typesToPlace = pieces.Select(p => p.type).ToList();
        Place(board, slots, typesToPlace, types, rng, warnings, "reshuffle");
        // Place 只放「有規則」的種類；其餘（含怪物）依序填回剩下的空位
        var leftovers = new Queue<string>(RemainingAfterPlace(typesToPlace, board, slots));
        foreach (var i in slots) if (board[i] == null) board[i] = new TileState { type = leftovers.Count > 0 ? leftovers.Dequeue() : "monster" };
    }

    // Place() 放完後，還沒被放上棋盤的種類（Place 會放全部 pieces；此函式用於重排時計算剩餘）
    static IEnumerable<string> RemainingAfterPlace(List<string> wanted, List<TileState> board, List<int> slots)
    {
        var placed = slots.Where(i => board[i] != null).Select(i => board[i].type).ToList();
        var rest = new List<string>(wanted);
        foreach (var p in placed) rest.Remove(p);
        return rest;
    }

    /// <summary>
    /// 把 pieces 放進 slots（board 上已有的格子視為固定，會參與間隔檢查）。
    /// 規則嚴格的種類先放；整輪失敗就重試，Attempts 次都失敗才忽略規則硬放。
    /// </summary>
    static void Place(List<TileState> board, List<int> slots, List<string> pieces, IDictionary<string, TileTypeRow> types,
                      Random rng, List<string> warnings, string label)
    {
        int size = board.Count;
        TileTypeRow Rule(string id) => types.TryGetValue(id, out var r) ? r : new TileTypeRow { id = id };
        var ordered = pieces.OrderByDescending(p => Rule(p).minGap).ThenByDescending(p => Rule(p).startBuffer).ToList();
        var original = board.Select(t => t).ToList();

        for (int attempt = 0; attempt < Attempts; attempt++)
        {
            for (int i = 0; i < size; i++) board[i] = original[i];
            bool ok = true;
            foreach (var type in ordered)
            {
                var rule = Rule(type);
                var cand = slots.Where(s => board[s] == null
                                         && Dist(s, 0, size) >= rule.startBuffer
                                         && (rule.minGap <= 0 || Enumerable.Range(0, size)
                                                .All(j => board[j] == null || board[j].type != type || Dist(s, j, size) >= rule.minGap)))
                                .ToList();
                if (cand.Count == 0) { ok = false; break; }
                board[cand[rng.Next(cand.Count)]] = new TileState { type = type };
            }
            if (ok) return;
        }

        warnings?.Add($"{label}：{Attempts} 次都無法同時滿足所有規則，已忽略規則放置（請檢查格數與 min_gap/start_buffer）");
        for (int i = 0; i < size; i++) board[i] = original[i];
        var free = slots.Where(s => board[s] == null).OrderBy(_ => rng.Next()).ToList();
        for (int k = 0; k < ordered.Count && k < free.Count; k++) board[free[k]] = new TileState { type = ordered[k] };
    }

    /// <summary>檢查棋盤是否符合規則（測試與除錯用）。回傳違規描述。</summary>
    public static List<string> Validate(List<TileState> board, IDictionary<string, TileTypeRow> types)
    {
        var errs = new List<string>();
        int size = board.Count;
        if (board[0].type != Start) errs.Add("第 0 格不是起點");
        for (int i = 0; i < size; i++)
        {
            if (!types.TryGetValue(board[i].type, out var r)) continue;
            if (i != 0 && r.startBuffer > 0 && Dist(i, 0, size) < r.startBuffer) errs.Add($"第 {i} 格 {r.id} 離起點太近");
            if (r.minGap > 0)
                for (int j = i + 1; j < size; j++)
                    if (board[j].type == r.id && Dist(i, j, size) < r.minGap) errs.Add($"第 {i}、{j} 格 {r.id} 間隔不足");
        }
        return errs;
    }
}
