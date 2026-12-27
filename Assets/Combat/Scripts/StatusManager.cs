using System.Collections.Generic;
using UnityEngine;
using GameUtility;
using System;

[Flags]
public enum StatusTypes
{
    None = 0,
    Armor = 1 << 0,
    Burn = 1 << 1,
    Bleeding = 1 << 2,
    CarrionArmor = 1 << 3,
    Cooldown = 1 << 4,
    Usage_Cooldown = 1 << 5,
    Dodge = 1 << 6,
    Freeze = 1 << 7,
    Poison = 1 << 8,
    Stun = 1 << 9,
    MAX,
}
public abstract class BaseStatusEffect
{
    protected UnitController m_target;
    protected int m_stackCount;
    protected BaseSkill m_skill;

    public virtual void ApplyEffect(UnitController target, int stackCount)
    {
        m_target = target;
        m_stackCount += stackCount;
        RegisterEffect();
    }

    public virtual bool MatchesSkill(BaseSkill skill)
    {
        return m_skill == skill;
    }

    public BaseSkill Skill => m_skill;

    public void RemoveAllStacks()
    {
        m_stackCount = 0;
    }
    public virtual void RemoveEffect()
    {
        m_target = null;
        m_stackCount = 0;
    }

    public int StackCount => m_stackCount;

    public bool IsTarget(UnitController target)
    {
        return m_target == target;
    }

    public void AddStacks(int stackCount)
    {
        m_stackCount += Mathf.Max(0, stackCount);
    }

    public void RemoveStack()
    {
        m_stackCount = Mathf.Max(0, m_stackCount - 1);
    }
    public abstract void TriggerEffect(EventMessage eventMessage);
    protected abstract void RegisterEffect();
}
public class ArmorStatusEffect : BaseStatusEffect
{
    public ArmorStatusEffect(UnitController target, int stackCount)
    {
        ApplyEffect(target, stackCount);
    }

    public override void TriggerEffect(EventMessage eventMessage)
    {
        if (eventMessage is not DamageEventMessage damageEventMessage)
        {
            Debug.LogError("Invalid event message for armor effect");
            return;
        }

        // Only trigger on normal damage events.
        if (damageEventMessage.Type != DamageType.Normal)
        {
            return;
        }

        if (damageEventMessage.GetDamageTarget() != m_target)
        {
            return;
        }

        int damage = damageEventMessage.GetDamageValue();
        int absorbed = Mathf.Min(damage, m_stackCount);
        damage -= absorbed;
        m_stackCount -= absorbed;
        damageEventMessage.SetDamageValue(damage);

        if (m_stackCount <= 0)
        {
            RemoveEffect();
        }
    }
    protected override void RegisterEffect()
    {
        EventManager.Register(EventNames.BeforeDamageTaken,
            new GameUtility.EventHandler<DamageEventMessage>(TriggerEffect));
    }

    public override void RemoveEffect()
    {
        base.RemoveEffect();
        EventManager.Unregister<DamageEventMessage>(
            EventNames.BeforeDamageTaken,
            TriggerEffect);

        if (StatusManager.Instance != null)
        {
            StatusManager.Instance.RemoveStatusEffect(StatusTypes.Armor, this);
        }
    }
}
public class BurnStatusEffect : BaseStatusEffect
{
    public BurnStatusEffect(UnitController target, int stackCount)
    {
        ApplyEffect(target, stackCount);
    }

    public override void TriggerEffect(EventMessage eventMessage)
    {
    }

    protected override void RegisterEffect()
    {
    }

    public void ApplyBurnDamage(int damage)
    {
        if (m_target == null || damage <= 0)
        {
            return;
        }

        if (m_target.TryGetComponent(out UnitController unit))
        {
            unit.TakeDamage(damage, DamageType.Burn, m_target);
        }
    }

    public override void RemoveEffect()
    {
        base.RemoveEffect();
        StatusManager.Instance?.RemoveStatusEffect(StatusTypes.Burn, this);
    }
}
public class StatusManager : MonoBehaviour
{
    private static StatusManager s_instance;
    public static StatusManager Instance
    {
        get => s_instance != null ? s_instance : null;
        private set => s_instance = value;
    }

    Dictionary<StatusTypes, List<BaseStatusEffect>> m_statusEffects = new();
    bool m_isResolvingCarrionArmor;

    private void Awake()
    {
        Initialize();
    }

