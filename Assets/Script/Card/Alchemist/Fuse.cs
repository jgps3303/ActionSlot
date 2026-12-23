/// <summary>鍊金術士：槽中硫磺基礎值 +magic。</summary>
public class Fuse : CardData
{
    public Fuse()
    {
        cardName = "Fuse";
        cardClass = CardClass.ALCHEMIST;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        BattleCommands.Run($"element_base({baseMagicNumber}, A)", p);
    }
}
