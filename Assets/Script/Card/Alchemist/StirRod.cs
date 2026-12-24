/// <summary>鍊金術士：傷害＋最舊元素移到最新。</summary>
public class StirRod : CardData
{
    public StirRod()
    {
        cardName = "StirRod";
        cardClass = CardClass.ALCHEMIST;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        base.Use(p, e);
        Alchemy.MoveOldestToNewest();
    }
}
