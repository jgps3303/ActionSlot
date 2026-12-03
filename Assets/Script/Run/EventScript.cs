using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEngine;

/// <summary>
/// 事件腳本（一事件一檔：Assets/Resources/Events/&lt;id&gt;.txt）。格式說明見 Assets/Resources/Events/README.md。
/// 其他語言：EventsLoc/&lt;語言&gt;/&lt;id&gt;.txt（不能放在 Events 底下，LoadAll 會連子資料夾一起讀）（整份複製後翻譯；沒有就顯示原文）。
/// </summary>
public class EventDef
{
    public string id, title, image;
    public List<int> acts = new List<int>();   // 空＝每一大關
    public float weight = 10;
    public bool once;                          // 一局只出現一次
    public bool random = true;                 // false＝不進隨機池（只能由 anchor(...) 指定，例如故地重遊的後續）
    public Dictionary<string, EventStage> stages = new Dictionary<string, EventStage>();
    public List<string> errors = new List<string>();
}

public class EventStage
{
    public string id, text = "";
    public List<EventOption> options = new List<EventOption>();
}

public class EventOption
{
    public string text, require = "", run = "", chance = "", success = "", fail = "", go = "", failGo = "";
    public int line;
}

public static class EventDB
{
    static Dictionary<string, EventDef> events;
    static string loadedLang;

    public static readonly string[] HeaderKeys = { "event", "title", "image", "acts", "weight", "once", "random" };
    public static readonly string[] OptionKeys = { "require", "do", "chance", "success", "fail", "goto", "failgoto" };

    public static IEnumerable<EventDef> All { get { Load(); return events.Values; } }

    public static EventDef Get(string id) { Load(); return id != null && events.TryGetValue(id, out var e) ? e : null; }

    static void Load()
    {
        if (events != null && loadedLang == Loc.Language) return;
        loadedLang = Loc.Language;
        events = new Dictionary<string, EventDef>();
        foreach (var ta in Resources.LoadAll<TextAsset>("Events"))
        {
            if (ta.name.Equals("README", StringComparison.OrdinalIgnoreCase)) continue;
            string text = ta.text;
            if (loadedLang != Loc.Default)
            {
                var tr = Resources.Load<TextAsset>($"EventsLoc/{loadedLang}/{ta.name}");
                if (tr != null) text = tr.text;
            }
            var def = Parse(text);
            if (def.id != null && def.id != ta.name) def.errors.Add($"event: {def.id} 和檔名 {ta.name} 不一致");
            def.id = ta.name;
            foreach (var e in def.errors) Debug.LogWarning($"[Event {ta.name}] {e}");
            events[def.id] = def;
        }
    }

    /// <summary>從隨機池抽一個（符合大關、once 沒出現過、random 不為 no）。</summary>
    public static EventDef Pick(RunState S, System.Random rng)
    {
        var pool = All.Where(e => e.random && (e.acts.Count == 0 || e.acts.Contains(S.act)) && !(e.once && S.seenEvents.Contains(e.id))).ToList();
        if (pool.Count == 0) return null;
        // 避免連續遇到同一個
        if (pool.Count > 1 && S.seenEvents.Count > 0) pool.RemoveAll(e => e.id == S.seenEvents[S.seenEvents.Count - 1]);
        float total = pool.Sum(e => e.weight), roll = (float)rng.NextDouble() * total;
        foreach (var e in pool) { roll -= e.weight; if (roll <= 0) return e; }
        return pool[pool.Count - 1];
    }

    // ---------- 解析 ----------
    static readonly Regex KeyLine = new Regex(@"^([a-z]+)\s*:\s*(.*)$");

