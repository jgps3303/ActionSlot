/// <summary>鍊金術士：最新 magic 個元素獲得結晶。</summary>
public class Crystallize : CardData
{
    public Crystallize()
    {
        cardName = "Crystallize";
        cardClass = CardClass.ALCHEMIST;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        Alchemy.AddTraitNewest("Crystal", baseMagicNumber);
    }
}
