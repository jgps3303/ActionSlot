/// <summary>鍊金術士：所有元素變成最新元素的種類。</summary>
public class Alkahest : CardData
{
    public Alkahest()
    {
        cardName = "Alkahest";
        cardClass = CardClass.ALCHEMIST;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        Alchemy.UnifyToNewest();
    }
}
