/// <summary>鍊金術士：回合開始獲得格擋（PlayerData.OnTurnStart）。</summary>
public class MithrilArmor : CardData
{
    public MithrilArmor()
    {
        cardName = "MithrilArmor";
        cardClass = CardClass.ALCHEMIST;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        AddEffect(p, EffectController.EffectId.MithrilArmor, baseMagicNumber);
    }
}
