/// <summary>鍊金術士：下一次練成保留秘銀（升級：抽牌）。</summary>
public class Inert : CardData
{
    public Inert()
    {
        cardName = "Inert";
        cardClass = CardClass.ALCHEMIST;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        Alchemy.KeepOnNextTransmute("B");
        base.Use(p, e);
    }
}
