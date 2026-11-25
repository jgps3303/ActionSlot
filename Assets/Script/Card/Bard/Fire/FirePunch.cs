using UnityEngine;

public class FirePunch : CardData
{
    public FirePunch()
    {
        cardName = "FirePunch";
        cardClass = CardClass.BARD;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        base.Use(p, e);

        if (e == null) return;

        var ec = e.GetComponent<EffectController>();
        if (ec != null)
            ec.Apply(EffectController.EffectId.Burn, baseMagicNumber, -1, BuffStackType.StackValue);
    }
}
