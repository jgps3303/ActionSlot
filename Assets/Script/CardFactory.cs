using System;
using System.Collections.Generic;

public static class CardFactory
{
    private static Dictionary<string, Func<CardData>> cardCreators = new Dictionary<string, Func<CardData>>()
    {
        { "drawCard", () => new Draw() },
        { "Shoot", () => new Shoot() },
        { "WindSong", ()=> new WindSong() },
        { "TwineShot", ()=> new TwineShot() },


    };

    public static CardData CreateCard(string cardId)
    {
        if (cardCreators.TryGetValue(cardId, out var creator))
        {
            return creator();
        }
        return null;
    }
}