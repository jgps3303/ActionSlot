using UnityEngine;

public class CardDisplay : MonoBehaviour
{
    public string cardName;
    public CardData cardData;

    private void Awake()
    {
        cardData = CardFactory.CreateCard(cardName);
    }
}
