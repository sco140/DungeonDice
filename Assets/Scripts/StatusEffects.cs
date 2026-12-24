using System;
using GameUtility;
using UnityEngine;

public sealed class BleedingStatusEffect : BaseStatusEffect
{
    public BleedingStatusEffect(UnitController target, int stackCount)
    {
        ApplyEffect(target, stackCount);
    }

    protected override void RegisterEffect()
    {
        EventManager.Register(
            EventNames.BeforeTurnStart,
            new GameUtility.EventHandler<TurnEventMessage>(OnTurnStart));
        EventManager.Register(
            EventNames.AfterSkillActivate,
            new GameUtility.EventHandler<SkillActivationEventMessage>(OnSkillActivate));
    }

    public override void TriggerEffect(EventMessage eventMessage)
    {
        TriggerStacks();
    }

    private void OnTurnStart(TurnEventMessage eventMessage)
    {
        if (eventMessage != null && eventMessage.Unit == m_target)
        {
            TriggerStacks();
        }
    }

    private void OnSkillActivate(SkillActivationEventMessage eventMessage)
    {
        if (eventMessage != null && eventMessage.Caster == m_target)
        {
            TriggerStacks();
        }
    }

    public void TriggerStacks()
    {
        if (m_target == null || m_target.IsDefeated)
        {
            return;
        }

        int stacksToTrigger = m_stackCount;
        for (int i = 0; i < stacksToTrigger && !m_target.IsDefeated; i++)
        {
            m_target.TakeDamage(1, DamageType.Bleeding, m_target);
            RemoveStack();
        }

        if (m_stackCount == 0)
        {
            RemoveEffect();
        }
    }

    public override void RemoveEffect()
    {
        var statusManager = StatusManager.Instance;
        if (statusManager == null)
        {
            Debug.LogError("BleedingStatusEffect::RemoveEffect - StatusManager instance is null.");
            return;
        }
        EventManager.Unregister<TurnEventMessage>(
            EventNames.BeforeTurnStart, OnTurnStart);
        EventManager.Unregister<SkillActivationEventMessage>(
            EventNames.AfterSkillActivate, OnSkillActivate);
        base.RemoveEffect();
        StatusManager.Instance?.RemoveStatusEffect(StatusTypes.Bleeding, this);
    }
}

public sealed class CarrionArmorStatusEffect : BaseStatusEffect
{
    public CarrionArmorStatusEffect(UnitController target, int stackCount)
    {
        ApplyEffect(target, stackCount);
    }

    protected override void RegisterEffect()
    {
        EventManager.Register(
            EventNames.BeforeDamageTaken,
            new GameUtility.EventHandler<DamageEventMessage>(TriggerEffect));
    }

    public override void TriggerEffect(EventMessage eventMessage)
    {
        if (eventMessage is DamageEventMessage damage &&
            damage.GetDamageTarget() == m_target)
        {
            var statusManager = (StatusManager.Instance != null 
                ? StatusManager.Instance : 
                UnityEngine.Object.FindFirstObjectByType<StatusManager>());

            if (statusManager == null)
            {
                Debug.LogError("CarrionArmorStatusEffect::TriggerEffect - StatusManager instance is null.");
                return;
            }

            statusManager.ResolveCarrionArmor(this, damage);
        }
    }

    public override void RemoveEffect()
    {
        var statusManager = StatusManager.Instance;
        if (statusManager == null)
        {
            Debug.LogError("StatusManager instance is null. CarrionArmorStatusEffect removal may not be handled correctly.");
            return;
        }
        
        EventManager.Unregister<DamageEventMessage>(
            EventNames.BeforeDamageTaken, TriggerEffect);
        base.RemoveEffect();

        statusManager.RemoveStatusEffect(StatusTypes.CarrionArmor, this);
    }
}

public sealed class CooldownStatusEffect : BaseStatusEffect
{
    public CooldownStatusEffect(UnitController target, int stackCount, BaseSkill skill)
    {
        m_skill = skill;
        ApplyEffect(target, stackCount);
    }

    protected override void RegisterEffect()
    {
        EventManager.Register(
            EventNames.BeforeSkillActivate,
            new GameUtility.EventHandler<SkillActivationEventMessage>(OnSkillActivate));
        EventManager.Register(
            EventNames.BeforeTurnStart,
            new GameUtility.EventHandler<TurnEventMessage>(OnTurnStart));
    }

    public override void TriggerEffect(EventMessage eventMessage)
    {
    }

    public override bool MatchesSkill(BaseSkill skill)
    {
        return m_skill == skill;
    }

    private void OnSkillActivate(SkillActivationEventMessage eventMessage)
    {
        if (eventMessage != null &&
            eventMessage.Caster == m_target &&
            eventMessage.Skill == m_skill)
        {
            eventMessage.Cancel();
        }
    }

    private void OnTurnStart(TurnEventMessage eventMessage)
    {
        if (eventMessage == null || eventMessage.Unit != m_target)
        {
            return;
        }

        RemoveStack();
        if (m_stackCount == 0)
        {
            RemoveEffect();
        }
    }

