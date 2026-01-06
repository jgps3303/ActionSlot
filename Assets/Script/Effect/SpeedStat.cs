using UnityEngine;

public class SpeedStat : MonoBehaviour, ISpeedProvider
{
    public float baseSpeed = 0.1f; // 依你專案調整
    public EffectController effects;

    void Awake()
    {
        if (effects == null) effects = GetComponent<EffectController>();
    }

    public float GetSpeed()
    {
        float bonus = (effects != null) ? effects.Total(EffectController.EffectId.Speed) : 0f;
        return baseSpeed + bonus;
    }
}
