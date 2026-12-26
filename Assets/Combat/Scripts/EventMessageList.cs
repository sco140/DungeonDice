using System.Collections.Generic;
using UnityEngine;

namespace GameUtility
{
    public class EventMessage
    {
        public Dictionary<string, int> m_parameters = new();
    }

    public sealed class TurnEventMessage : EventMessage
    {
        public UnitController Unit { get; }

        public TurnEventMessage(UnitController unit)
        {
            Unit = unit;
        }
    }

    public sealed class SkillActivationEventMessage : EventMessage
    {
        public UnitController Caster { get; }
        public BaseSkill Skill { get; }
        public IReadOnlyList<UnitController> Targets { get; }
        public bool Cancelled { get; private set; }
        internal bool InvalidCooldownConfiguration { get; set; }

        public SkillActivationEventMessage(
            UnitController caster,
            BaseSkill skill,
            IReadOnlyList<UnitController> targets)
        {
            Caster = caster;
            Skill = skill;
            Targets = targets;
        }

        public void Cancel()
        {
            Cancelled = true;
        }
    }
    public class DamageEventMessage : EventMessage
    {
        public enum DamageOwnerType
        {
            PLAYER = 0,
            ENEMY = 1,
            STATUS_EFFECT = 2,
        }
        const string m_damageKey = "damage";
        const string m_damageOwnerTypeKey = "damageOwnerType";
        const string m_damageOwnerIdKey = "damageOwnerId";
        const string m_damageTargetTypeKey = "damageTargetType";
        const string m_damageTargetIdKey = "damageTargetId";

        public UnitController Target { get; private set; }
        public UnitController Owner { get; private set; }
        public DamageType Type { get; set; }

        public DamageEventMessage()
        {
        }

        public DamageEventMessage(UnitController target, UnitController owner, int damage, DamageType damageType)
        {
            Target = target;
            Owner = owner;
            Type = damageType;
            SetDamageValue(damage);
        }

        public int GetDamageValue()
        {
            return m_parameters.ContainsKey(m_damageKey) ? m_parameters[m_damageKey] : 0;
        }

        public void SetDamageValue(int damage)
        {
            m_parameters[m_damageKey] = Mathf.Max(0, damage);
        }

        public UnitController GetDamageOwner()
        {
            if (Owner != null)
            {
                return Owner;
            }

            if (!m_parameters.ContainsKey(m_damageOwnerTypeKey) ||
                !m_parameters.ContainsKey(m_damageOwnerIdKey))
            {
                return null;
            }

            CombatManager gameManager = CombatManager.Instance;
            gameManager.TryGetUnit(
                (UnitType)m_parameters[m_damageOwnerTypeKey],
                m_parameters[m_damageOwnerIdKey],
                out UnitController damageOwner);
            return damageOwner;
        }

        public UnitController GetDamageTarget()
        {
            if (Target != null)
            {
                return Target;
            }

            if (!m_parameters.ContainsKey(m_damageTargetTypeKey) ||
                !m_parameters.ContainsKey(m_damageTargetIdKey))
            {
                return null;
            }

            CombatManager gameManager = CombatManager.Instance;
            gameManager.TryGetUnit(
                (UnitType)m_parameters[m_damageTargetTypeKey],
                m_parameters[m_damageTargetIdKey],
                out UnitController damageTarget);
            return damageTarget;
        }

    }
    
    public class HealingEventMessage : EventMessage
    {
        const string m_healingKey = "healing";
        const string m_healingOwnerTypeKey = "healingOwnerType";
        const string m_healingOwnerIdKey = "healingOwnerId";
        const string m_healingTargetTypeKey = "healingTargetType";
        const string m_healingTargetIdKey = "healingTargetId";
        public int GetHealingValue()
        {
            return m_parameters[m_healingKey];
        }
        public UnitController GetHealingOwner()
        {
            CombatManager gameManager = CombatManager.Instance;
            gameManager.TryGetUnit(
                (UnitType)m_parameters[m_healingOwnerTypeKey],
                m_parameters[m_healingOwnerIdKey],
                out UnitController healingOwner);
            return healingOwner;
        }
        public UnitController GetHealingTarget()
        {
            CombatManager gameManager = CombatManager.Instance;
            gameManager.TryGetUnit(
                (UnitType)m_parameters[m_healingTargetTypeKey],
                m_parameters[m_healingTargetIdKey],
                out UnitController healingTarget);
            return healingTarget;
        }
    }

    public class StatusAppliedEventMessage : EventMessage
    {
        const string m_statusKey = "status";
        const string m_statusOwnerTypeKey = "statusOwnerType";
        const string m_statusOwnerIdKey = "statusOwnerId";
        const string m_statusTargetTypeKey = "statusTargetType";
        const string m_statusTargetIdKey = "statusTargetId";
        public int GetStatusValue()
        {
            return m_parameters[m_statusKey];
        }
        public UnitController GetStatusOwner()
        {
            CombatManager gameManager = CombatManager.Instance;
            gameManager.TryGetUnit(
                (UnitType)m_parameters[m_statusOwnerTypeKey],
                m_parameters[m_statusOwnerIdKey],
                out UnitController statusOwner);
            return statusOwner;
        }
        public UnitController GetStatusTarget()
        {
            CombatManager gameManager = CombatManager.Instance;
            gameManager.TryGetUnit(
                (UnitType)m_parameters[m_statusTargetTypeKey],
                m_parameters[m_statusTargetIdKey],
                out UnitController statusTarget);
            return statusTarget;
        }
    }

    public class DiceRolledEventMessage : EventMessage
    {
        const string m_diceFaceValueKey = "diceFaceValue";
        const string m_diceTypeKey = "diceType";
        const string m_diceOwnerTypeKey = "diceOwnerType";
        const string m_diceOwnerIdKey = "diceOwnerId";
        public ResourceDiceFaceValue GetDiceFaceValue()
        {
            return (ResourceDiceFaceValue)m_parameters[m_diceFaceValueKey];
        }
        public UnitController GetDiceOwner()
        {
            CombatManager gameManager = CombatManager.Instance;
            gameManager.TryGetUnit(
                (UnitType)m_parameters[m_diceOwnerTypeKey],
                m_parameters[m_diceOwnerIdKey],
                out UnitController diceOwner);
            return diceOwner;
        }
        public DiceType GetDiceType()
        {
            return (DiceType)m_parameters[m_diceTypeKey];
        }
    }
}
