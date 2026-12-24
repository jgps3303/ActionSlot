using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>
/// 效果（buff/debuff）容器。每種效果的「疊加方式、衰減時機」由 EffectDefs 統一定義，
/// 呼叫端只需要說「給幾層、幾回合」。
///
/// 回合規則（2026-11-14 定案）：
/// - 「N回合」以擁有者自己的回合計，在衰減時機扣 1；沒有「當回合施加不扣」的保護。
///   → 自己回合給自己 1 回合 = 本回合結束消失；給別人 1 回合 = 影響對方下一次行動。
/// - 速度類在擁有者「回合開始」扣（作用期間是等待下一回合的那段路）。
/// </summary>
public class EffectController : MonoBehaviour
{
    public enum EffectId
    {
        // --- 基礎屬性/增益減益 ---
        Speed,
        Strength,
        Weak,
        Fragile,
        ArmorBreak,
        WeakPoint,
        Burn,
        Ignite,
        ActionSlot,        // 行動槽增加
        PrimaryColor,      // 回合抽隨機
        MasterOfBow,       // 回合加射擊
        FireArmor,         // 受傷給攻擊者灼傷
        Forge,             // 打出的下X張卡upgrade
        CostDown,          // 佔用格數-
        PlayingWater,      // 召喚物行動後我方全體臨時力量
        SandCastle,        // 召喚物行動後我方全體格擋值
        Reborn,            // 歸來
        RiskingLife,       // 遺言觸發+次數
        SongPreparing,     // 下回合：抽演奏
        NextTurnSlot,      // 下回合：行動槽
        NextTurnStrength,  // 下回合：臨時力量
        MithrilArmor,      // 秘銀鎧甲：回合開始獲得格擋值
        // --- 鍊金術士能力卡（AlchemyPowers.cs 讀取） ---
        Formula,           // 配方書：每回合第一次練成後抽牌
        TransmuteCircle,   // 煉成陣：回合開始素材槽滿則練成
        GateOfTruth,       // 真理之門：練成後獲得隨機元素
        Crucible,          // 坩堝：素材槽 +N 格
        Furnace,           // 熔爐：練成後對所有敵人造成傷害
        Goggles,           // 護目鏡：不穩定不再自損
        SulfurHeart,       // 硫磺之心：獲得硫磺時對隨機敵人造成傷害
        Thorns,            // 反射鏡：直到下次行動前，受到攻擊時反傷
        SilverWard,        // 銀之庇護：攻擊被格擋值完全擋下時獲得秘銀
        Adamant,           // 精金：獲得格擋值時額外獲得
        MithrilHeart,      // 秘銀之心：獲得秘銀時獲得格擋值
        LivingMetal,       // 活體金屬：回合結束格擋值夠高則獲得秘銀（活性）
        MercuryFlow,       // 水銀之流：回合開始獲得辰砂
        MercuryFlowPlus,   // 水銀之流+：回合開始獲得辰砂（活性）
        AlchemistsHour,    // 賢者之時：練成後自身提前
        PerpetualMotion,   // 永動機：每回合第一次練成後，下回合行動槽
    }

    [System.Serializable]
    public class EffectInstance
    {
        public float value;
        public int duration;   // <0 = 永久
    }

    private readonly Dictionary<EffectId, List<EffectInstance>> _effects = new();

    /// <summary>
    /// 套用效果。stack 參數保留相容，實際疊加方式以 EffectDefs 為準。
    /// 持續型（虛弱/易傷/破甲）：有就生效，再給只延長回合；其餘：各筆數值相加、各自倒數。
    /// </summary>
    public void Apply(EffectId id, float value, int duration = -1, BuffStackType stack = BuffStackType.StackValue)
    {
        var def = EffectDefs.Get(id);
        if (def.decay == EffectDecay.Never) duration = -1;

        if (!_effects.TryGetValue(id, out var list))
        {
            list = new List<EffectInstance>();
            _effects[id] = list;
        }

        if (def.kind == EffectKind.Duration)
        {
            if (list.Count > 0)
            {
                var inst = list[0];
                if (inst.duration >= 0)
                    inst.duration = duration < 0 ? -1 : inst.duration + duration;
            }
            else
            {
                list.Add(new EffectInstance { value = 1, duration = duration });
            }
            return;
        }

        if (Mathf.Approximately(value, 0f)) return;
        list.Add(new EffectInstance { value = value, duration = duration });
    }

    /// <summary>目前身上有的效果（顯示用）。</summary>
    public List<EffectId> ActiveIds() => _effects.Where(kv => kv.Value != null && kv.Value.Count > 0).Select(kv => kv.Key).ToList();

    public bool Has(EffectId id)
        => _effects.TryGetValue(id, out var list) && list != null && list.Count > 0;

    public float Total(EffectId id)
    {
        if (!_effects.TryGetValue(id, out var list) || list == null) return 0f;
        float sum = 0f;
        for (int i = 0; i < list.Count; i++)
            sum += list[i].value;
        return sum;
    }

    /// <summary>持續型效果的剩餘回合（永久 -1，沒有 0）。</summary>
    public int Duration(EffectId id)
    {
        if (!Has(id)) return 0;
        int best = 0;
        foreach (var e in _effects[id])
        {
            if (e.duration < 0) return -1;
            best = Mathf.Max(best, e.duration);
        }
        return best;
    }

    public List<EffectInstance> GetStacks(EffectId id)
        => _effects.TryGetValue(id, out var list) ? list : null;

    public void Remove(EffectId id) => _effects.Remove(id);

    /// <summary>
    /// 扣掉總量 delta（負數）。依序從各筆扣，扣到 0 的那筆移除。
    /// （舊名保留相容：以前只扣第一筆，與 Total() 加總不一致。）
    /// </summary>
    public void AdjustFirstValue(EffectId id, float delta)
    {
        if (!_effects.TryGetValue(id, out var list) || list == null || list.Count == 0) return;
        if (delta >= 0f)
        {
            list[0].value += delta;
            return;
        }
        float remaining = -delta;
        for (int i = 0; i < list.Count && remaining > 0f;)
        {
            float take = Mathf.Min(list[i].value, remaining);
            list[i].value -= take;
            remaining -= take;
            if (list[i].value <= 0f) list.RemoveAt(i);
            else i++;
        }
        if (list.Count == 0) _effects.Remove(id);
    }

    /// <summary>在指定時機倒數：只處理衰減時機相符、且有期限的效果。</summary>
    public void Tick(EffectDecay timing)
    {
        foreach (var key in _effects.Keys.ToList())
        {
            if (EffectDefs.Get(key).decay != timing) continue;
            var list = _effects[key];
            for (int i = list.Count - 1; i >= 0; i--)
            {
                if (list[i].duration < 0) continue;
                list[i].duration--;
                if (list[i].duration <= 0) list.RemoveAt(i);
            }
            if (list.Count == 0) _effects.Remove(key);
        }
    }

    /// <summary>相容舊呼叫：回合結束倒數。</summary>
    public void TickTurn() => Tick(EffectDecay.TurnEnd);

    public void ClearAll() => _effects.Clear();
}
