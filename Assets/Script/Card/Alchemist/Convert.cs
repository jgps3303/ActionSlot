/// <summary>鍊金術士：最新元素轉成下一種（升級：抽牌，基底 Use）。</summary>
public class Convert : CardData
{
    public Convert()
    {
        cardName = "Convert";
        cardClass = CardClass.ALCHEMIST;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        Alchemy.CycleNewest();
        base.Use(p, e);
    }
}
