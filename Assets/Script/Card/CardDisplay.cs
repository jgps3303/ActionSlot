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
        // 暫代卡是 AddComponent 後才設 cardName，Awake 當下還是空的
        if (!string.IsNullOrEmpty(cardName))
            cardData = CardFactory.CreateCard(cardName);
    }
}
