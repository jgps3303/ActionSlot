using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 冒險流程管理（跨場景存在）：持有 RunState，負責 地圖 ↔ 戰鬥 的切換與戰鬥結果回寫。
/// 沒有進行中的冒險時（直接開戰鬥場景測試），戰鬥沿用場景內的測試設定。
/// </summary>
public class RunManager : MonoBehaviour
{
    public const string MapScene = "Map";
    public const string BattleScene = "SampleScene";

    public static RunManager Instance { get; private set; }
    public RunState State { get; private set; }

    /// <summary>有進行中的冒險（戰鬥場景據此決定用冒險資料還是測試設定）。</summary>
    public static bool Active => Instance != null && Instance.State != null;

    public static RunManager Ensure()
    {
        if (Instance != null) return Instance;
        var go = new GameObject("RunManager");
        DontDestroyOnLoad(go);
        Instance = go.AddComponent<RunManager>();
        return Instance;
    }

    /// <param name="deckId">Decks.csv 的牌組（starter＝正式初始牌組、test＝測試牌組）</param>
    public void NewRun(int? seed = null, string deckId = "starter")
    {
        State = RunState.NewRun(seed ?? System.Environment.TickCount, deckId);
        if (deckId == "test")
        {
            // 測試棋盤：全部事件＋商店（BoardTemplates.csv 的 test），方便看跑完一圈的輪換
            State.templateOverride = "test";
            State.StartAct();
            // 測試用骰面附魔（正式內容由 M4 事件提供）：上＝2 點＋地圖附魔加金錢；下＝戰鬥附魔力量
            State.dice[0].point = 2;
            State.dice[0].enchants.Add(new DiceManager.enchant { scope = DiceManager.EnchantScope.Map, mapCommand = "money(10)" });
            State.dice[1].enchants.Add(new DiceManager.enchant
            {
                scope = DiceManager.EnchantScope.Battle, effectId = EffectController.EffectId.Strength, value = 1, duration = 1,
            });
        }
        State.lastMessage = Loc.Get("run.start", "冒險開始");
    }

    /// <summary>進入戰鬥：依大關與強度抽遭遇，切到戰鬥場景。</summary>
    public void StartBattle(string tier)
    {
        if (State == null || State.gameOver) return;
        // 也可以直接給遭遇 id（事件的 battle(遭遇id)）
        var fixedEnc = GameData.Encounter(tier);
        if (fixedEnc != null) tier = fixedEnc.tier;
        var enc = fixedEnc ?? GameData.PickEncounter(State.act, tier, State.NextRng(), State.pendingEncounter);
        if (enc == null) return;
        State.pendingEncounter = enc.id;
        State.pendingTier = tier;
        SceneFader.Load(BattleScene);   // 淡出淡入遮住切場景的停頓
    }

    /// <summary>戰鬥結束（TimeLineManager 呼叫）：寫回 HP，回地圖；輸了＝冒險結束，打贏王＝下一大關。</summary>
    public void OnBattleEnd(bool victory, int playerHp, string rewardNote = null)
    {
        if (State == null) return;
        State.hp = Mathf.Max(0, playerHp);
        if (!victory)
        {
            State.gameOver = true;
            State.lastMessage = Loc.Get("run.defeat", "戰敗……冒險結束");
        }
        else if (State.pendingTier == "boss")
        {
            State.act++;
            State.StartAct();   // 新大關：新棋盤、擲骰次數補滿
            State.lastMessage = Loc.Format("run.actClear", "擊敗頭目！進入第 {n} 大關", ("n", State.act));
        }
        else
        {
            State.lastMessage = Loc.Get("run.victory", "戰鬥勝利");
        }
        if (victory && !string.IsNullOrEmpty(rewardNote)) State.lastMessage += "　" + rewardNote;
        State.pendingTier = null;
        SceneFader.Load(MapScene);
    }
}
