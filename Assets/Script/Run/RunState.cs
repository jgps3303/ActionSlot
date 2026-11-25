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
    public List<string> relics = new List<string>();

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