    public override void RemoveEffect()
    {
        var statusManager = StatusManager.Instance;
        if (statusManager == null)
        {
            Debug.LogError("StatusManager instance is null. CooldownStatusEffect removal may not be handled correctly.");
            return;
        }

        EventManager.Unregister<SkillActivationEventMessage>(
            EventNames.BeforeSkillActivate, OnSkillActivate);
        EventManager.Unregister<TurnEventMessage>(
            EventNames.BeforeTurnStart, OnTurnStart);
        base.RemoveEffect();

        statusManager.RemoveStatusEffect(StatusTypes.Cooldown, this);
    }
}

public sealed class UsageCooldownStatusEffect : BaseStatusEffect
{
    private readonly int m_cooldownStacks;
    private int m_usageCount;

    public UsageCooldownStatusEffect(
        UnitController target,
        int usageCount,
        int cooldownStacks,
        BaseSkill skill)
    {
        m_skill = skill;
        m_cooldownStacks = Mathf.Max(0, cooldownStacks);
        ApplyEffect(target, usageCount);
    }

    protected override void RegisterEffect()
    {
        EventManager.Register(
            EventNames.AfterSkillActivate,
            new GameUtility.EventHandler<SkillActivationEventMessage>(OnSkillActivate));
    }

    public override void TriggerEffect(EventMessage eventMessage)
    {
    }

    public override bool MatchesSkill(BaseSkill skill)
    {
        return m_skill == skill;
    }

    private void OnSkillActivate(SkillActivationEventMessage eventMessage)
    {
        if (eventMessage == null || eventMessage.InvalidCooldownConfiguration ||
            eventMessage.Caster != m_target ||
            eventMessage.Skill != m_skill)
        {
            return;
        }

        m_usageCount++;
        if (m_usageCount < m_stackCount)
        {
            return;
        }

        (StatusManager.Instance ?? UnityEngine.Object.FindFirstObjectByType<StatusManager>())?.ApplyStatusEffect(
            m_target,
            StatusTypes.Cooldown,
            m_cooldownStacks,
            m_skill);
        RemoveEffect();
    }

    public override void RemoveEffect()
    {
        var statusManager = StatusManager.Instance;
        if (statusManager == null)
        {
            Debug.LogError("StatusManager instance is null. UsageCooldownStatusEffect removal may not be handled correctly.");
            return;
        }

        EventManager.Unregister<SkillActivationEventMessage>(
            EventNames.AfterSkillActivate, OnSkillActivate);
        base.RemoveEffect();

        statusManager.RemoveStatusEffect(StatusTypes.Usage_Cooldown, this);
    }
}

public sealed class DodgeStatusEffect : BaseStatusEffect
{
    public DodgeStatusEffect(UnitController target)
    {
        ApplyEffect(target, 1);
    }

    protected override void RegisterEffect()
    {
        EventManager.Register(
            EventNames.BeforeSkillActivate,
            new GameUtility.EventHandler<SkillActivationEventMessage>(OnSkillActivate));
        EventManager.Register(
            EventNames.BeforeTurnEnd,
            new GameUtility.EventHandler<TurnEventMessage>(OnTurnEnd));
    }

    public override void TriggerEffect(EventMessage eventMessage)
    {
    }

    private void OnSkillActivate(SkillActivationEventMessage eventMessage)
    {
        if (eventMessage?.Targets == null ||
            !ContainsTarget(eventMessage.Targets, m_target))
        {
            return;
        }

        eventMessage.Cancel();
        RemoveEffect();
    }

    private void OnTurnEnd(TurnEventMessage eventMessage)
    {
        if (eventMessage?.Unit == m_target)
        {
            RemoveEffect();
        }
    }

    public override void RemoveEffect()
    {
        var statusManager = StatusManager.Instance;

        if (statusManager == null)
        {
            Debug.LogError("StatusManager instance is null. DodgeStatusEffect removal may not be handled correctly.");
            return;
        }

        EventManager.Unregister<SkillActivationEventMessage>(
            EventNames.BeforeSkillActivate, OnSkillActivate);
        EventManager.Unregister<TurnEventMessage>(
            EventNames.BeforeTurnEnd, OnTurnEnd);
        base.RemoveEffect();

        statusManager.RemoveStatusEffect(StatusTypes.Dodge, this);
    }

    private static bool ContainsTarget(
        System.Collections.Generic.IReadOnlyList<UnitController> targets,
        UnitController target)
    {
        if (targets == null)
        {
            return false;
        }

        for (int i = 0; i < targets.Count; i++)
        {
            if (targets[i] == target)
            {
                return true;
            }
        }

        return false;
    }
}

public sealed class FreezeStatusEffect : BaseStatusEffect
{
    public FreezeStatusEffect(UnitController target, int stackCount)
    {
        ApplyEffect(target, stackCount);
    }

    protected override void RegisterEffect()
    {
        EventManager.Register(
            EventNames.BeforeSkillActivate,
            new GameUtility.EventHandler<SkillActivationEventMessage>(OnSkillActivate));
        EventManager.Register(
            EventNames.AfterSkillActivate,
            new GameUtility.EventHandler<SkillActivationEventMessage>(OnSuccessfulSkillActivate));
        EventManager.Register(
            EventNames.BeforeTurnEnd,
            new GameUtility.EventHandler<TurnEventMessage>(OnTurnEnd));
    }

