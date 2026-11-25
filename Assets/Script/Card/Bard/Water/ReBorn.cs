using UnityEngine;

public class ReBorn : CardData
{
    public ReBorn()
    {
        cardName = "ReBorn";
        cardClass = CardClass.BARD;
    }

    public override void UseS(PlayerData p, SummonData s)
    {
        if (p == null || s == null) return;

        AddEffect(s, EffectController.EffectId.Reborn, 1, -1, BuffStackType.StackValue);

        // 依你 Summon 的受傷接口調整
        s.TakeDamage(10, p.gameObject);
    }
}
