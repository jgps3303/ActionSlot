using UnityEngine;

/// <summary>練成：觸發一次練成（Alchemy.Transmute）。[固有][保留]。</summary>
public class Transmute : CardData
{
    public Transmute()
    {
        cardName = "Transmute";
        cardClass = CardClass.ALCHEMIST;
    }

    public override void Use(PlayerData p, EnemyManager e)
    {
        BattleHUD.Toast(Alchemy.Transmute(p));
    }
}
