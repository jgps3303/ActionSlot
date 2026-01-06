using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class EffectController : MonoBehaviour
{
    // ✅ 你目前工程用到/可能用到的效果都先收在這裡
    //    之後新增效果就只要加 enum + 在對應腳本判斷 Has/Total 即可
    public enum EffectId
    {
        // --- 基礎屬性/增益減益 ---
        Speed,
        Strength,
        Weak,
        Fragile,
        ArmorBreak,
        WeakPoint,

        // --- DOT / 狀態 ---
        Burn,
        Ignite,

        // --- 你專案擴充用 ---
        ActionSlot,        // 行動槽增加
        PrimaryColor,      // 回合開始抽隨機卡
        MasterOfBow,       // 回合開始加射擊卡
        FireArmor,         // 受傷給攻擊者灼傷
        Forge,             // 打出的下X張卡 temp upgrade
        CostDown,          // 費用-1（Perfection 類）
        PlayingWater,      // 召喚物行動後給全體臨時力量
        SandCastle,        // 你之前提到的（如果沒用到可刪）
        Reborn,            // 歸來
        RiskingLife,       // 遺言觸發+次數
        SongPreparing,     // 下回合抽特定類型卡（如果你有用到）
        NextTurnSlot,    // 下回合臨時能量
    }

    [System.Serializable]
    public class EffectInstance
    {
        public float value;
        public int duration; // -1 永久
        public BuffStackType stackType;
        public bool fresh;
    }

    private readonly Dictionary<EffectId, List<EffectInstance>> _effects = new();

    /// <summary>
    /// 套用效果
    /// </summary>
    public void Apply(EffectId id, float value, int duration = -1, BuffStackType stack = BuffStackType.StackValue)
    {
        if (!_effects.TryGetValue(id, out var list))
        {
            list = new List<EffectInstance>();
            _effects[id] = list;
        }

        // ExtendDuration：已有一層就延長第一層 duration（你原本設計）
        if (stack == BuffStackType.ExtendDuration && list.Count > 0)
        {
            if (list[0].duration >= 0)
            {
                list[0].duration += duration;
                // list[0].fresh = true;
            }
            return;
        }

        // StackValue：永遠新增一層
        list.Add(new EffectInstance
        {
            value = value,
            duration = duration,
            stackType = stack,
            fresh = duration > 0
        });
    }

    public bool Has(EffectId id)
        => _effects.TryGetValue(id, out var list) && list != null && list.Count > 0;

    public float Total(EffectId id)
    {
        if (!_effects.TryGetValue(id, out var list) || list == null || list.Count == 0) return 0f;
        float sum = 0f;
        for (int i = 0; i < list.Count; i++)
            sum += list[i].value;
        return sum;
    }

    /// <summary>
    /// 取得某效果所有層
    /// </summary>
    public List<EffectInstance> GetStacks(EffectId id)
    {
        if (_effects.TryGetValue(id, out var list)) return list;
        return null;
    }
    public void Remove(EffectId id)
    {
        if (_effects.ContainsKey(id))
            _effects.Remove(id);
    }
    /// <summary>
    /// 回合倒數：把所有 duration>0 的效果扣 1。
    /// ✅ 新套用的效果（fresh=true）第一次 Tick 不扣，避免「剛上就少一回合」
    /// </summary>
    public void TickTurn()
    {
        var keys = _effects.Keys.ToList();

        foreach (var key in keys)
        {
            var list = _effects[key];
            if (list == null || list.Count == 0)
            {
                _effects.Remove(key);
                continue;
            }

            for (int i = list.Count - 1; i >= 0; i--)
            {
                var inst = list[i];
                if (inst.duration < 0) continue;
                if (inst.fresh)
                {
                    inst.fresh = false;
                    continue;
                }
                inst.duration--;
                if (inst.duration <= 0)
                    list.RemoveAt(i);
            }
            if (list.Count == 0)
                _effects.Remove(key);
        }
    }
    /// <summary>
    /// 調整第一層 value
    /// </summary>
    public void AdjustFirstValue(EffectId id, float delta)
    {
        if (!_effects.TryGetValue(id, out var list) || list == null || list.Count == 0) return;

        list[0].value += delta;

        // value <= 0 就移除第一層
        if (list[0].value <= 0f)
            list.RemoveAt(0);

        if (list.Count == 0)
            _effects.Remove(id);
    }
    public void ClearAll()
    {
        _effects.Clear();
    }
}
