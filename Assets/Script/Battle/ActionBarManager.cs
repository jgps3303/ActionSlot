using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ActionBarManager : MonoBehaviour
{
    public List<CardAction> ActionSlot;
    public CardAction finaleCard;
    public PlayerData p;

    public int MaxSlot;
    public int CurrentSlot;
    public int ExtraSlot;
    public int turnExtraSlot;
    /// <summary>回合開始時給的臨時行動槽（下回合行動槽、遺物）。和 turnExtraSlot 分開：按「清空行動槽」不會被清掉；出牌結算完才歸零。</summary>
    public int turnBonusSlot;
    public int TotalSlot => MaxSlot + ExtraSlot + turnExtraSlot + turnBonusSlot;
    /// <summary>出牌結算中（期間手牌不可再入槽）。</summary>
    public bool IsExecuting { get; private set; }
    /// <summary>正在指定目標的卡（非 null 時，其他卡與確認鈕都不可操作）。</summary>
    public CardAction TargetingCard { get; set; }
    public bool IsTargeting => TargetingCard != null;

    void Start()
    {
        p = FindAnyObjectByType<PlayerData>();
    }

    // 已用格數依行動槽內容即時計算（移出、換順序、減費效果、召喚物變化都會正確反映）
    void Update()
    {
        if (!IsExecuting) CurrentSlot = ComputeUsed();
    }

    int ComputeUsed()
    {
        int used = 0;
        foreach (var a in ActionSlot) if (a != null) used += GetCardCost(a.cardData);
        return used;
    }

    /// <summary>格數超支（例如移走/換掉帶「+臨時行動槽」前奏的第一張後）。超支時不能確認出牌。</summary>
    public bool IsOverBudget => ComputeUsed() > TotalSlot;

    /// <summary>依出牌順序累加佔用格數，這張卡是否落在上限之外（顯示紅字用）。</summary>
    public bool IsOverBudgetCard(CardAction card)
    {
        int sum = 0;
        foreach (var a in ActionSlot)
        {
            if (a == null) continue;
            sum += GetCardCost(a.cardData);
            if (a == card) return sum > TotalSlot;
        }
        return false;
    }

    /// <summary>移出行動槽（再點一次手牌、或在行動順序面板點擊）。</summary>
    public void RemoveFromSlot(CardAction card)
    {
        if (IsExecuting || card == null || !ActionSlot.Contains(card)) return;
        if (card.cardData.hasAppliedInitialEffect) card.ResetInitialEffect();
        ActionSlot.Remove(card);
        enemyTargetMap.Remove(card);
        summonTargetMap.Remove(card);
        card.resetCanvasGroup();
        finaleCard = ActionSlot.Count > 0 ? ActionSlot[ActionSlot.Count - 1] : null;
        RefreshFirstCardPrelude(null);
    }

    /// <summary>調整出牌順序（行動順序面板拖曳）。第一張換人時入槽型前奏跟著換。</summary>
    public void MoveInSlot(CardAction card, int newIndex)
    {
        if (IsExecuting || card == null || !ActionSlot.Remove(card)) return;
        newIndex = Mathf.Clamp(newIndex, 0, ActionSlot.Count);
        ActionSlot.Insert(newIndex, card);
        finaleCard = ActionSlot[ActionSlot.Count - 1];
        RefreshFirstCardPrelude(null);
    }

    /// <summary>
    /// 入槽型前奏（InitialEffect，如 +1臨時行動槽）只屬於「目前第一格」：
    /// 其他卡若之前套用過就撤銷，第一張若還沒套用就套用。
    /// </summary>
    void RefreshFirstCardPrelude(EnemyManager targetForNewCard)
    {
        for (int i = 1; i < ActionSlot.Count; i++)
            if (ActionSlot[i] != null && ActionSlot[i].cardData.hasAppliedInitialEffect) ActionSlot[i].ResetInitialEffect();
        if (ActionSlot.Count > 0 && ActionSlot[0] != null && !ActionSlot[0].cardData.hasAppliedInitialEffect)
            ActionSlot[0].cardData.InitialEffect(p, targetForNewCard ?? GetEnemyTarget(ActionSlot[0]));
        CurrentSlot = ComputeUsed();
    }
    private readonly Dictionary<CardAction, EnemyManager> enemyTargetMap = new();
    private readonly Dictionary<CardAction, SummonData> summonTargetMap = new();

    public void SetEnemyTarget(CardAction card, EnemyManager enemy)
    {
        enemyTargetMap[card] = enemy;
        summonTargetMap.Remove(card);
    }

    public void SetSummonTarget(CardAction card, SummonData summon)
    {
        summonTargetMap[card] = summon;
        enemyTargetMap.Remove(card);
    }

    public EnemyManager GetEnemyTarget(CardAction card)
        => enemyTargetMap.TryGetValue(card, out var enemy) ? enemy : null;

    public SummonData GetSummonTarget(CardAction card)
        => summonTargetMap.TryGetValue(card, out var summon) ? summon : null;

    public void reset()
    {
        foreach (CardAction action in ActionSlot)
        {
            action.resetCanvasGroup();
            action.ResetInitialEffect();
        }

        ActionSlot.Clear();
        CurrentSlot = 0;
        turnExtraSlot = 0;
        finaleCard = null;

        enemyTargetMap.Clear();
        summonTargetMap.Clear();
    }

    public void action()
    {
        StartCoroutine(ExecuteActionsSequentially());
    }

    public IEnumerator ExecuteActionsSequentially()
    {
        IsExecuting = true;
        var pec = p != null ? p.GetComponent<EffectController>() : null;

        for (int i = 0; i < ActionSlot.Count; i++)
        {
            CardAction action = ActionSlot[i];
            int position = i;
            // 前奏＝行動槽第一格、終曲＝最後一格（依實際位置，不看點擊順序）
            action.cardData.ApplyPositionEffect(p, position == 0, position);
            action.cardData.isFinale = position == ActionSlot.Count - 1;
            if (pec != null && pec.Has(EffectController.EffectId.Forge))
            {
                // 鍛造：「在本場戰鬥中升級」→ 正式升級這張卡的資料。
                // 牌組每場戰鬥開始時由 DeckManager 重建，所以效果正好持續到本場戰鬥結束。
                // （之後若做「跨戰鬥的冒險牌組」，戰鬥開始時要複製卡牌資料，否則會變成永久升級）
                if (!action.cardData.upgraded && !action.cardData.tempUpgraded)
                {
                    action.cardData.Upgrade();
                    pec.AdjustFirstValue(EffectController.EffectId.Forge, -1);
                }
            }
            EnemyManager e = GetEnemyTarget(action);
            SummonData s = GetSummonTarget(action);
            yield return StartCoroutine(action.PlayCard(p, e, s));
            while (BattleHUD.IsPicking) yield return null;   // 卡牌要玩家選一張牌（回溯、水銀鏡）：選完才結算下一張
            BattleRelics.Fire("card_played");
            Alchemy.OnCardPlayed(action.cardData);   // 鍊金術士：打出後獲得素材
            action.cardData.isPrelude = false;
            action.cardData.isFinale = false;
        }
        ActionSlot.Clear();
        CurrentSlot = 0;
        turnExtraSlot = 0;
        turnBonusSlot = 0;
        finaleCard = null;
        enemyTargetMap.Clear();
        summonTargetMap.Clear();
        IsExecuting = false;
    }

    /// <summary>
    /// 入槽。放在第一格的卡立即觸發「入槽型前奏」（InitialEffect，如 +1臨時行動槽，
    /// 必須入槽當下生效才能多放牌）；其餘前奏在出牌時依 isPrelude 結算。
    /// </summary>
    public void AddToActionSlot(CardAction action, EnemyManager target = null)
    {
        ActionSlot.Add(action);
        finaleCard = action;
        action.resetCanvasGroup();   // 入槽後仍可點擊（再點一次＝取消）
        RefreshFirstCardPrelude(ActionSlot.Count == 1 ? target : null);
    }

    public bool IsFinale(CardAction action)
    {
        return action != null && action == finaleCard;
    }

    public int GetCardCost(CardData card)
    {
        if (card == null) return 0;

        int reduce = 0;
        var ec = p != null ? p.GetComponent<EffectController>() : null;
        if (ec != null)
            reduce = Mathf.RoundToInt(ec.Total(EffectController.EffectId.CostDown));

        if (card.cardName == "TidalSlash")
        {
            // 場上沒有碧水鬥士時佔用格數 -1（原本誤寫成檢查碧水守衛）
            bool hasFighter = false;
            if (p != null && p.summons != null)
            {
                for (int i = 0; i < p.summons.Count; i++)
                {
                    var s = p.summons[i];
                    if (s == null) continue;
                    if (s.GetComponent<WaterFighter>() != null)
                    {
                        hasFighter = true;
                        break;
                    }
                }
            }
            if (!hasFighter) reduce += 1;
        }
        // 遺物 free_first：每回合行動槽的前 N 張佔用格數為 0（免費優先於一切格數變動）。
        // 還在手牌的卡：以「現在放進去會排第幾張」判斷，手牌上顯示的格數就是放進去後的格數。
        int free = Relics.Stat("free_first");
        if (free > 0)
        {
            int idx = ActionSlot.FindIndex(a => a != null && a.cardData == card);
            if ((idx >= 0 ? idx : ActionSlot.Count) < free) return 0;
        }
        int real = card.cost - reduce - card.costMod + Relics.Stat("card_cost");   // 遺物 card_cost：所有卡佔用格數 ±N
        if (real < 0) real = 0;
        return real;
    }
}
