using UnityEngine;

public class GreenMelody : CardData
{
    public GreenMelody()
    {
        cardName = "GreenMelody";
        cardClass = CardClass.BARD;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        base.Use(p, e);

        AddEffect(p, EffectController.EffectId.Speed, baseMagicNumber, -1, BuffStackType.StackValue);
        p.AddCard(baseMagicNumber2);   // 每回合額外抽牌（原本誤用 PrimaryColor：每回合送隨機卡）
    }
}
