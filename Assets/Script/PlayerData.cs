using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

public enum BuffStackType
{
    StackValue,     // 疊數值 → ActionSlot, Speed 類型，每層獨立，總值為所有層之和
    ExtendDuration  // 疊時間 → Fragile, Weak 類型，層數隨 duration 衰減
}

public class PlayerData : MonoBehaviour
{
    public float speed = 125f;
    public int MaxHP = 20;
    public int CurrentHP = 20;
    public int Guard;
    public bool performing;
    public int SongDuration, preparing;
    public bool shouldExitSpecialDeck;
    public Slider Hpbar;
    public DeckManager DM;
    public ActionBarManager actionBarManager;
    public TimeLineManager timeLineManager;
    // 支援多層效果
    public Dictionary<string, List<(float value, int duration, BuffStackType type)>> Effects = new Dictionary<string, List<(float value, int duration, BuffStackType type)>>();

    void Start()
    {
        Hpbar.maxValue = MaxHP;
        CurrentHP = MaxHP;
        Hpbar.value = CurrentHP;
        DM = FindObjectOfType<DeckManager>();
        actionBarManager = FindObjectOfType<ActionBarManager>();
    }

    public void ApplyBuff(string effectType, float value, int duration = -1, BuffStackType stackType = BuffStackType.StackValue)
    {
        if (!Effects.ContainsKey(effectType))
        {
            Effects[effectType] = new List<(float value, int duration, BuffStackType type)>();
        }

        // 為每個應用添加新層
        Effects[effectType].Add((value, duration >= 0 ? duration : -1, stackType));
        ApplyBuffEffect(effectType);
    }

    public void RemoveBuff(string buffType)
    {
        if (Effects.ContainsKey(buffType))
        {
            Effects.Remove(buffType);
            ApplyBuffEffect(buffType); // 更新效果
        }
    }

    private void ApplyBuffEffect(string buffType)
    {
        if (Effects.ContainsKey(buffType))
        {
            float totalValue = Effects[buffType].Sum(e => e.value); // 計算總效果值
            switch (buffType)
            {
                case "Speed":
                    SpeedChange(totalValue);
                    break;
                case "ActionSlot":
                    if (actionBarManager != null)
                    {
                        actionBarManager.ExtraSlot = (int)totalValue;
                        if (actionBarManager.ExtraSlot < 0) actionBarManager.ExtraSlot = 0;
                    }
                    break;
                case "Strength":
                    // 暫未實現
                    break;
                case "Preparing":
                    // 暫未實現
                    break;
                case "Fragile":
                case "Weak":
                    Debug.Log($"{buffType} layers: {totalValue}, duration: {Effects[buffType][0].duration}"); // 取第一層 duration 作為參考
                    break;
            }
        }
    }

    private void SpeedChange(float totalSpeed)
    {
        if (timeLineManager != null)
        {
            int index = timeLineManager.iconOwners.IndexOf(gameObject);
            if (index != -1)
            {
                timeLineManager.speeds[index] = speed + totalSpeed;
            }
        }
    }

    public void TakeDamage(int amount)
    {
        if (Guard - amount >= 0)
        {
            Guard -= amount;
        }
        else if (Guard - amount < 0)
        {
            int overDamage = amount - Guard;
            Guard = 0;
            CurrentHP -= overDamage;
            if (CurrentHP < 0) CurrentHP = 0;
        }
        updateHpUi();
    }

    public void GainGuard(int amount)
    {
        Guard += amount;
    }

    public void TurnAddCard(int amount)
    {
        DM.extraTurnDraw += amount;
    }

    public void AddCard(int amount)
    {
        DM.extraDraw += amount;
    }

    public void Performing(int duration, string deckType, GameObject usedCard)
    {
        performing = true;
        SongDuration = duration;
        DM.EnterSpecialDeck(deckType, usedCard);
    }

    public void EffectTurnCountDown()
    {
        if (performing)
        {
            SongDuration--;
            if (SongDuration <= 0)
            {
                performing = false;
                preparing = 3;
                shouldExitSpecialDeck = true;
            }
        }

        var effectsToUpdate = new Dictionary<string, List<(float value, int duration, BuffStackType type)>>();
        var effectsToRemove = new List<string>();

        foreach (var effect in Effects)
        {
            var updatedLayers = new List<(float value, int duration, BuffStackType type)>();
            bool hasActiveLayers = false;

            foreach (var layer in effect.Value)
            {
                if (layer.duration > 0)
                {
                    int newDuration = layer.duration - 1;
                    if (newDuration <= 0)
                    {
                        // 過期層不處理
                    }
                    else
                    {
                        updatedLayers.Add((layer.value, newDuration, layer.type));
                        hasActiveLayers = true;
                    }
                }
                else if (layer.duration == -1) // 永久效果
                {
                    updatedLayers.Add(layer);
                    hasActiveLayers = true;
                }
            }

            if (hasActiveLayers)
            {
                effectsToUpdate[effect.Key] = updatedLayers;
            }
            else
            {
                effectsToRemove.Add(effect.Key);
            }
        }

        // 更新效果
        Effects.Clear();
        foreach (var kvp in effectsToUpdate)
        {
            Effects[kvp.Key] = kvp.Value;
        }
        foreach (var key in effectsToRemove)
        {
            Effects.Remove(key);
        }

        // 重新應用效果
        foreach (var effect in Effects)
        {
            ApplyBuffEffect(effect.Key);
        }
    }

    public void updateHpUi()
    {
        Hpbar.value = CurrentHP;
    }

    public void AdjustTimeLine(float percentage, bool isNextTurn = false)
    {
        if (timeLineManager != null)
        {
            int index = timeLineManager.iconOwners.IndexOf(gameObject);
            if (index != -1)
            {
                timeLineManager.AdvanceIcon(timeLineManager.icons[index], percentage, isNextTurn);
            }
        }
    }
}