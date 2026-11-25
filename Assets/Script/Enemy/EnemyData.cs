using UnityEngine;

/// <summary>
/// 敵人的「初始數值模板」。執行中的 HP / 護甲 / 效果都在敵人身上的 Health、EffectController，
/// 不寫回這個 asset（多隻同種敵人共用同一份模板也不會互相干擾）。
/// </summary>
[CreateAssetMenu(fileName = "EnemyData", menuName = "Scriptable Objects/EnemyData")]
public class EnemyData : ScriptableObject
{
    public int MaxHp = 20;
    public float baseSpeed = 50f;
}