    public static EventDef Parse(string text)
    {
        var def = new EventDef();
        EventStage stage = null;
        EventOption opt = null;
        var lines = text.Replace("\r\n", "\n").Split('\n');
        for (int n = 0; n < lines.Length; n++)
        {
            string raw = lines[n], line = raw.Trim();
            if (line.StartsWith("#") || line.StartsWith("//")) continue;
            if (line.StartsWith("=="))
            {
                stage = new EventStage { id = line.Substring(2).Trim() };
                if (def.stages.ContainsKey(stage.id)) def.errors.Add($"第 {n + 1} 行：階段「{stage.id}」重複");
                def.stages[stage.id] = stage;
                opt = null;
                continue;
            }
            if (stage == null)
            {
                // 檔頭
                if (line == "") continue;
                var m = KeyLine.Match(line);
                if (!m.Success || !HeaderKeys.Contains(m.Groups[1].Value)) { def.errors.Add($"第 {n + 1} 行：無法辨識的檔頭「{line}」"); continue; }
                string v = StripComment(m.Groups[2].Value);
                switch (m.Groups[1].Value)
                {
                    case "event": def.id = v; break;
                    case "title": def.title = v; break;
                    case "image": def.image = v; break;
                    case "acts": foreach (var a in v.Split(',')) if (int.TryParse(a.Trim(), out int x)) def.acts.Add(x); break;
                    case "weight": float.TryParse(v, out def.weight); break;
                    case "once": def.once = Yes(v); break;
                    case "random": def.random = Yes(v); break;
                }
                continue;
            }
            if (line.StartsWith("*"))
            {
                opt = new EventOption { text = line.Substring(1).Trim(), line = n + 1 };
                stage.options.Add(opt);
                continue;
            }
            if (opt == null)
            {
                // 階段描述（空行保留為分段）
                stage.text = stage.text == "" ? line : stage.text + "\n" + line;
                continue;
            }
            if (line == "") continue;
            if (line == "end") { opt.go = "end"; continue; }
            var km = KeyLine.Match(line);
            if (!km.Success || !OptionKeys.Contains(km.Groups[1].Value)) { def.errors.Add($"第 {n + 1} 行：選項裡無法辨識「{line}」"); continue; }
            string val = StripComment(km.Groups[2].Value);
            switch (km.Groups[1].Value)
            {
                case "require": opt.require = val; break;
                case "do": opt.run = Join(opt.run, val); break;
                case "chance": opt.chance = val; break;
                case "success": opt.success = Join(opt.success, val); break;
                case "fail": opt.fail = Join(opt.fail, val); break;
                case "goto": opt.go = val; break;
                case "failgoto": opt.failGo = val; break;
            }
        }
        foreach (var st in def.stages.Values) st.text = st.text.Trim('\n');
        if (!def.stages.ContainsKey("start")) def.errors.Add("缺少 == start 階段");
        foreach (var st in def.stages.Values)
            foreach (var o in st.options)
                foreach (var g in new[] { o.go, o.failGo })
                    if (g != "" && g != "end" && !def.stages.ContainsKey(g)) def.errors.Add($"第 {o.line} 行：goto 的階段「{g}」不存在");
        return def;
    }

    /// <summary>行尾註解：「  # 說明」（# 前要有空白）。</summary>
    static string StripComment(string v) => Regex.Replace(v, @"\s+#.*$", "").Trim();

    static bool Yes(string v) => v == "yes" || v == "true" || v == "1" || v == "是";
    static string Join(string a, string b) => a == "" ? b : a + "; " + b;

    // ---------- 「第幾次」取值：a|b|c ----------
    static readonly Regex ListToken = new Regex(@"[+-]?\d+(?:~\d+)?%?(?:\|[+-]?\d+(?:~\d+)?%?)+");

    /// <summary>把 3|4|5 換成第 tries 次的值（超出列表用最後一個）。</summary>
    public static string ByTry(string s, int tries) =>
        string.IsNullOrEmpty(s) ? s : ListToken.Replace(s, m => { var p = m.Value.Split('|'); return p[Mathf.Min(tries, p.Length - 1)]; });

    /// <summary>選項文字：{3|4|5} 依次數取值；{chance} ＝本次成功率。</summary>
    public static string OptionText(EventOption o, int tries)
    {
        string t = o.text.Replace("{chance}", ByTry(o.chance, tries));
        return Regex.Replace(t, @"\{([^{}]*\|[^{}]*)\}", m => ByTry(m.Groups[1].Value, tries));
    }

    // ---------- 條件 ----------
    static readonly Regex Cond = new Regex(@"^(money|hp|maxhp|lap|visits|act)\s*(>=|<=|==|!=|>|<)\s*(-?\d+)$");
    static readonly Regex HasCond = new Regex(@"^(!?)has\(\s*([A-Za-z0-9_]+)\s*\)$");

