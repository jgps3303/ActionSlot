using System.Linq;
using System;
using System.Collections.Generic;

/// <summary>牌組裡的一張卡（冒險層級：只記卡名與是否永久升級）。</summary>
[Serializable]
public class CardSave
{
    public string id;
    public bool upgraded;
}

/// <summary>
/// 一局冒險的狀態（跨場景保留）。戰鬥開始時由這裡「複製」出戰鬥用的牌組、帶入 HP 與骰子；
/// 戰鬥結束再把結果寫回（HP 等）。存讀檔（M6）直接序列化這個類別。
/// </summary>
[Serializable]
public class RunState
{
    public int seed;
    public int rngCounter;

    public int act = 1;
    public int rollsLeft;
    public int boardPos;

    public int maxHp = 50;
    public int hp = 50;
    public int gold;

    public List<CardSave> deck = new List<CardSave>();
    /// <summary>骰子（地圖與戰鬥共用同一顆）。戰鬥時 DiceManager 直接使用這份清單，骰面強化會保留。</summary>
    public List<DiceManager.DiceFace> dice = new List<DiceManager.DiceFace>();
    public List<RelicState> relics = new List<RelicState>();
    public CardClass character = CardClass.BARD;   // 角色（NewRun 依起始牌組決定）
    public List<string> seenEvents = new List<string>();   // 出現過的事件（once、避免連續重複）
    public int shopRemovals;                               // 在商店移除過幾次（移除價格遞增）

    // 棋盤（M2）
    public string boardTemplate;
    public string templateOverride;   // 有值＝每一大關都用這個模板（測試冒險：test＝全事件＋商店）
    public List<TileState> board = new List<TileState>();
    public int lap;
    /// <summary>已擲出、尚未選擇的 3 顆骰點數（存起來避免重新整理畫面就能重擲）。</summary>
    public List<int> pendingRoll;
    /// <summary>pendingRoll 每顆對應的骰面索引（判斷有沒有附魔）。</summary>
    public List<int> pendingRollFaces;

    /// <summary>地圖擲骰：擲幾顆、最少/最多使用幾顆（遺物/事件可改）。</summary>
    public int mapDiceRolled = 3;
    public int mapUseMin = 2;
    public int mapUseMax = 3;

    /// <summary>開始一個大關：依模板生成棋盤、回到起點、補滿擲骰次數。</summary>
    public void StartAct()
    {
        var t = (string.IsNullOrEmpty(templateOverride) ? null : GameData.TemplateById(templateOverride)) ?? GameData.Template(act);
        if (t == null) { UnityEngine.Debug.LogError("[RunState] BoardTemplates.csv 沒有任何模板"); return; }
        var warnings = new List<string>();
        board = BoardGenerator.Generate(t, GameData.TileTypes, NextRng(), warnings);
        foreach (var w in warnings) UnityEngine.Debug.LogWarning("[Board] " + w);
        boardTemplate = t.id;
        boardPos = 0;
        rollsLeft = t.rolls;
        lap = 0;
        pendingRoll = null;
    }

    /// <summary>經過起點：未錨定的格子重排。</summary>
    public void ReshuffleBoard()
    {
        var warnings = new List<string>();
        var t = GameData.TemplateById(boardTemplate);
        BoardGenerator.Reshuffle(board, GameData.TileTypes, NextRng(), warnings, t != null ? t.filler : "monster");
        foreach (var w in warnings) UnityEngine.Debug.LogWarning("[Board] " + w);
    }

    // 進行中的戰鬥
    public string pendingEncounter;
    public string pendingTier;

    // 結果
    public bool gameOver;
    public string lastMessage;

    /// <summary>開新冒險：初始牌組來自 Decks.csv 的 starter。</summary>
    public static RunState NewRun(int seed, string deckId = "starter")
    {
        var s = new RunState { seed = seed };
        foreach (var (card, count) in GameData.Deck(deckId))
            for (int i = 0; i < count; i++) s.deck.Add(new CardSave { id = card });
        foreach (DiceManager.FaceName f in Enum.GetValues(typeof(DiceManager.FaceName)))
            s.dice.Add(new DiceManager.DiceFace { faceName = f, point = 1 });
        // 角色＝起始牌組裡最多的職業（獎勵、商店只出這個角色的卡）
        var classes = s.deck.Select(c => CardFactory.CreateCard(c.id)).Where(d => d != null).GroupBy(d => d.cardClass).OrderByDescending(g => g.Count()).ToList();
        if (classes.Count > 0) s.character = classes[0].Key;
        s.StartAct();
        return s;
    }

    /// <summary>
    /// 戰鬥用牌組：每張都是**新建**的卡牌資料（永久升級的再升級一次）。
    /// 戰鬥中的「本場戰鬥升級」（鍛造）只改到這些複本，不會寫回冒險牌組。
    /// </summary>
    public List<CardData> BuildBattleDeck()
    {
        var list = new List<CardData>();
        foreach (var c in deck)
        {
            var data = CardFactory.CreateCard(c.id);
            if (data == null) { UnityEngine.Debug.LogError($"[RunState] 牌組裡的卡「{c.id}」不存在"); continue; }
            if (c.upgraded) data.Upgrade();
            list.Add(data);
        }
        return list;
    }

    /// <summary>可重現的亂數（同一種子＋同樣操作順序＝同樣結果）。</summary>
    public Random NextRng() => new Random(unchecked(seed * 7919 + rngCounter++));
}
