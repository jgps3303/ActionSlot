using System.Collections.Generic;
using Id = EffectController.EffectId;

/// <summary>效果種類。</summary>
public enum EffectKind
{
    /// <summary>持續型（殺戮尖塔的虛弱/易傷）：有就生效、強度固定；再給只延長回合。</summary>
    Duration,
    /// <summary>強度型：數值相加；每筆可有自己的期限（如「力量+3，1回合」）。</summary>
    Intensity,
}

/// <summary>何時倒數期限。</summary>
public enum EffectDecay
{
    /// <summary>擁有者回合結束時扣 1（大多數效果）。</summary>
    TurnEnd,
    /// <summary>擁有者回合開始時扣 1（速度：作用在等待下一回合的那段路）。</summary>
    TurnStart,
    /// <summary>不靠回合倒數（永久、或由其他邏輯消耗，如灼傷、下回合類）。</summary>
    Never,
}

public readonly struct EffectDef
{
    public readonly EffectKind kind;
    public readonly EffectDecay decay;
    public readonly bool isDebuff;
    public EffectDef(EffectKind kind, EffectDecay decay, bool isDebuff = false)
    {
        this.kind = kind; this.decay = decay; this.isDebuff = isDebuff;
    }
}

/// <summary>
/// 所有效果的規則表。新增 EffectId 時在這裡登記一行；沒登記的預設為「強度型、回合結束倒數」。
/// </summary>
public static class EffectDefs
{
    private static readonly EffectDef Default = new(EffectKind.Intensity, EffectDecay.TurnEnd);

    private static readonly Dictionary<Id, EffectDef> Table = new()
    {
        // 持續型 debuff：層數＝回合數
        { Id.Weak,        new(EffectKind.Duration,  EffectDecay.TurnEnd, true) },
        { Id.Fragile,     new(EffectKind.Duration,  EffectDecay.TurnEnd, true) },
        { Id.ArmorBreak,  new(EffectKind.Duration,  EffectDecay.TurnEnd, true) },

        // 強度型
        { Id.Strength,    new(EffectKind.Intensity, EffectDecay.TurnEnd) },
        { Id.WeakPoint,   new(EffectKind.Intensity, EffectDecay.TurnEnd, true) },
        { Id.Speed,       new(EffectKind.Intensity, EffectDecay.TurnStart) },

        // 灼傷：數值越疊越痛；由 Unit.TickBurn 消耗（無點燃清空、有點燃扣 1），不靠期限
        { Id.Burn,        new(EffectKind.Intensity, EffectDecay.Never, true) },
        { Id.Ignite,      new(EffectKind.Intensity, EffectDecay.Never, true) },

        // 下回合類：回合開始時由 PlayerData 轉換 / 消耗，不能被回合結束倒數提早清掉
        { Id.SongPreparing,    new(EffectKind.Intensity, EffectDecay.Never) },
        { Id.NextTurnSlot,     new(EffectKind.Intensity, EffectDecay.Never) },
        { Id.NextTurnStrength, new(EffectKind.Intensity, EffectDecay.Never) },
        { Id.MithrilArmor,     new(EffectKind.Intensity, EffectDecay.Never) },   // 能力卡：整場戰鬥有效

        // 鍊金術士能力卡：整場戰鬥有效（AlchemyPowers 讀取）
        { Id.Formula,          new(EffectKind.Intensity, EffectDecay.Never) },
        { Id.TransmuteCircle,  new(EffectKind.Intensity, EffectDecay.Never) },
        { Id.GateOfTruth,      new(EffectKind.Intensity, EffectDecay.Never) },
        { Id.Crucible,         new(EffectKind.Intensity, EffectDecay.Never) },
        { Id.Furnace,          new(EffectKind.Intensity, EffectDecay.Never) },
        { Id.Goggles,          new(EffectKind.Intensity, EffectDecay.Never) },
        { Id.SulfurHeart,      new(EffectKind.Intensity, EffectDecay.Never) },
        { Id.SilverWard,       new(EffectKind.Intensity, EffectDecay.Never) },
        { Id.Adamant,          new(EffectKind.Intensity, EffectDecay.Never) },
        { Id.MithrilHeart,     new(EffectKind.Intensity, EffectDecay.Never) },
        { Id.LivingMetal,      new(EffectKind.Intensity, EffectDecay.Never) },
        { Id.MercuryFlow,      new(EffectKind.Intensity, EffectDecay.Never) },
        { Id.MercuryFlowPlus,  new(EffectKind.Intensity, EffectDecay.Never) },
        { Id.AlchemistsHour,   new(EffectKind.Intensity, EffectDecay.Never) },
        { Id.PerpetualMotion,  new(EffectKind.Intensity, EffectDecay.Never) },
        // 反傷：自己回合給 1 回合 → 下次自己回合開始時消失（＝撐過敵人們的這一輪）
        { Id.Thorns,           new(EffectKind.Intensity, EffectDecay.TurnStart) },
    };

    public static EffectDef Get(Id id) => Table.TryGetValue(id, out var d) ? d : Default;
}