    /// <summary>require：money &gt;= 30; hp &gt; 10; has(Fireball); !has(Fireball)；全部成立才可選。</summary>
    public static bool Check(string require, RunState S, TileState tile, List<string> errors = null)
    {
        foreach (var part in RunCommands.SplitTop(require ?? "", ';'))
        {
            var h = HasCond.Match(part);
            if (h.Success)
            {
                bool has = S != null && S.deck.Any(c => c.id == h.Groups[2].Value);
                if (has == (h.Groups[1].Value == "!")) return false;
                continue;
            }
            var m = Cond.Match(part);
            if (!m.Success) { errors?.Add($"條件「{part}」看不懂"); continue; }
            if (S == null) continue;
            int left = m.Groups[1].Value switch
            {
                "money" => S.gold, "hp" => S.hp, "maxhp" => S.maxHp, "lap" => S.lap, "act" => S.act,
                _ => tile != null ? tile.visits : 0,
            };
            int right = int.Parse(m.Groups[3].Value);
            bool ok = m.Groups[2].Value switch
            {
                ">=" => left >= right, "<=" => left <= right, ">" => left > right, "<" => left < right,
                "==" => left == right, _ => left != right,
            };
            if (!ok) return false;
        }
        return true;
    }
}

/// <summary>事件選項的顯示資料。</summary>
public struct EventChoice { public string text; public bool enabled; }

/// <summary>執行一個事件（地圖場景呼叫）。</summary>
public static class EventRunner
{
    /// <summary>結果：給玩家的訊息、是否要開戰（battle(...) 指令）。</summary>
    public class Result { public List<string> notes = new List<string>(); public string battle; }

    public static IEnumerator Run(EventDef ev, RunState S, TileState tile, RunChoiceUI ui, Result result)
    {
        if (!S.seenEvents.Contains(ev.id)) S.seenEvents.Add(ev.id);
        var tries = new Dictionary<EventOption, int>();
        string stageId = "start", lastNotes = "";
        int guard = 0;
        while (stageId != "end" && ev.stages.TryGetValue(stageId, out var stage) && guard++ < 200)
        {
            var choices = new List<EventChoice>();
            foreach (var o in stage.options)
            {
                tries.TryGetValue(o, out int t);
                choices.Add(new EventChoice { text = EventDB.OptionText(o, t), enabled = EventDB.Check(o.require, S, tile) });
            }
            bool fallback = !choices.Any(c => c.enabled);
            if (fallback) choices.Add(new EventChoice { text = Loc.Get("event.leave", "離開"), enabled = true });

            int pick = -1;
            yield return ui.ShowEvent(ev.title ?? ev.id, ev.image, stage.text, lastNotes, choices, x => pick = x);
            if (fallback && pick == choices.Count - 1) break;
            if (pick < 0 || pick >= stage.options.Count) break;

            var opt = stage.options[pick];
            tries.TryGetValue(opt, out int n);
            tries[opt] = n + 1;

            var ctx = new CommandContext { S = S, rng = S.NextRng(), ui = ui, tile = tile, eventId = ev.id };
            yield return RunCommands.Run(EventDB.ByTry(opt.run, n), ctx);
            if (ctx.cancelled) { lastNotes = string.Join("、", ctx.notes); continue; }   // 取消選擇（例如鍛造按返回）→ 留在本階段

            string next = opt.go == "" ? "end" : opt.go, verdict = null;
            if (!S.gameOver && opt.chance != "")
            {
                int p = RunCommands.Value(EventDB.ByTry(opt.chance, n), ctx.rng);
                bool ok = ctx.rng.Next(100) < p;
                yield return RunCommands.Run(EventDB.ByTry(ok ? opt.success : opt.fail, n), ctx);
                verdict = ok ? Loc.Get("event.success", "成功！") : Loc.Get("event.fail", "失敗……");
                if (!ok) next = opt.failGo == "" ? stageId : opt.failGo;   // 失敗預設留在本階段（可再試）
            }
            else if (!S.gameOver && opt.success != "")
                yield return RunCommands.Run(EventDB.ByTry(opt.success, n), ctx);

            result.notes.AddRange(ctx.notes);
            lastNotes = (verdict != null ? verdict + "　" : "") + string.Join("、", ctx.notes);
            if (ctx.battle != null) { result.battle = ctx.battle; break; }
            if (S.gameOver) break;
            stageId = next;
        }
    }
}