    /// <summary>
    /// Establishes this component as the StatusManager singleton. Awake calls this during
    /// normal runtime startup; EditMode tests may call it explicitly because Unity does not
    /// run the normal MonoBehaviour lifecycle there. Repeated calls on this instance are safe.
    /// </summary>
    public void Initialize()
    {
        if (Instance != null && Instance != this)
        {
            Debug.LogError("A second StatusManager cannot own combat statuses.", this);
            if (Application.isPlaying)
            {
                Destroy(this);
            }
            else
            {
                DestroyImmediate(this);
            }
            return;
        }

        if (Instance == this)
        {
            return;
        }

        Instance = this;
    }
    private void OnDestroy()
    {
        if (ReferenceEquals(s_instance, this))
        {
            ClearAllStatuses();
            s_instance = null;
        }
    }

    public void ClearAllStatuses()
    {
        var snapshot = new List<BaseStatusEffect>();
        foreach (var effects in m_statusEffects.Values) snapshot.AddRange(effects);
        foreach (var effect in snapshot) effect.RemoveEffect();
        m_statusEffects.Clear();
    }
    public int GetStackCount(UnitController target, StatusTypes effect)
    {
        if (target == null || !m_statusEffects.TryGetValue(effect, out var effects))
        {
            return 0;
        }

        int count = 0;
        foreach (var statusEffect in effects)
        {
            if (statusEffect.IsTarget(target))
            {
                count += statusEffect.StackCount;
            }
        }

        return count;
    }

    public bool AnyUnitHasStatus(StatusTypes effect)
    {
        if (!m_statusEffects.TryGetValue(effect, out var effects))
        {
            return false;
        }

        foreach (var statusEffect in effects)
        {
            if (statusEffect.StackCount > 0)
            {
                return true;
            }
        }

        return false;
    }

    public int GetSkillStackCount(UnitController target, StatusTypes effect, BaseSkill skill)
    {
        if (target == null || skill == null ||
            (effect != StatusTypes.Cooldown && effect != StatusTypes.Usage_Cooldown))
        {
            return 0;
        }

        return GetSkillEffect(target, effect, skill)?.StackCount ?? 0;
    }

    public bool CanActivateSkill(UnitController caster, BaseSkill skill)
    {
        if (caster == null || skill == null)
        {
            return false;
        }

        if (GetSkillStackCount(caster, StatusTypes.Cooldown, skill) > 0)
        {
            return false;
        }

        return GetStackCount(caster, StatusTypes.Freeze) == 0 ||
            skill.ManaCost.m_red + skill.ManaCost.m_blue + skill.ManaCost.m_yellow >=
            GetStackCount(caster, StatusTypes.Freeze);
    }

    private BaseStatusEffect GetSkillEffect(
        UnitController target,
        StatusTypes effect,
        BaseSkill skill)
    {
        if (!m_statusEffects.TryGetValue(effect, out var effects))
        {
            return null;
        }

        foreach (var statusEffect in effects)
        {
            if (!statusEffect.IsTarget(target))
            {
                continue;
            }

            bool isSkillStatus = effect == StatusTypes.Cooldown ||
                effect == StatusTypes.Usage_Cooldown;
            if (!isSkillStatus || statusEffect.MatchesSkill(skill))
            {
                return statusEffect;
            }
        }

        return null;
    }

    public void ApplyBurnDamage(UnitController target, int damage)
    {
        if (target == null || !m_statusEffects.TryGetValue(StatusTypes.Burn, out var effects))
        {
            return;
        }

        foreach (var statusEffect in effects)
        {
            if (statusEffect is BurnStatusEffect burnEffect && statusEffect.IsTarget(target))
            {
                burnEffect.ApplyBurnDamage(damage);
                return;
            }
        }
    }

    public void RemoveStatusEffect(StatusTypes effect, BaseStatusEffect statusEffect)
    {
        if (!m_statusEffects.TryGetValue(effect, out var effects))
        {
            return;
        }

        effects.Remove(statusEffect);
        if (effects.Count == 0)
        {
            m_statusEffects.Remove(effect);
        }
    }

    public bool RemoveStack(UnitController target, StatusTypes effect)
    {
        if (target == null || !m_statusEffects.TryGetValue(effect, out var effects))
        {
            return false;
        }

        for (int i = 0; i < effects.Count; i++)
        {
            var statusEffect = effects[i];
            if (!statusEffect.IsTarget(target))
            {
                continue;
            }

            statusEffect.RemoveStack();
            if (statusEffect.StackCount == 0)
            {
                statusEffect.RemoveEffect();
            }

            return true;
        }

        return false;
    }

