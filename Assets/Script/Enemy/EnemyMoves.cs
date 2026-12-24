using System.Collections.Generic;
using System.Linq;

/// <summary>
/// 敵人招式表（Resources/Data/EnemyMoves.csv）：enemy, move, script, weight, cond, limit, repeat。
/// - script：招式效果（EnemyCommands 的指令，例：attack(6); guard(4)）
/// - cond：觸發條件（空白＝一般招式，依 weight 隨機）。有條件的招式**優先**，依表格順序找第一個成立的：
///     start（本場第一次行動）、after(招式)（上一招是它）、hp_below(n)（自身 HP ≤ n%）、
///     alone（場上沒有其他敵人）、allies_below(n)（其他敵人少於 n 隻）、every(n)（第 n、2n…次行動）；可用 &amp; 串接。
/// - limit：本場最多用幾次（空白＝不限）；repeat：一般招式最多連續用幾次（空白＝2）。
/// 招式名稱在 Text.csv：enemy.&lt;敵人&gt;.move.&lt;招式&gt;。
/// </summary>
public static class EnemyMoves
{
    public class Move
    {
        public string enemy, id, script, cond;
        public int weight, limit, repeat;
        public bool IsTrigger => !string.IsNullOrWhiteSpace(cond);
        public string DisplayName => Loc.Get($"enemy.{enemy}.move.{id}", id);
    }

    public static readonly string[] Conditions = { "start", "after", "hp_below", "alone", "allies_below", "every" };
    /// <summary>敵人回合之間也可能變成立的條件（ScriptedAI 會隨時改意圖）。</summary>
    public static readonly string[] Reactive = { "hp_below", "alone", "allies_below" };

    static Dictionary<string, List<Move>> byEnemy;

    public static List<Move> Of(string enemy)
    {
        Load();
        return enemy != null && byEnemy.TryGetValue(enemy, out var l) ? l : new List<Move>();
    }

    static void Load()
    {
        if (byEnemy != null) return;
        byEnemy = new Dictionary<string, List<Move>>();
        foreach (var r in GameData.Rows("EnemyMoves"))
        {
            string G(string k) => r.TryGetValue(k, out var v) ? v : "";
            int I(string k, int fallback) => int.TryParse(G(k), out int x) ? x : fallback;
            var m = new Move
            {
                enemy = G("enemy"), id = G("move"), script = G("script"), cond = G("cond"),
                weight = I("weight", 0), limit = I("limit", 0), repeat = I("repeat", 2),
            };
            if (!byEnemy.TryGetValue(m.enemy, out var list)) byEnemy[m.enemy] = list = new List<Move>();
            list.Add(m);
        }
    }

    /// <summary>條件拆成一個個（name, args）。</summary>
    public static List<RunCommands.Command> ParseCond(string cond) =>
        string.IsNullOrWhiteSpace(cond) ? new List<RunCommands.Command>()
            : cond.Split('&').SelectMany(part => RunCommands.Parse(part.Trim())).ToList();

    public static bool IsReactive(Move m) => m.IsTrigger && ParseCond(m.cond).Any(c => Reactive.Contains(c.name));
}
