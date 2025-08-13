using UnityEngine;
using System.Collections;

public class SlimeAI : BaseEnemyAI
{
    private EnemyManager EM;
    private int turnCounter = 0;

    void Start()
    {
        EM = GetComponent<EnemyManager>();
    }

    public override IEnumerator Act(TimeLineManager timeLine, RectTransform myIcon)
    {
        if (turnCounter % 2 == 0)
        {
            Debug.Log("5");
            EM.DealDamageToPlayer(5);
        }
        else
        {
            Debug.Log("2Damage, forward 10%");
            EM.DealDamageToPlayer(2);
            timeLine.AdvanceIcon(myIcon, 10f , true);
        }

        turnCounter++;
        yield return new WaitForSeconds(0.5f);
    }
}
