using System;
using System.Collections.Generic;

public static class CardFactory
{
    private static Dictionary<string, Func<CardData>> cardCreators = new Dictionary<string, Func<CardData>>()
    {
        { "ArrowGet", () => new ArrowGet() },
        { "BasicShoot", () => new BasicShoot() },
        { "WindSong", ()=> new WindSong() },
        { "TwineShot", ()=> new TwineShot() },
        { "SummonWaterFighter", ()=> new SummonWaterFighter() },
        { "PushUp", ()=> new PushUp() },
        { "AllInOne", ()=> new AllInOne() },
        { "Surprise", ()=> new Surprise() },
        { "PrimaryColor", ()=> new PrimaryColor() },



    };

    public static CardData CreateCard(string cardId)
    {
        if (cardCreators.TryGetValue(cardId, out var creator))
        {
            return creator();
        }
        return null;
    }
        public static IEnumerable<string> GetAllCardIds()
    {
        return cardCreators.Keys;
    }
}