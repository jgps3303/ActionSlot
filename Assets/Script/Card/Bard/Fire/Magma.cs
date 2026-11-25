using UnityEngine;

public class Magma : CardData
{
    public Magma()
    {
        cardName = "Magma";
        cardClass = CardClass.BARD;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        base.Use(p, e);
        if (e == null) return;
        var ec = e.GetComponent<EffectController>();
        if (ec == null) return;
        // 前奏：先給予灼傷（再一起翻倍）
        if (isPrelude)
            ec.Apply(EffectController.EffectId.Burn, baseMagicNumber2);
        float burn = ec.Total(EffectController.EffectId.Burn);
        if (burn <= 0) return;
        // 倍率＝baseMagicNumber（表格 magic=2，升級 up_magic=+1 → 3）
        ec.Remove(EffectController.EffectId.Burn);
        ec.Apply(EffectController.EffectId.Burn, burn * baseMagicNumber, -1, BuffStackType.StackValue);
    }
}
