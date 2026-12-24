/// <summary>鍊金術士：同一組素材練成兩次（各算一次練成）。</summary>
public class GrandWork : CardData
{
    public GrandWork()
    {
        cardName = "GrandWork";
        cardClass = CardClass.ALCHEMIST;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        BattleHUD.Toast(Alchemy.Transmute(p, new TransmuteOptions { repeat = 2 }));
    }
}
