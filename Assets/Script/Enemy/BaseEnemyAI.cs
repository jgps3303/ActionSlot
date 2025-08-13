using UnityEngine;
using System.Collections;

public abstract class BaseEnemyAI : MonoBehaviour
{
    public abstract IEnumerator Act(TimeLineManager actionBar, RectTransform myIcon);
}
