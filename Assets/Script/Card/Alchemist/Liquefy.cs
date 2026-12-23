/// <summary>鍊金術士：最新 magic 個元素獲得流動。</summary>
public class Liquefy : CardData
{
    public Liquefy()
    {
        cardName = "Liquefy";
        cardClass = CardClass.ALCHEMIST;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        Alchemy.AddTraitNewest("Fluid", baseMagicNumber);
    }
}
