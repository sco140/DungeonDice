using System;
using System.Collections.Generic;
using UnityEngine;

namespace GameUtility
{
    public enum DiceType
    {
        Burn,
        Resource,
        MAX
    }

    public enum DamageType
    {
        Normal,
        Burn,
        Bleeding,
        Poison
    }
    public enum ResourceDiceFaceValue
    {
        RED,
        BLUE,
        YELLOW,
        BLANK,
        MAX
    }

    public enum ManaColor
    {
        Generic,
        Red,
        Yellow,
        Blue,
    }

    [Serializable]
    public struct Mana
    {
        public uint m_generic;
        public uint m_red;
        public uint m_yellow;
        public uint m_blue;
    }
    [Serializable]
    public struct EffectInfo
    {
        UnitController owner;
        UnitController target;
        Dictionary<string, int> effectParams;
    }
    [Serializable]
    public struct StatusPackage
    {
        public UnitController target;
        public StatusTypes statusEffect;
        public BaseSkill skill;
        public int secondaryValue;
        public Dictionary<string, int> statusParams;
    }
    public enum TriggerType
    {
        BeforeTurnStart,
        AfterTurnStart,
        BeforeTurnEnd,
        AfterTurnEnd,
        BeforeSkillActivate,
        AfterSkillActivate,
        BeforeResourceGain,
        AfterResourceGain,
        BeforeRollDice,
        AfterRollDice,
        BeforeDamageTaken,
        AfterDamageTaken,
        MAX
    }

    [Serializable]
    public class SerializableDictionary<TKey, TValue> : Dictionary<TKey, TValue>, ISerializationCallbackReceiver
    {
        [SerializeField] private List<TKey> keys = new List<TKey>();
        [SerializeField] private List<TValue> values = new List<TValue>();

        public void OnBeforeSerialize()
        {
            keys.Clear();
            values.Clear();
            foreach (var kvp in this)
            {
                keys.Add(kvp.Key);
                values.Add(kvp.Value);
            }
        }

        public void OnAfterDeserialize()
        {
            Clear();

            if (keys.Count != values.Count)
            {
                Debug.LogError(
                    $"SerializableDictionary mismatch. Keys:{keys.Count} Values:{values.Count}");
            }

            int count = Mathf.Min(keys.Count, values.Count);

            for (int i = 0; i < count; i++)
            {
                var key = keys[i];

                if (key == null)
                    continue;

                if (ContainsKey(key))
                {
                    Debug.LogWarning($"Duplicate key: {key}");
                    continue;
                }

                Add(key, values[i]);
            }
        }
    }

}