    public override void TriggerEffect(EventMessage eventMessage)
    {
    }

    private void OnSkillActivate(SkillActivationEventMessage eventMessage)
    {
        if (eventMessage?.Caster == m_target &&
            eventMessage.Skill != null &&
            eventMessage.Skill.ManaCost.m_red +
            eventMessage.Skill.ManaCost.m_blue +
            eventMessage.Skill.ManaCost.m_yellow < m_stackCount)
        {
            eventMessage.Cancel();
        }
    }

    private void OnSuccessfulSkillActivate(SkillActivationEventMessage eventMessage)
    {
        if (eventMessage?.Caster == m_target && !eventMessage.Cancelled)
        {
            RemoveAllStacks();
            RemoveEffect();
        }
    }

    private void OnTurnEnd(TurnEventMessage eventMessage)
    {
        if (eventMessage?.Unit == m_target)
        {
            RemoveAllStacks();
            RemoveEffect();
        }
    }

    public override void RemoveEffect()
    {
        var statusManager = StatusManager.Instance;

        if (statusManager == null)
        {
            Debug.LogError("StatusManager instance is null. FreezeStatusEffect removal may not be handled correctly.");
            return;
        }

        EventManager.Unregister<SkillActivationEventMessage>(
        EventNames.BeforeSkillActivate, OnSkillActivate);
        EventManager.Unregister<SkillActivationEventMessage>(
            EventNames.AfterSkillActivate, OnSuccessfulSkillActivate);
        EventManager.Unregister<TurnEventMessage>(
            EventNames.BeforeTurnEnd, OnTurnEnd);
        base.RemoveEffect();

        statusManager.RemoveStatusEffect(StatusTypes.Freeze, this);
    }
}

public sealed class PoisonStatusEffect : BaseStatusEffect
{
    public PoisonStatusEffect(UnitController target, int stackCount)
    {
        ApplyEffect(target, stackCount);
    }

    protected override void RegisterEffect()
    {
        EventManager.Register(
            EventNames.BeforeTurnEnd,
            new GameUtility.EventHandler<TurnEventMessage>(OnTurnEnd));
    }

    public override void TriggerEffect(EventMessage eventMessage)
    {
    }

    private void OnTurnEnd(TurnEventMessage eventMessage)
    {
        if (eventMessage?.Unit != m_target)
        {
            return;
        }

        if (m_target != null && !m_target.IsDefeated)
        {
            m_target.TakeDamage(m_stackCount, DamageType.Poison, m_target);
        }

        m_stackCount -= Mathf.Max(1, m_stackCount / 2);
        if (m_stackCount == 0)
        {
            RemoveEffect();
        }
    }

    public override void RemoveEffect()
    {
        var statusManager = StatusManager.Instance;
        if (statusManager == null)
        {
            Debug.LogError("StatusManager instance is null. PoisonStatusEffect removal may not be handled correctly.");
            return;
        }

        EventManager.Unregister<TurnEventMessage>(
            EventNames.BeforeTurnEnd, OnTurnEnd);
        base.RemoveEffect();
        statusManager.RemoveStatusEffect(StatusTypes.Poison, this);
    }
}

public sealed class StunStatusEffect : BaseStatusEffect
{
    public StunStatusEffect(UnitController target, int stackCount)
    {
        ApplyEffect(target, stackCount);
    }

    protected override void RegisterEffect()
    {
        EventManager.Register(
            EventNames.BeforeResourceGain,
            new GameUtility.EventHandler<Event_ResourceUpdate>(OnResourceGain));
        EventManager.Register(
            EventNames.BeforeTurnEnd,
            new GameUtility.EventHandler<TurnEventMessage>(OnTurnEnd));
    }

    public override void TriggerEffect(EventMessage eventMessage)
    {
    }

    private void OnResourceGain(Event_ResourceUpdate eventMessage)
    {
        if (eventMessage?.source == m_target)
        {
            eventMessage.red = 0;
            eventMessage.blue = 0;
            eventMessage.yellow = 0;
            eventMessage.Cancel();
        }
    }

    private void OnTurnEnd(TurnEventMessage eventMessage)
    {
        if (eventMessage?.Unit == m_target)
        {
            RemoveAllStacks();
            RemoveEffect();
        }
    }

    public override void RemoveEffect()
    {
        var statusManager = StatusManager.Instance;
        if (statusManager == null)
        {
            Debug.LogError("StatusManager instance is null. StunStatusEffect removal may not be handled correctly.");
            return;
        }

        EventManager.Unregister<Event_ResourceUpdate>(
            EventNames.BeforeResourceGain, OnResourceGain);
        EventManager.Unregister<TurnEventMessage>(
            EventNames.BeforeTurnEnd, OnTurnEnd);
        base.RemoveEffect();
        statusManager.RemoveStatusEffect(StatusTypes.Stun, this);
    }
}