    public void ApplyStatusEffect(UnitController target, StatusTypes effect, int stackCount)
    {
        ApplyStatusEffect(target, effect, stackCount, null, 0);
    }

    public void ApplyStatusEffect(
        UnitController target,
        StatusTypes effect,
        int stackCount,
        BaseSkill skill,
        int secondaryValue = 0)
    {
        if (target == null || stackCount <= 0)
        {
            return;
        }

        bool singleInstance = effect == StatusTypes.Dodge;
        BaseStatusEffect statusEffect = GetSkillEffect(target, effect, skill);
        bool existingStatusEffect = statusEffect != null;

        if (singleInstance && existingStatusEffect)
        {
            return;
        }

        if (existingStatusEffect)
        {
            statusEffect.AddStacks(singleInstance ? 0 : stackCount);
        }
        else
        {
            statusEffect = effect switch
            {
                StatusTypes.Armor => new ArmorStatusEffect(target, stackCount),
                StatusTypes.Burn => new BurnStatusEffect(target, stackCount),
                StatusTypes.Bleeding => new BleedingStatusEffect(target, stackCount),
                StatusTypes.CarrionArmor => new CarrionArmorStatusEffect(target, stackCount),
                StatusTypes.Cooldown => new CooldownStatusEffect(target, stackCount, skill),
                StatusTypes.Usage_Cooldown => new UsageCooldownStatusEffect(
                    target, stackCount, secondaryValue, skill),
                StatusTypes.Dodge => new DodgeStatusEffect(target),
                StatusTypes.Freeze => new FreezeStatusEffect(target, stackCount),
                StatusTypes.Poison => new PoisonStatusEffect(target, stackCount),
                StatusTypes.Stun => new StunStatusEffect(target, stackCount),
                _ => null
            };
        }

        if (statusEffect == null)
        {
            Debug.LogError($"Invalid status effect type: {effect}");
            return;
        }

        if (!existingStatusEffect)
        {
            if (!m_statusEffects.TryGetValue(effect, out var effects))
            {
                effects = new List<BaseStatusEffect>();
                m_statusEffects.Add(effect, effects);
            }

            effects.Add(statusEffect);
        }

        var statusEvent = new StatusPackage
        {
            target = target,
            statusEffect = effect,
            skill = skill,
            secondaryValue = secondaryValue,
            statusParams = new Dictionary<string, int>
            {
                { "stackCount", stackCount },
                { "secondaryValue", secondaryValue }
            }
        };

        EventManager.TriggerEventImmediate(EventNames.BeforeStatusApplied, statusEvent);
        EventManager.TriggerEventImmediate(EventNames.AfterStatusApplied, statusEvent);
    }

    internal void ResolveCarrionArmor(
        CarrionArmorStatusEffect armor,
        DamageEventMessage damageEvent)
    {
        if (m_isResolvingCarrionArmor)
        {
            return;
        }

        int reduction = Mathf.FloorToInt(armor.StackCount / 2f);
        int globalBleedingStacks = GetHighestBleedingStackCount();
        damageEvent.SetDamageValue(damageEvent.GetDamageValue() - reduction);
        m_isResolvingCarrionArmor = true;
        try
        {
            TriggerAllBleedingEffects();

            if (damageEvent.GetDamageTarget() != null && globalBleedingStacks > 0)
            {
                damageEvent.GetDamageTarget().TakeDamage(
                    globalBleedingStacks + armor.StackCount,
                    DamageType.Bleeding,
                    damageEvent.GetDamageTarget());
            }
        }
        finally
        {
            m_isResolvingCarrionArmor = false;
        }

        if (!AnyUnitHasStatus(StatusTypes.Bleeding))
        {
            armor.RemoveAllStacks();
            armor.RemoveEffect();
        }
    }

    private int GetHighestBleedingStackCount()
    {
        if (!m_statusEffects.TryGetValue(StatusTypes.Bleeding, out var effects))
        {
            return 0;
        }

        int highest = 0;
        foreach (var effect in effects)
        {
            highest = Mathf.Max(highest, effect.StackCount);
        }

        return highest;
    }

    private void TriggerAllBleedingEffects()
    {
        if (!m_statusEffects.TryGetValue(StatusTypes.Bleeding, out var effects))
        {
            return;
        }

        var snapshot = new List<BaseStatusEffect>(effects);
        foreach (var effect in snapshot)
        {
            if (effect is BleedingStatusEffect bleeding)
            {
                bleeding.TriggerStacks();
            }
        }
    }
}
