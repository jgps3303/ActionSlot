using System.Linq;
using UnityEngine;
using Id = EffectController.EffectId;

/// <summary>
/// 鍊金術士能力卡的觸發點（能力卡本身只在玩家身上上一個 EffectId，數值＝效果強度）。
/// 呼叫端：PlayerData.OnTurnStart / OnTurnEnd、Alchemy.AddMaterial / Transmute、Health.TakeDamage。
/// </summary>
public static class AlchemyPowers
{
    /// <summary>活體金屬的門檻（取所有打出的活體金屬中最低的；升級版門檻較低）。每場戰鬥重設。</summary>
    public static int LivingMetalThreshold { get; private set; } = int.MaxValue;
    public static void SetLivingMetalThreshold(int t) { LivingMetalThreshold = Mathf.Min(LivingMetalThreshold, t); }

    public static void ResetBattle() { LivingMetalThreshold = int.MaxValue; }

    static int V(PlayerData p, Id id) => p != null && p.effects != null ? Mathf.RoundToInt(p.effects.Total(id)) : 0;

    /// <summary>玩家回合開始（抽牌、擲骰之前）：水銀之流、煉成陣。</summary>
    public static void OnTurnStart(PlayerData p)
    {
        Alchemy.BeginPlayerTurn();
        for (int i = V(p, Id.MercuryFlow); i > 0; i--) Alchemy.AddMaterial(new AlchemyMaterial { element = "C" });
        for (int i = V(p, Id.MercuryFlowPlus); i > 0; i--) Alchemy.AddMaterial(Alchemy.ParseMaterial("C+Active"));
        if (V(p, Id.TransmuteCircle) > 0 && Alchemy.IsFull) BattleHUD.Toast(Alchemy.Transmute(p));
    }

    /// <summary>玩家回合結束：活體金屬。</summary>
    public static void OnTurnEnd(PlayerData p)
    {
        int n = V(p, Id.LivingMetal);
        if (n > 0 && p.health != null && p.health.Guard >= LivingMetalThreshold)
            for (int i = 0; i < n; i++) Alchemy.AddMaterial(Alchemy.ParseMaterial("B+Active"));
    }

    /// <summary>獲得元素時：硫磺之心、秘銀之心。</summary>
    public static void OnElementAdded(AlchemyMaterial m, PlayerData p)
    {
        if (p == null || m == null) return;
        if (m.element == "A")
        {
            int dmg = V(p, Id.SulfurHeart);
            if (dmg > 0)
            {
                var enemies = Unit.All.Where(u => u != null && !u.IsDead && u.CompareTag("Enemy")).ToList();
                if (enemies.Count > 0) enemies[Random.Range(0, enemies.Count)].health.TakeDamage(dmg, p.gameObject);
            }
        }
        else if (m.element == "B")
        {
            int guard = V(p, Id.MithrilHeart);
            if (guard > 0) p.GainGuard(guard);
        }
    }

    /// <summary>每次練成之後：配方書／永動機（每回合第一次）、熔爐、賢者之時、真理之門。</summary>
    public static void OnTransmuted(PlayerData p, bool firstThisTurn)
    {
        if (p == null) return;
        if (firstThisTurn)
        {
            int draw = V(p, Id.Formula);
            if (draw > 0) BattleCommands.Run($"draw({draw})", p);
            int slot = V(p, Id.PerpetualMotion);
            if (slot > 0) p.effects.Apply(Id.NextTurnSlot, slot);
        }
        int furnace = V(p, Id.Furnace);
        if (furnace > 0) BattleCommands.Run($"damage_all({furnace})", p);
        int hour = V(p, Id.AlchemistsHour);
        if (hour > 0) BattleCommands.Run($"advance({hour})", p);
        for (int i = V(p, Id.GateOfTruth); i > 0; i--) Alchemy.AddMaterial(new AlchemyMaterial { element = Alchemy.RandomElement });
    }

    /// <summary>攻擊被格擋值完全擋下（Health.TakeDamage）：銀之庇護。</summary>
    public static void OnFullyBlocked(Health h)
    {
        if (h == null || !h.TryGetComponent<PlayerData>(out var p)) return;
        for (int i = V(p, Id.SilverWard); i > 0; i--) Alchemy.AddMaterial(new AlchemyMaterial { element = "B" });
    }
}
