using UnityEngine;

public class CardDisplay : MonoBehaviour
{
    public string cardName;
    public CardData cardData;
    public enum cardtypeDisplay
    {
            ATTACK,
            SKILL,
            POWER,
            MATERIAL
    }
    public enum SpecialTypeDisplay
    {
        NONE,
        Start
    }
    public cardtypeDisplay CtypeDisplay;
    public SpecialTypeDisplay STD;

    private void Awake()
    {
        cardData = CardFactory.CreateCard(cardName);
    }
}
